using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using toir_api.Models;

namespace toir_api.Common;

public class JwtOptions
{
    public string Issuer { get; set; } = "ToirProf.Api";
    public string Audience { get; set; } = "ToirProf.Client";
    public string SecretKey { get; set; } = "ToirProf_Super_Secret_Key_Min_32_Chars_Long_2026!";
    public int ExpiresMinutes { get; set; } = 480;
}

public class JwtProvider(IConfiguration config)
{
    public string GenerateToken(User user)
    {
        var opts = config.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("full_name", $"{user.LastName} {user.FirstName}")
        };

        if (user.WorkshopId.HasValue)
            claims.Add(new Claim("workshop_id", user.WorkshopId.Value.ToString()));

        if (user.CrewId.HasValue)
            claims.Add(new Claim("crew_id", user.CrewId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opts.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: opts.Issuer,
            audience: opts.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(opts.ExpiresMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}