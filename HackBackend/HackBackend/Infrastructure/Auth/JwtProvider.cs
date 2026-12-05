using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Auth;
using Application.AuthAbstractions;
using Domain.ModelsEntity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Auth;

/// <summary>
/// Выпускает JWT, подписанный симметричным ключом из конфигурации.
/// </summary>
public class JwtProvider(IOptions<JwtOptions> options) : IJwtProvider
{
    private readonly JwtOptions _options = options.Value;

    /// <summary>
    /// Создаёт токен с идентификатором, именем, email и ролью пользователя.
    /// </summary>
    public string GenerateToken(User user)
    {
        if (string.IsNullOrWhiteSpace(_options.SecretKey))
            throw new InvalidOperationException("JwtOptions:SecretKey не задан.");

        var claims = new List<Claim>
        {
            new(CustomClaims.UserId, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name)
        };

        if (!string.IsNullOrWhiteSpace(user.Role?.Name))
            claims.Add(new Claim(ClaimTypes.Role, user.Role.Name));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)),
            SecurityAlgorithms.HmacSha256);

        var lifetime = _options.ExpiresHours > 0 ? _options.ExpiresHours : 12;
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(lifetime),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
