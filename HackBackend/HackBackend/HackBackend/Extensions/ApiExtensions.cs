using System.Text;
using HackBackend.Authorization;
using Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace HackBackend.Extensions;

/// <summary>
/// Подключение JWT и проверки прав.
/// </summary>
public static class ApiExtensions
{
    /// <summary>
    /// Настраивает проверку JWT из заголовка Bearer или cookie Token и политики прав.
    /// </summary>
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("Секция JwtOptions не задана.");

        if (string.IsNullOrWhiteSpace(jwt.SecretKey) || jwt.SecretKey.Length < 32)
            throw new InvalidOperationException("JwtOptions:SecretKey должен содержать не меньше 32 символов.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey))
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (!string.IsNullOrEmpty(context.Token))
                            return Task.CompletedTask;

                        var header = context.Request.Headers.Authorization.ToString();
                        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                            return Task.CompletedTask;

                        if (context.Request.Cookies.TryGetValue("Token", out var cookie)
                            && !string.IsNullOrWhiteSpace(cookie))
                        {
                            context.Token = cookie;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAssertion(context =>
                {
                    if (context.Resource is HttpContext http
                        && http.Request.Path.StartsWithSegments("/swagger"))
                    {
                        return true;
                    }

                    return context.User.Identity?.IsAuthenticated == true;
                })
                .Build();
        });

        return services;
    }
}
