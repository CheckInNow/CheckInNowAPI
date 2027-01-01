# Model danych

Baza danych to PostgreSQL 18, dostęp przez EF Core z dostawcą Npgsql. Schemat jest zarządzany migracjami EF Core w `src/Infrastructure/Persistence/Migrations`, a konfiguracje encji leżą w `Persistence/Configurations`. Wybór bazy opisuje [ADR-002](../adr/ADR-002-baza-danych.md).

## Diagram encji

```mermaid
erDiagram
    ApplicationUser ||--o{ Conference : "organizuje"
    ApplicationUser ||--o{ Registration : "zapisuje się"
    ApplicationUser ||--o{ ConferenceDoorStaff : "obsługuje wejście"
    ApplicationUser ||--o{ FavouriteSession : "planuje"
    Conference ||--o{ Room : ""
    Conference ||--o{ Speaker : ""
    Conference ||--o{ Session : ""
    Conference ||--o{ Registration : ""
    Conference ||--o{ ConferenceDoorStaff : ""
    Room ||--o{ Session : "odbywa się w"
    Speaker ||--o{ Session : "prowadzi"
    Registration ||--o| ConferenceCheckIn : "wejście na konferencję"
    Registration ||--o{ SessionCheckIn : "wejście na wystąpienie"
    Registration ||--o{ SessionRating : "ocenia"
    Session ||--o{ SessionCheckIn : ""
    Session ||--o{ SessionRating : ""
    Session ||--o{ FavouriteSession : ""

    ApplicationUser {
        uuid Id PK
        string Email
        string FirstName
        string LastName
        string RefreshToken "hash"
        timestamptz RefreshTokenExpiryTime
    }
    Conference {
        uuid Id PK
        string Name
        string Description
        string Location
        timestamptz StartDate
        timestamptz EndDate
        int ParticipantLimit
        uuid OrganizerId FK
        timestamptz DeletedAt
    }
    Room {
        uuid Id PK
        uuid ConferenceId FK
        string Name
        int Capacity "opcjonalnie"
        timestamptz DeletedAt
    }
    Speaker {
        uuid Id PK
        uuid ConferenceId FK
        string FirstName
        string LastName
        string Bio "opcjonalnie"
        timestamptz DeletedAt
    }
    Session {
        uuid Id PK
        uuid ConferenceId FK
        uuid RoomId FK
        uuid SpeakerId FK
        string Title
        string Description
        timestamptz StartTime
        timestamptz EndTime
        timestamptz DeletedAt
    }
    Registration {
        uuid Id PK
        uuid ConferenceId FK
        uuid UserId FK
        uuid TicketCode
    }
    ConferenceCheckIn {
        uuid Id PK
        uuid RegistrationId FK
        timestamptz CheckedInAt
    }
    SessionCheckIn {
        uuid Id PK
        uuid RegistrationId FK
        uuid SessionId FK
        timestamptz CheckedInAt
    }
    SessionRating {
        uuid Id PK
        uuid RegistrationId FK
        uuid SessionId FK
        int Value "1-5"
    }
    FavouriteSession {
        uuid Id PK
        uuid UserId FK
        uuid SessionId FK
    }
    ConferenceDoorStaff {
        uuid Id PK
        uuid ConferenceId FK
        uuid UserId FK
    }
```

