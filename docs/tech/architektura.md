# Architektura backendu

Backend jest monolitem modułowym zbudowanym według Clean Architecture z podziałem logiki na pionowe wycinki (vertical slices). Uzasadnienie wyboru opisuje [ADR-001](../adr/ADR-001-architektura.md).

## Warstwy

```mermaid
flowchart TB
    api[Api<br/>endpointy, middleware, konfiguracja]
    app[Application<br/>komendy, zapytania, handlery, walidatory]
    domain[Domain<br/>encje, Result, Error]
    infra[Infrastructure<br/>EF Core, Identity, e-mail, cache, Loki]

    api --> app
    api --> infra
    infra --> app
    app --> domain
    infra --> domain
```

| Projekt | Zawartość | Może zależeć od |
|---|---|---|
| `Domain` | Encje, `Result`/`Error`, `PagedResult`, nazwy ról | – |
| `Application` | Logika przypadków użycia: komendy, zapytania, handlery, walidatory, zdarzenia, interfejsy usług (`IAppDbContext`, `IEmailSender`, `ICacheService`…) | `Domain` |
| `Infrastructure` | Implementacje interfejsów: `AppDbContext` i migracje, Identity i JWT, e-mail, cache, odczyt logów z Loki, usługi w tle | `Application`, `Domain` |
| `Api` | Minimal API: endpointy, modele żądań, obsługa błędów, rate limiting, OpenAPI | `Application`, `Infrastructure` (tylko rejestracja usług) |
| `ServiceDefaults` | Wspólna konfiguracja Aspire: OpenTelemetry, health checki, service discovery | – |
| `AppHost` | Orkiestracja lokalnego środowiska w Aspire | – |

