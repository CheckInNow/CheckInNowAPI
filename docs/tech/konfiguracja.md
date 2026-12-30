# Konfiguracja

API czyta konfigurację standardowym mechanizmem ASP.NET Core: `appsettings.json`, `appsettings.{Environment}.json`, user secrets (lokalnie) i zmienne środowiskowe. Zagnieżdżone klucze w zmiennych środowiskowych zapisuje się z podwójnym podkreśleniem, np. `Jwt:Secret` → `Jwt__Secret`.

## Gdzie ustawia się wartości

| Środowisko | Źródło |
|---|---|
| lokalnie z Aspire | parametry AppHost (`dotnet user-secrets` w `src/AppHost`), Aspire przekazuje je do API jako zmienne środowiskowe |
| lokalnie z Docker Compose | plik `.env` (wzór w `.env.example`) |
| testy integracyjne | ustawiane w kodzie przez `ApiFactory` |
| dev i produkcja w Azure | ustawienia aplikacji w Azure App Service; sekrety workflowów wdrożeniowych (CD), np. dostęp do Azure i connection string do migracji, w GitHub Environments |

Sekretów (klucze, hasła, connection stringi) nie commitujemy do repozytorium.

## Ustawienia

### Wymagane

| Klucz | Opis |
|---|---|
| `ConnectionStrings__db` | Connection string do PostgreSQL. W Aspire ustawiany automatycznie. |
| `Jwt__Secret` | Klucz podpisu tokenów JWT (HMAC). Długi, losowy ciąg. |
| `Authentication__Google__ClientId` | Client ID aplikacji Google, dla której wystawiane są ID tokeny. |
| `Cors__Origin` | Adres frontendu. Dopuszczony przez CORS i używany do budowania linków w e-mailach (`/confirm-email`, `/reset-password`). Domyślnie `http://localhost:5173`. |

### Tokeny JWT

Wartości domyślne są w `appsettings.json`.

| Klucz | Domyślnie |
|---|---|
| `Jwt__Issuer` | `CheckInNow` |
| `Jwt__Audience` | `CheckInNow` |
| `Jwt__ExpirationInMinutes` | `60` |
| `Jwt__RefreshTokenExpirationInDays` | `7` |

### Konto administratora

| Klucz | Opis |
|---|---|
| `Admin__Email` | E-mail konta administratora tworzonego przy starcie, jeśli jeszcze nie istnieje. |
| `Admin__Password` | Hasło tego konta (musi spełniać reguły haseł). Używane tylko przy tworzeniu, późniejsza zmiana hasła w aplikacji nie jest nadpisywana. |

W `Development` konto `admin@example.dev` tworzy seeder, więc te klucze są opcjonalne.

### E-mail

| Klucz | Opis |
|---|---|
| `EMAIL_PROVIDER` | `mailpit` (domyślnie, lokalnie) lub `mailgun` (wdrożone środowiska) |
| `MAILPIT_HOST`, `MAILPIT_SMTP_PORT` | Adres SMTP Mailpita. Domyślnie `mailpit` i standardowy port SMTP Mailpita. |
| `MAILGUN_API_KEY` | Klucz API Mailguna |
| `MAILGUN_DOMAIN` | Domena nadawcy w Mailgunie |
| `MAILGUN_FROM` | Nadawca, np. `CheckInNow <postmaster@domena>` |
| `MAILGUN_BASE_URL` | Adres API Mailguna, domyślnie region EU (`https://api.eu.mailgun.net`) |

### Cache

| Klucz | Opis |
|---|---|
| `ConnectionStrings__cache` | Adres Redisa (`host:port`). Opcjonalny: bez niego HybridCache działa tylko w pamięci procesu. |

### Outbox

Wartości domyślne są zdefiniowane w klasie `OutboxOptions`. Ustawienie klucza w konfiguracji je nadpisuje.

| Klucz | Opis |
|---|---|
| `Outbox__PollingInterval` | Jak długo procesor outboxu czeka, gdy nie ma wiadomości do przetworzenia. Domyślnie `00:00:05`. |
| `Outbox__MaxAttempts` | Po ilu nieudanych próbach wiadomość nie jest już ponawiana. Domyślnie `5`. |

### Logi, ślady i metryki

| Klucz | Opis |
|---|---|
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Adres odbiorcy OTLP (Grafana Cloud). Gdy pusty, eksport jest wyłączony. Aspire ustawia go lokalnie na Aspire Dashboard. |
| `OTEL_EXPORTER_OTLP_PROTOCOL`, `OTEL_EXPORTER_OTLP_HEADERS` | Protokół i nagłówek uwierzytelniający OTLP |
| `OTEL_SERVICE_NAME`, `OTEL_RESOURCE_ATTRIBUTES` | Nazwa usługi i atrybuty (np. środowisko) widoczne w Grafanie |
| `LOKI_URL`, `LOKI_USER`, `LOKI_TOKEN` | Adres Loki i dane dostępowe do odczytu logów (token z uprawnieniem `logs:read`) |
| `LOKI_SERVICE_NAME` | Nazwa usługi, której logi pokazuje panel administratora |
| `Serilog__MinimumLevel__*` | Poziomy logowania (domyślne w `appsettings.json`) |

Gdy brakuje któregokolwiek z `LOKI_*`, endpoint logów zwraca `503 Logs.NotConfigured`, a reszta aplikacji działa normalnie.

### Pozostałe

| Klucz | Opis |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` włącza migracje przy starcie, seeder i Scalar |
| `Scalar__Enabled` | `true` udostępnia OpenAPI i Scalar poza `Development` |
| `DataProtection__KeyVaultKeyId` | Identyfikator klucza w Azure Key Vault do szyfrowania kluczy Data Protection. Uwierzytelnianie przez `DefaultAzureCredential` (managed identity w Azure, `az login` lokalnie). |
