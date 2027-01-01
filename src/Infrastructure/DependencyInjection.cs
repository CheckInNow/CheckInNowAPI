
using System.Text;
using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Email;
using Application.Abstractions.Identity;
using Application.Abstractions.Logs;
using Application.Abstractions.Messaging;
using Application.Abstractions.OAuth;
using Application.Abstractions.Shared;
using Azure.Identity;
using Domain.Constants;
using Domain.Entities;
using Infrastructure.BackgroundServices;
using Infrastructure.Caching;
using Infrastructure.Email;
using Infrastructure.Identity;
using Infrastructure.Logs;
using Infrastructure.OAuth;
using Infrastructure.Outbox;
using Infrastructure.Persistence;
using Infrastructure.Shared;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPersistence();
        services.AddOutbox(configuration);
        services.AddAuth(configuration);
        services.AddCachingServices();
        services.AddEmail(configuration);
        services.AddLogReader();
        services.AddDataProtectionKeys(configuration);

        return services;
    }

    private static void AddPersistence(this IServiceCollection services)
    {
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
    }

    private static void AddOutbox(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));
        services.AddScoped<IDomainEventQueue, DatabaseDomainEventQueue>();
        services.AddHostedService<OutboxProcessingService>();
    }

    private static void AddAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Tokens.EmailConfirmationTokenProvider = EmailConfirmationTokenProviderOptions.ProviderName;
                options.Tokens.PasswordResetTokenProvider = PasswordResetTokenProviderOptions.ProviderName;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<EmailConfirmationTokenProvider<ApplicationUser>>(EmailConfirmationTokenProviderOptions.ProviderName)
            .AddTokenProvider<PasswordResetTokenProvider<ApplicationUser>>(PasswordResetTokenProviderOptions.ProviderName);

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["Jwt:Secret"] ??
                        throw new InvalidOperationException("Jwt:Secret is not configured"))),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy("Organizer", p => p.RequireRole(Roles.Organizer))
            .AddPolicy("Admin", p => p.RequireRole(Roles.Admin));
        services.AddHttpContextAccessor();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IGoogleTokenVerifier, GoogleTokenVerifier>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<UnconfirmedUserCleanupService>();
    }

    private static void AddCachingServices(this IServiceCollection services)
    {
        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new Microsoft.Extensions.Caching.Hybrid.HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(2)
            };
        });

        services.AddSingleton<ICacheService, HybridCacheService>();
    }

    private static void AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IFrontendLinkBuilder, FrontendLinkBuilder>();

        if (string.Equals(configuration["EMAIL_PROVIDER"], "mailgun", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IEmailSender, MailgunEmailSender>();
        }
        else
        {
            services.AddScoped<IEmailSender, MailpitEmailSender>();
        }
    }

    private static void AddLogReader(this IServiceCollection services)
    {
        services.AddHttpClient<ILogReader, LokiLogReader>(client => client.Timeout = TimeSpan.FromSeconds(15));
    }

    private static void AddDataProtectionKeys(this IServiceCollection services, IConfiguration configuration)
    {
        var dataProtection = services.AddDataProtection()
            .SetApplicationName("CheckInNow")
            .PersistKeysToDbContext<AppDbContext>();

        var keyVaultKeyId = configuration["DataProtection:KeyVaultKeyId"];
        if (!string.IsNullOrWhiteSpace(keyVaultKeyId))
        {
            dataProtection.ProtectKeysWithAzureKeyVault(new Uri(keyVaultKeyId), new DefaultAzureCredential());
        }
    }
}
