using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using UniversiteEFDataProvider.Entities;

namespace UniversiteRestApi.Security;

public sealed record JwtAccess(string Issuer, string Audience, SymmetricSecurityKey Key, int Minutes)
{
    public const string Role = "role";
    public const string EtudiantId = "etudiant_id";
    public string Issue(UniversiteUser user, IEnumerable<string> roles)
    {
        var claims = new List<Claim> { new(JwtRegisteredClaimNames.Sub, user.Id) };
        claims.AddRange(roles.Select(r => new Claim(Role, r)));
        if (user.EtudiantId is long id) claims.Add(new(EtudiantId, id.ToString(CultureInfo.InvariantCulture)));
        var now = DateTime.UtcNow;
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(Issuer, Audience, claims,
            notBefore: now, expires: now.AddMinutes(Minutes),
            signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256)));
    }
}
