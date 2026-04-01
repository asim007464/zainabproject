using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using starter_code;
using starter_code.Authentication;
using starter_code.Data;

namespace starter_code.Infrastructure.DependencyInjection;

/// <summary>Registers SQLite EF Core, bearer authentication, and authorization for Assessment 2 <c>/api/v2</c> API.</summary>
public static class ApiV2ServiceRegistration
{
    public static IServiceCollection AddApiV2Infrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var v2DbPath = Path.Combine(Initialiser.GetDir(), configuration["V2DbFile"] ?? "AyventV2.db");
        services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={v2DbPath}"));

        services.AddAuthentication(o =>
            {
                o.DefaultAuthenticateScheme = TokenAuthenticationHandler.SchemeName;
                o.DefaultChallengeScheme = TokenAuthenticationHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TokenAuthenticationHandler>(TokenAuthenticationHandler.SchemeName, _ => { });
        services.AddAuthorization();

        return services;
    }
}
