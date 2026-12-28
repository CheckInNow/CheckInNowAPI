# Uruchomienie lokalne

Instrukcja dla osoby, która uruchamia backend po raz pierwszy. Cały proces zajmuje kilka minut, a wszystkie usługi zewnętrzne (baza, Redis, poczta) startują w kontenerach.

## Wymagania

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (uruchomiony)

## Pobranie kodu

```bash
git clone https://github.com/CheckInNow/CheckInNowAPI.git
cd CheckInNowAPI
```

## Wariant 1: .NET Aspire (zalecany)

Aspire uruchamia API razem z PostgreSQL, Redisem i Mailpitem oraz udostępnia Aspire Dashboard z logami, śladami i metrykami.

Przed pierwszym uruchomieniem ustaw dwa wymagane parametry:

```bash
cd src/AppHost
dotnet user-secrets set "Parameters:jwt-secret" "dowolny-losowy-ciag-co-najmniej-32-znaki"
dotnet user-secrets set "Parameters:google-client-id" "client-id-z-google-cloud-console"
```

Jeśli ich nie ustawisz, Aspire Dashboard poprosi o nie przy pierwszym starcie. Logowanie przez Google zadziała tylko z prawdziwym Client ID, pozostałe funkcje działają z dowolną wartością.

Uruchomienie:

```bash
cd src/AppHost
dotnet run
```

W konsoli pojawi się adres Aspire Dashboard. Przy starcie w środowisku `Development` API:

1. stosuje migracje bazy danych,
2. tworzy role `Admin`, `Organizer` i `User`,
3. wypełnia bazę przykładowymi danymi (konta, konferencje, sale, prelegenci, wystąpienia, zapisy).

Kontenery mają ustawiony czas życia `Persistent`, więc dane w bazie zostają między uruchomieniami.

### Parametry opcjonalne

Potrzebne tylko do lokalnego testowania integracji:

| Parametr | Do czego |
|---|---|
| `loki-url`, `loki-user`, `loki-token`, `loki-service-name` | Odczyt logów z Grafana Loki w panelu administratora |
| `dataprotection-keyvault-key-id` | Szyfrowanie kluczy Data Protection kluczem z Azure Key Vault (wymaga `az login`) |

Ustawia się je tak samo, np. `dotnet user-secrets set "Parameters:loki-url" "https://..."`.

## Wariant 2: Docker Compose

Bez Aspire Dashboard, ale bez instalowania .NET SDK do samego uruchomienia.

```bash
cp .env.example .env
docker compose up --build
```

Przed startem uzupełnij w `.env` co najmniej dane bazy (`POSTGRES_*`), `Jwt__Secret` i `Authentication__Google__ClientId`. Pełna lista zmiennych jest w dziale [Konfiguracja](konfiguracja.md).

## Adresy po uruchomieniu

| Co | Aspire | Docker Compose |
|---|---|---|
| API | `https://localhost:7200` | `http://localhost:8080` |
| Dokumentacja API (Scalar) | `https://localhost:7200/scalar/v1` | `http://localhost:8080/scalar/v1` |
| Specyfikacja OpenAPI | `https://localhost:7200/openapi/v1.json` | `http://localhost:8080/openapi/v1.json` |
| Health check | `/health`, `/alive` | `/health`, `/alive` |
| Mailpit (podgląd e-maili) | link w Aspire Dashboard | `http://localhost:8025` (`MAILPIT_PORT`) |
| pgAdmin | link w Aspire Dashboard | `http://localhost:5050` |
| RedisInsight | link w Aspire Dashboard | – |

Frontend uruchomiony lokalnie powinien działać pod `http://localhost:5173`, bo ten adres jest domyślnie dopuszczony przez CORS (`Cors__Origin`) i używany w linkach w e-mailach.

## Konta testowe

Tworzone przez seeder w środowisku `Development`:

| E-mail | Hasło | Rola |
|---|---|---|
| `admin@example.dev` | `Admin123!` | Admin |
| `organizer@example.dev` | `Organizer123!` | Organizer |
| `organizer2@example.dev` | `Organizer123!` | Organizer |
| `participant1@example.dev` … `participant6@example.dev` | `Participant123!` | User |

Konferencja „Past Conference (finished)” należąca do `organizer2@example.dev` ma już check-iny i oceny, więc od razu można obejrzeć jej statystyki.

## Szybki test API

1. Otwórz Scalar.
2. Wywołaj `POST /api/identity/login` z danymi jednego z kont testowych.
3. Skopiuj `accessToken` z odpowiedzi i wklej go w autoryzacji Bearer w Scalarze.
4. Wywołaj np. `GET /api/conferences/my` jako organizator.

E-maile wysyłane przez API (potwierdzenie konta, reset hasła) nie wychodzą na zewnątrz: można je przeczytać w Mailpicie.

## Testy

```bash
cd src
dotnet test CheckInNow.slnx
```

Testy integracyjne uruchamiają PostgreSQL w kontenerze (Testcontainers), więc Docker musi być włączony. Szczegóły w dziale [Testy](testy.md).

## Nowa migracja bazy danych

Po zmianie encji lub konfiguracji EF Core. Polecenie `dotnet ef` to osobne narzędzie, które trzeba zainstalować raz: `dotnet tool install --global dotnet-ef`.

```bash
dotnet ef migrations add NazwaMigracji \
  --project src/Infrastructure/Infrastructure.csproj \
  --startup-project src/Api/Api.csproj
```

Narzędzie potrzebuje connection stringa, żeby zbudować aplikację. Jeśli polecenie zgłasza jego brak, ustaw zmienną `ConnectionStrings__db` (np. `Host=localhost;Database=design-time`) w tej samej sesji terminala. Migracja zostanie zastosowana automatycznie przy następnym uruchomieniu w `Development`. Na produkcji migracje stosuje workflow wdrożeniowy (zob. [CI/CD i wdrożenie](wdrozenie.md)).

## Najczęstsze problemy

| Objaw | Przyczyna i rozwiązanie |
|---|---|
| `Jwt:Secret is not configured` przy starcie | Brak parametru `jwt-secret` (Aspire) lub `Jwt__Secret` (`.env`). |
| Kontenery nie startują | Docker Desktop nie jest uruchomiony. |
| Frontend dostaje błąd CORS | Frontend działa pod innym adresem niż `Cors__Origin`. |
| Logowanie przez Google zwraca `400 OAuth.InvalidToken` | Nieprawidłowy `google-client-id` albo frontend używa innego Client ID. |
| Panel logów zwraca `503` | Nie ustawiono parametrów `loki-*`, czyli odczyt logów jest wyłączony. |
