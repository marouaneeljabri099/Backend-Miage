using Microsoft.EntityFrameworkCore;
using UniversiteDomain.DataAdaptersFactory;
using UniversiteEFDataProvider.Data;
using UniversiteEFDataProvider.RepositoryFactories;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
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

    // Sur une base de développement neuve, sur demande. Ne supprime jamais les données.
    if (app.Configuration.GetValue<bool>("Database:Initialize"))
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<UniversiteDbContext>();
        await context.Database.EnsureCreatedAsync();
    }
}

app.MapControllers();
await app.RunAsync();

public partial class Program { }
