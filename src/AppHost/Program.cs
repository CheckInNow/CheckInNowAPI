var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin(c => c
        .WithContainerName("aspire-pgadmin")
        .WithLifetime(ContainerLifetime.Persistent))
    .WithContainerName("aspire-postgres")
    .WithImageTag("18")
    .WithLifetime(ContainerLifetime.Persistent);

var database = postgres.AddDatabase("db");

var redis = builder.AddRedis("cache")
    .WithContainerName("aspire-redis")
    .WithRedisInsight(c => c
        .WithContainerName("aspire-redis-insight")
        .WithLifetime(ContainerLifetime.Persistent))
    .WithLifetime(ContainerLifetime.Persistent);

var mailpit = builder.AddMailPit("mailpit")
    .WithImageTag("v1.33.0")
    .WithContainerName("aspire-mailpit")
    .WithLifetime(ContainerLifetime.Persistent);

var jwtSecret = builder.AddParameter("jwt-secret", secret: true);
var googleClientId = builder.AddParameter("google-client-id", secret: true);


var api = builder.AddProject<Projects.Api>("api")
    .WithEnvironment("Jwt__Secret", jwtSecret)
    .WithEnvironment("Authentication__Google__ClientId", googleClientId)
    .WithEnvironment("EMAIL_PROVIDER", "mailpit")
    .WithEnvironment("MAILPIT_HOST", mailpit.Resource.Host)
    .WithEnvironment("MAILPIT_SMTP_PORT", mailpit.Resource.Port)
    .WithEnvironment("Cors__Origin", "http://localhost:5173")
    .WithReference(database)
    .WaitFor(database)
    .WithReference(redis)
    .WaitFor(redis)
    .WaitFor(mailpit)
    .WithExternalHttpEndpoints();

if (!string.IsNullOrWhiteSpace(builder.Configuration["Parameters:loki-url"]))
{
    api.WithEnvironment("LOKI_URL", builder.AddParameter("loki-url"))
       .WithEnvironment("LOKI_USER", builder.AddParameter("loki-user"))
       .WithEnvironment("LOKI_TOKEN", builder.AddParameter("loki-token", secret: true))
       .WithEnvironment("LOKI_SERVICE_NAME", builder.AddParameter("loki-service-name"));
}

if (!string.IsNullOrWhiteSpace(builder.Configuration["Parameters:dataprotection-keyvault-key-id"]))
{
    api.WithEnvironment("DataProtection__KeyVaultKeyId", builder.AddParameter("dataprotection-keyvault-key-id"));
}

builder.Build().Run();