Reguły zależności między warstwami sprawdzają [testy architektury](testy.md#testy-architektury), więc złamanie ich kończy się czerwonym buildem.

## Struktura katalogów

```text
src/
├── Api/
│   ├── Endpoints/          # mapowanie tras, po jednym pliku na obszar
│   ├── Requests/           # modele ciał żądań HTTP
│   └── Extensions/         # Result → ProblemDetails, obsługa wyjątków, rate limiting
├── Application/
│   ├── Abstractions/       # interfejsy usług infrastruktury
│   ├── Behaviors/          # LoggingBehavior, ValidationBehavior
│   └── Features/           # vertical slices
│       └── Rooms/
│           └── Create/
│               ├── CreateRoomCommand.cs         # komenda + odpowiedź
│               ├── CreateRoomCommandHandler.cs  # logika
│               └── CreateRoomValidator.cs       # walidacja wejścia
├── Domain/
│   ├── Common/             # BaseEntity, AuditableEntity, Result, Error
│   ├── Constants/          # Roles
│   └── Entities/
├── Infrastructure/
│   ├── Persistence/        # AppDbContext, konfiguracje encji, migracje, seeder
│   ├── Identity/           # JWT, bieżący użytkownik, dostawcy tokenów
│   ├── Email/              # Mailgun, Mailpit
│   ├── Caching/            # HybridCache
│   ├── Logs/               # klient Loki
│   └── BackgroundServices/
├── ServiceDefaults/
└── AppHost/
tests/
├── Application.UnitTests/
├── Architecture.Tests/
└── Api.IntegrationTests/
```

Obszary w `Features`: `Identity`, `Users`, `Conferences`, `Rooms`, `Speakers`, `Sessions`, `Registrations`, `DoorStaff`, `CheckIns`, `FavouriteSessions`, `SessionRatings`, `Logs`. Każdy przypadek użycia ma własny katalog, a slice'y nie wywołują się nawzajem: komunikują się przez [zdarzenia](#zdarzenia-domenowe).

## Przepływ żądania

1. Endpoint mapuje żądanie HTTP na komendę (zmiana stanu) lub zapytanie (odczyt) i wysyła je przez `ISender`.
2. `LoggingBehavior` loguje nieudane wyniki: nazwę żądania, identyfikator użytkownika, kod i typ błędu.
3. `ValidationBehavior` uruchamia walidatory FluentValidation. Błędy walidacji wejścia kończą się `400` z listą pól.
4. Handler wykonuje logikę: sprawdza uprawnienia i reguły biznesowe, odczytuje i zapisuje dane, unieważnia cache, publikuje zdarzenia.
5. Handler zwraca `Result` lub `Result<T>`, a endpoint zamienia go na odpowiedź HTTP.

## Obsługa błędów

Oczekiwane błędy biznesowe nie są wyjątkami: handler zwraca `Result.Failure(Error)`. `Error` ma kod (np. `Ticket.AlreadyScanned`), komunikat i typ, który decyduje o statusie HTTP:

| `ErrorType` | Status | Przykład |
|---|---|---|
| `Validation` | 400 | `Session.RoomOverlapping` |
| `Forbidden` | 403 | `CheckIn.Forbidden` |
| `NotFound` | 404 | `Ticket.Invalid` |
| `Conflict` | 409 | `Ticket.AlreadyScanned` |
| `Unavailable` | 503 | `Logs.NotConfigured` |
| `Failure` | 500 | `Auth.CreateFailed` |

Odpowiedź błędu ma format ProblemDetails z dodatkowym polem `errorCode`, po którym frontend rozpoznaje konkretny błąd:

```json
{
  "status": 409,
  "title": "Conflict",
  "detail": "This ticket was already scanned.",
  "errorCode": "Ticket.AlreadyScanned"
}
```

Nieobsłużone wyjątki przechwytuje `GlobalExceptionHandler`: loguje je i zwraca `500` bez szczegółów technicznych.

## Uwierzytelnianie i autoryzacja

Szczegóły w [ADR-003](../adr/ADR-003-uwierzytelnianie.md).

- Konta obsługuje ASP.NET Core Identity z kluczem `Guid`.
- Po zalogowaniu API zwraca access token JWT (ważny 60 minut) i refresh token (ważny 7 dni). Refresh token jest przechowywany w bazie jako hash, wymieniany na nowy przy każdym odświeżeniu i unieważniany przy wylogowaniu i resecie hasła.
- Logowanie przez Google: frontend przekazuje ID token, API weryfikuje go i tworzy konto albo łączy je z istniejącym.
- Hasło: min. 6 znaków, cyfra, mała i wielka litera. Po 5 nieudanych próbach konto jest blokowane na 15 minut.
- Link potwierdzający e-mail jest ważny 24 godziny, link do resetu hasła 1 godzinę.
- Role sprawdzają polityki `Organizer` i `Admin` na poziomie endpointów. Własność zasobu (np. czy konferencja należy do organizatora, czy użytkownik jest w obsłudze wejścia) sprawdzają handlery.

Rate limiting chroni endpointy wysyłające e-maile i zmieniające hasło:

| Polityka | Limit | Klucz |
|---|---|---|
| ponowna wysyłka linku weryfikacyjnego | 3 / 15 min | adres IP |
| zapomniane hasło | 3 / 15 min | adres IP |
| reset hasła | 5 / 15 min | adres IP |
| zmiana hasła | 5 / 15 min | użytkownik |

Po przekroczeniu limitu API zwraca `429 Too Many Requests`.

## Zdarzenia domenowe

Reakcje na zdarzenia z innych obszarów obsługują zdarzenia MediatR (`INotification`), które przechodzą przez outbox w PostgreSQL ([ADR-009](../adr/ADR-009-zdarzenia-domenowe.md), [ADR-011](../adr/ADR-011-outbox.md)).

1. Handler zamiast publikować zdarzenie dodaje je przez `IDomainEventQueue.Add`. Wpis trafia do tabeli `OutboxMessages` przy tym samym `SaveChanges` co zmiana, więc oba zapisy są w jednej transakcji.
2. `OutboxProcessingService` pobiera wiadomości po kolei i publikuje je przez MediatR. Zmiany wykonane przez handlery i oznaczenie wiadomości jako przetworzonej zapisują się w jednej transakcji.
3. Gdy handler zgłosi błąd, jego zmiany są wycofywane, a wiadomość jest ponawiana później z rosnącym opóźnieniem (1 min, 5 min, 30 min, 2 h, ±20%). Po 5 nieudanych próbach zostaje w tabeli z błędem.

| Zdarzenie | Dodaje | Handler | Efekt |
|---|---|---|---|
| `UserRegisteredEvent` | rejestracja | `UserRegisteredHandler` | e-mail z linkiem potwierdzającym |
| `UserBannedEvent` | zablokowanie użytkownika | `DeleteConferencesOnUserBannedHandler` | odwołanie przyszłych konferencji zablokowanego organizatora, `ConferenceCancelledEvent` dla każdej z nich |
| `ConferenceCancelledEvent` | usunięcie konferencji, odwołanie po blokadzie | `QueueCancellationEmailsHandler` | `CancellationEmailRequestedEvent` dla każdego uczestnika |
| `CancellationEmailRequestedEvent` | odwołanie konferencji | `SendCancellationEmailHandler` | e-mail do jednego uczestnika |

Odwołanie konferencji tworzy osobną wiadomość dla każdego uczestnika, dzięki czemu błąd wysyłki jednego e-maila ponawia tylko ten e-mail. Żądania nie czekają na wysyłkę e-maili.

Dostarczenie jest typu at-least-once: po awarii między wykonaniem handlera a zatwierdzeniem transakcji handler może wykonać się ponownie. Handlery nie przechwytują błędów, żeby wiadomość mogła zostać ponowiona.

Nowe zdarzenie trzeba dodać do słownika `OutboxEventTypes` w `Infrastructure/Outbox`.

## Cache

Odczyty publiczne (lista i szczegóły konferencji, sale, prelegenci, agenda) oraz statystyki są cache'owane przez HybridCache ([ADR-010](../adr/ADR-010-cache.md)):

- poziom L1 w pamięci procesu (2 min), opcjonalny poziom L2 w Redisie (5 min), statystyki 30 s,
- wpisy mają tagi (`conferences`, `conference:{id}`), a każda komenda zmieniająca dane unieważnia odpowiednie tagi zaraz po zapisie,
- dane zależne od użytkownika (plan, bilety, sprawdzanie uprawnień) nie są cache'owane.

## Spójność danych i współbieżność

Reguły, które mogłyby zostać złamane przez dwa równoczesne żądania, są dodatkowo zabezpieczone w bazie (unikalne indeksy, ograniczenia `CHECK` i `EXCLUDE`, zob. [Model danych](model-danych.md)). Handler najpierw sam sprawdza regułę i w typowym przypadku od razu zwraca czytelny błąd. Przy race condition dwa żądania mogą jednak jednocześnie przejść to sprawdzenie, a wtedy zapis drugiego z nich odrzuca baza. Handler łapie wtedy `DbUpdateException` i zwraca ten sam błąd biznesowy co przy zwykłym sprawdzeniu, a nie `500`. Tak działają m.in. podwójny skan biletu, podwójny zapis na konferencję i nakładające się wystąpienia w jednej sali.

## Usługi w tle

| Usługa | Co robi |
|---|---|
| `UnconfirmedUserCleanupService` | Co godzinę usuwa konta z niepotwierdzonym e-mailem starsze niż 7 dni. |
| `OutboxProcessingService` | Przetwarza wiadomości z outboxu: publikuje zdarzenia, ponawia nieudane. Gdy nie ma wiadomości, czeka `Outbox:PollingInterval` (domyślnie 5 s). |

## Data Protection

Tokeny w linkach e-mail (potwierdzenie konta, reset hasła) są podpisywane kluczami ASP.NET Core Data Protection. Klucze są przechowywane w bazie danych, więc działają po restarcie i na wielu instancjach. Na wdrożonych środowiskach są dodatkowo szyfrowane kluczem z Azure Key Vault ([ADR-008](../adr/ADR-008-data-protection.md)).

## Konwencje w kodzie

- Komendy, zapytania i odpowiedzi to rekordy `public sealed record`. Handlery i walidatory są `sealed` (sprawdzają to testy architektury).
- Komenda lub zapytanie i odpowiedź leżą w jednym pliku, handler i walidator w osobnych.
- Identyfikatory encji to UUID v7 (`Guid.CreateVersion7()`), generowane w aplikacji.
- Encje dziedziczące po `AuditableEntity` mają automatycznie uzupełniane `CreatedAt` i `LastModifiedAt` przy zapisie.
- Usuwanie konferencji, sal, prelegentów i wystąpień jest miękkie (`DeletedAt`).
- Czas jest przechowywany jako `DateTimeOffset` w UTC.
- Wersje pakietów NuGet są ustalane centralnie w `Directory.Packages.props`. Build w CI działa z `--warnaserror` i audytem podatności pakietów.
