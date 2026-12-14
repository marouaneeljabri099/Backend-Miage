using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using UniversiteEFDataProvider.Entities;
using UniversiteRestApi.Security;
using UniversiteDomain.DataAdaptersFactory;
using UniversiteDomain.JeuxDeDonnees;
using UniversiteEFDataProvider.Data;
using UniversiteEFDataProvider.RepositoryFactories;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = []
    });
});
var signingSecret = builder.Configuration["Jwt:SigningKey"];
var signingBytes = string.IsNullOrWhiteSpace(signingSecret)
    ? builder.Environment.IsDevelopment() ? RandomNumberGenerator.GetBytes(32)
        : throw new InvalidOperationException("Configurez Jwt:SigningKey hors dépôt.")
    : Encoding.UTF8.GetBytes(signingSecret);
if (signingBytes.Length < 32) throw new InvalidOperationException("La clé JWT doit contenir au moins 32 octets.");
var jwt = new JwtAccess(builder.Configuration["Jwt:Issuer"] ?? "UniversiteRestApi",
    builder.Configuration["Jwt:Audience"] ?? "UniversiteClients", new SymmetricSecurityKey(signingBytes),
    Math.Clamp(builder.Configuration.GetValue("Jwt:Minutes", 30), 1, 120));
builder.Services.AddSingleton(jwt);
builder.Services.AddIdentityCore<UniversiteUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Lockout.MaxFailedAccessAttempts = 5;
})
    .AddRoles<UniversiteRole>().AddEntityFrameworkStores<UniversiteDbContext>().AddSignInManager();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt.Issuer, ValidateAudience = true, ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true, IssuerSigningKey = jwt.Key, ValidateLifetime = true,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256], RoleClaimType = JwtAccess.Role,
        ClockSkew = TimeSpan.FromSeconds(15)
    };
});
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Le choix du fournisseur et de la connexion reste au point d'entrée.
builder.Services.AddDbContext<UniversiteDbContext>((services, options) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    var environment = services.GetRequiredService<IHostEnvironment>();
    var provider = config["Database:Provider"] ?? "MySql";
    switch (provider)
    {
        case "MySql":
            var mysql = config.GetConnectionString("MySqlConnection");
            if (string.IsNullOrWhiteSpace(mysql))
                throw new InvalidOperationException("Configurez ConnectionStrings:MySqlConnection (voir README).");
            options.UseMySQL(mysql);
            break;
        case "Sqlite" when environment.IsDevelopment():
            var sqlite = config.GetConnectionString("SqliteConnection") ?? "Data Source=universite-demo.db";
            options.UseSqlite(sqlite);
            break;
        default:
            throw new InvalidOperationException("Fournisseur inconnu ou indisponible dans cet environnement.");
    }
});
builder.Services.AddScoped<IRepositoryFactory, RepositoryFactory>();

var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // La préparation de la base appartient à l'API, pas au Domain.
    var chargerDemo = app.Configuration.GetValue<bool>("Database:SeedDemo");
    if (chargerDemo || app.Configuration.GetValue<bool>("Database:Initialize")
        || app.Configuration.GetValue<bool>("Database:PrepareIdentity"))
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<UniversiteDbContext>();
        await IdentitySchemaUpgrade.PrepareAsync(context);

        if (chargerDemo)
        {
            app.Logger.LogInformation("Chargement du jeu de données de démonstration.");
            var factory = scope.ServiceProvider.GetRequiredService<IRepositoryFactory>();
            await using var transaction = await context.Database.BeginTransactionAsync();
            await new BasicBdBuilder(factory).BuildUniversiteBdAsync();
            await SecurityDemo.SeedAsync(factory, app.Configuration["Demo:Password"]);
            await transaction.CommitAsync();
        }
    }
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
await app.RunAsync();

public partial class Program { }