Poza tabelami z diagramu w bazie są standardowe tabele ASP.NET Core Identity (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserLogins` dla logowania przez Google itd.) tabela kluczy Data Protection oraz tabela outbox opisana niżej.

## Encje

| Encja | Opis |
|---|---|
| `ApplicationUser` | Konto użytkownika (rozszerza `IdentityUser<Guid>`). Rola (`User`, `Organizer`, `Admin`) jest w tabelach Identity. |
| `Conference` | Konferencja należąca do jednego organizatora, z terminem i limitem uczestników. |
| `Room`, `Speaker` | Sale i prelegenci, zawsze w obrębie jednej konferencji. |
| `Session` | Wystąpienie w agendzie: sala, prelegent i przedział czasu w ramach terminu konferencji. |
| `Registration` | Zapis uczestnika na konferencję. `TicketCode` to kod biletu zapisany w kodzie QR. |
| `ConferenceCheckIn` | Wejście na konferencję (najwyżej jedno na zapis). |
| `SessionCheckIn` | Wejście na konkretne wystąpienie. |
| `SessionRating` | Ocena wystąpienia przez uczestnika, który był na nim obecny. |
| `FavouriteSession` | Wystąpienie dodane do własnego planu uczestnika. |
| `ConferenceDoorStaff` | Przypisanie użytkownika do obsługi wejścia na konferencję. |

Wszystkie encje mają identyfikator UUID v7. Encje z historią zmian (`Conference`, `Session`, `Registration`, `SessionRating`, `FavouriteSession`, `ConferenceDoorStaff`) mają też pola audytu `CreatedAt` i `LastModifiedAt`.

## Ograniczenia w bazie

Najważniejsze reguły biznesowe są wymuszane również przez bazę, więc nie da się ich obejść równoczesnymi żądaniami:

| Typ | Tabela | Kolumny / warunek | Reguła |
|---|---|---|---|
| `Unique Index` | `Registrations` | `(UserId, ConferenceId)` | jeden zapis użytkownika na konferencję |
| `Unique Index` | `Registrations` | `TicketCode` | kod biletu jest jednoznaczny |
| `Unique Index` | `ConferenceCheckIns` | `RegistrationId` | bilet działa raz na wejściu na konferencję |
| `Unique Index` | `SessionCheckIns` | `(RegistrationId, SessionId)` | bilet działa raz na wejściu na wystąpienie |
| `Unique Index` | `SessionRatings` | `(SessionId, RegistrationId)` | jedna ocena wystąpienia na uczestnika |
| `Unique Index` | `FavouriteSessions` | `(UserId, SessionId)` | wystąpienie jest w planie najwyżej raz |
| `Unique Index` | `ConferenceDoorStaff` | `(ConferenceId, UserId)` | użytkownik jest przypisany do obsługi raz |
| `Unique Index` (filtrowany) | `Rooms` | `(ConferenceId, Name) WHERE DeletedAt IS NULL` | nazwy aktywnych sal w konferencji się nie powtarzają |
| `Check Constraint` | `Sessions` | `StartTime < EndTime` | wystąpienie ma dodatni czas trwania |
| `Check Constraint` | `SessionRatings` | `Value BETWEEN 1 AND 5` | skala ocen |
| `Exclusion Constraint` | `Sessions` | `EXCLUDE USING gist (RoomId WITH =, tstzrange(StartTime, EndTime) WITH &&)` | wystąpienia w tej samej sali nie mogą się nakładać |

Pozostałe reguły (np. termin wystąpienia w ramach terminu konferencji, brak nakładania się wystąpień jednego prelegenta, limit uczestników) sprawdzają handlery.

## Miękkie usuwanie(Soft Delete)

`Conference`, `Room`, `Speaker` i `Session` nie są fizycznie usuwane: usunięcie ustawia `DeletedAt`, a zapytania pomijają takie rekordy. Dzięki temu zapisy, check-iny i oceny powiązane z usuniętymi danymi zostają w bazie. Salę i prelegenta można usunąć dopiero wtedy, gdy nie mają aktywnych wystąpień.

## Outbox

Tabela `OutboxMessages` przechowuje zdarzenia domenowe do przetworzenia w tle ([ADR-011](../adr/ADR-011-outbox.md)). Nie ma relacji z innymi tabelami.

| Kolumna | Opis |
|---|---|
| `Type` | nazwa zdarzenia ze słownika `OutboxEventTypes`, np. `UserRegistered` |
| `Payload` | treść zdarzenia w `jsonb` |
| `OccurredAt` | czas zapisania zdarzenia |
| `NextAttemptAt` | najwcześniejszy czas następnej próby |
| `ProcessedAt` | czas przetworzenia, `NULL` dla nieprzetworzonych |
| `Attempts` | liczba nieudanych prób |
| `Error` | ostatni błąd (do 2000 znaków) |

Indeks częściowy na `NextAttemptAt` z warunkiem `WHERE "ProcessedAt" IS NULL` obejmuje tylko nieprzetworzone wiadomości, więc odpytywanie tabeli pozostaje szybkie mimo rosnącej liczby przetworzonych wpisów.

## Migracje

| Środowisko | Kiedy stosowane |
|---|---|
| `Development` | automatycznie przy starcie API |
| testy integracyjne | przy starcie kontenera PostgreSQL w testach |
| produkcja | przez workflow `deploy-to-prod` (EF migration bundle) przed wdrożeniem nowej wersji |

Jak dodać migrację, opisuje [Uruchomienie lokalne](uruchomienie.md#nowa-migracja-bazy-danych).
