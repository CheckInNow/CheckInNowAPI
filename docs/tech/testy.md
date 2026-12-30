# Testy

Strategię testowania opisuje [ADR-006](../adr/ADR-006-testowanie.md). Wszystkie testy uruchamia jedno polecenie:

```bash
cd src
dotnet test CheckInNow.slnx
```

Ten sam zestaw uruchamia CI przy każdym pull requeście (zob. [CI/CD](wdrozenie.md#workflowy-github-actions)).

## Rodzaje testów

| Projekt | Co sprawdza | Liczba testów* |
|---|---|---|
| `Application.UnitTests` | handlery, walidatory, behaviory, wybrane usługi infrastruktury | ok. 580 |
| `Architecture.Tests` | reguły zależności między warstwami i konwencje | 9 |
| `Api.IntegrationTests` | całe API na prawdziwym PostgreSQL: ograniczenia bazy i współbieżność | 8 |

\* liczba metod testowych w chwili pisania; testy parametryzowane (`[Theory]`) mają więcej przypadków.

Narzędzia: xUnit v3, FluentAssertions, NSubstitute, NetArchTest, Testcontainers.

## Testy jednostkowe

- Handler dostaje prawdziwy `AppDbContext` na bazie EF Core InMemory (`TestDbContextFactory`), a usługi zewnętrzne (e-mail, bieżący użytkownik, weryfikacja Google, Loki) są zastępowane przez NSubstitute.
- Każdy test tworzy własną, pustą bazę, więc testy są od siebie niezależne.
- Walidatory testujemy osobno: poprawne dane i każda reguła z osobna.
- Struktura testu: `// Arrange`, `// Act`, `// Assert`.
- Nazwy testów opisują zachowanie, np. `Handle_Should_Return_Conflict_When_Ticket_Already_Scanned`.

Baza InMemory nie wymusza ograniczeń PostgreSQL (unikalne indeksy, `CHECK`, `EXCLUDE`) ani transakcji, dlatego te zachowania sprawdzają testy integracyjne.

## Testy architektury

Testy w `Architecture.Tests` (NetArchTest) pilnują, żeby:

- `Domain` nie zależał od `Application`, `Infrastructure` ani `Api`,
- `Application` nie zależał od `Infrastructure` ani `Api`,
- `Infrastructure` nie zależał od `Api`,
- handlery i walidatory były `sealed`,
- identyfikatory encji nie miały publicznego settera.

## Testy integracyjne

`Api.IntegrationTests` uruchamia całe API przez `WebApplicationFactory` na PostgreSQL w kontenerze (Testcontainers), z zastosowanymi migracjami. E-mail, weryfikacja Google i odczyt logów są podmienione na atrapy, a atrapa e-maila zapamiętuje odbiorców i może symulować błąd wysyłki. Procesor outboxu odpytuje tabelę co 100 ms. Testy wysyłają prawdziwe żądania HTTP z tokenem JWT.

Sprawdzają przede wszystkim to, czego nie widać w testach jednostkowych:

| Obszar | Scenariusz |
|---|---|
| check-in | równoczesne skany tego samego biletu: tylko jeden się udaje, reszta dostaje `409` |
| zapisy | równoczesne zapisy nie przekraczają limitu uczestników |
| agenda | równoczesne dodanie nakładających się wystąpień w tej samej sali: powstaje tylko jedno |
| sale | unikalna nazwa sali w konferencji, nazwa usuniętej sali może zostać użyta ponownie |
| oceny | baza odrzuca ocenę spoza zakresu 1–5 |
| konferencje | wyszukiwanie bez rozróżniania wielkości liter, statystyki dla wystąpienia bez ocen |
| outbox | rejestracja, odwołanie konferencji i blokada organizatora wysyłają e-maile przez outbox, każdy uczestnik dostaje dokładnie jeden |
| outbox | nieudana wiadomość dostaje błąd i termin kolejnej próby, nie jest ponawiana przed nim ani po wyczerpaniu prób |
| outbox | błąd wysyłki jednego e-maila ponawia tylko ten e-mail |
| outbox | kilka równoległych procesorów przetwarza każdą wiadomość dokładnie raz (`FOR UPDATE SKIP LOCKED`) |

Wymagają uruchomionego Dockera. Pierwsze uruchomienie pobiera obraz PostgreSQL, więc trwa dłużej.

## Testy ręczne

Do ręcznego sprawdzania endpointów służy Scalar.
