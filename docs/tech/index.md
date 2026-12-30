# Przegląd systemu

CheckInNow to system do organizowania konferencji. Organizator tworzy konferencję, dodaje sale i prelegentów i układa agendę. Uczestnik zapisuje się na konferencję, dostaje bilet z kodem QR, układa własny plan wystąpień, a po wystąpieniach je ocenia. Obsługa wejścia skanuje bilety przy wejściu na konferencję i na poszczególne wystąpienia. Organizator widzi statystyki obecności i ocen, a administrator zarządza użytkownikami i przegląda logi aplikacji.

Ten dział jest przeznaczony dla osoby, która dołącza do projektu: opisuje, jak system jest zbudowany, jak go uruchomić lokalnie i jak jest wdrażany. Wymagania biznesowe opisuje [PRD](../prd.md), a decyzje architektoniczne [ADR](../adr/ADR-001-architektura.md).

## Repozytoria

| Repozytorium | Zawartość |
|---|---|
| [CheckInNow/CheckInNowAPI](https://github.com/CheckInNow/CheckInNowAPI) | Backend (REST API), dokumentacja projektu, konfiguracja CI/CD |
| [CheckInNow/CheckInNowFront](https://github.com/CheckInNow/CheckInNowFront) | Frontend (aplikacja webowa) |

## Komponenty

```mermaid
flowchart LR
    user([Użytkownik<br/>przeglądarka])
    front[Frontend<br/>aplikacja SPA]
    api[CheckInNow API<br/>.NET 10, Azure App Service]
    db[(PostgreSQL)]
    redis[(Redis<br/>opcjonalnie)]
    mail[Mailgun / Mailpit<br/>e-mail]
    google[Google<br/>logowanie]
    grafana[Grafana Cloud<br/>Loki, Tempo, Prometheus]
    kv[Azure Key Vault<br/>klucze Data Protection]

    user --> front
    front -- REST + JWT --> api
    front -. Google ID token .-> google
    api --> db
    api --> redis
    api --> mail
    api -- weryfikacja tokenu --> google
    api -- OTLP: logi, ślady, metryki --> grafana
    api -- odczyt logów dla admina --> grafana
    api --> kv
```

| Komponent | Rola |
|---|---|
| Frontend | Interfejs użytkownika. Komunikuje się z API przez REST, przechowuje access i refresh token. |
| API | Cała logika biznesowa, autoryzacja i walidacja. Udostępnia dokumentację OpenAPI (Scalar). |
| PostgreSQL | Główna baza danych: dane domenowe, konta (ASP.NET Identity), klucze Data Protection. |
| Redis | Drugi poziom cache (HybridCache). Bez Redisa API działa z samym cache w pamięci. |
| Mailgun / Mailpit | Wysyłka e-maili (potwierdzenie konta, reset hasła, odwołanie konferencji). Lokalnie Mailpit przechwytuje wszystkie wiadomości. |
| Google | Logowanie przez Google: frontend dostaje ID token, API go weryfikuje. |
| Grafana Cloud | Logi (Loki), ślady (Tempo) i metryki (Prometheus) wysyłane przez OpenTelemetry. Administrator czyta logi przez endpoint API. |
| Azure Key Vault | Szyfrowanie kluczy Data Protection, których używają tokeny w linkach e-mail. |

## Role użytkowników

| Rola | Co może |
|---|---|
| Gość (bez logowania) | Przeglądać listę konferencji, szczegóły, sale, prelegentów i agendę. |
| `User` (uczestnik) | Zapisać się na konferencję, pobrać bilet, układać własny plan, oceniać wystąpienia. Może zostać przypisany do obsługi wejścia konkretnej konferencji. |
| `Organizer` | Tworzyć i edytować własne konferencje z salami, prelegentami i agendą, przypisywać obsługę wejścia, skanować bilety, oglądać statystyki. |
| `Admin` | Nadawać i odbierać rolę organizatora, blokować użytkowników, przeglądać logi aplikacji. Administrator jest jeden. |

Obsługa wejścia nie jest osobną rolą systemową: to zwykły użytkownik przypisany do konkretnej konferencji przez jej organizatora.

## Główne przepływy

### Rejestracja i potwierdzenie e-maila

```mermaid
sequenceDiagram
    actor U as Użytkownik
    participant F as Frontend
    participant A as API
    participant DB as PostgreSQL
    participant O as Procesor outboxu
    participant M as E-mail

    U->>F: formularz rejestracji
    F->>A: POST /api/identity/register
    A->>DB: konto (niepotwierdzone) i UserRegisteredEvent w outboxie, jedna transakcja
    A-->>F: 200 OK
    O->>DB: pobranie wiadomości z outboxu
    O->>M: e-mail z linkiem (ważny 24 h)
    O->>DB: oznaczenie wiadomości jako przetworzonej
    U->>F: kliknięcie w link
    F->>A: POST /api/identity/confirm-email
    A->>DB: oznaczenie e-maila jako potwierdzonego
    A-->>F: 204 No Content
```

E-mail wysyła w tle procesor outboxu, więc odpowiedź nie czeka na wysyłkę, a nieudana wysyłka jest ponawiana ([ADR-011](../adr/ADR-011-outbox.md)). Konta, które nie zostały potwierdzone w ciągu 7 dni, są usuwane przez usługę działającą w tle (`UnconfirmedUserCleanupService`, uruchamiana co godzinę).

### Zapis na konferencję i check-in

```mermaid
sequenceDiagram
    actor U as Uczestnik
    actor S as Obsługa wejścia
    participant A as API
    participant DB as PostgreSQL

    U->>A: POST /api/conferences/{id}/registrations
    A->>DB: sprawdzenie limitu miejsc i terminu, zapis
    A-->>U: 201 Created
    U->>A: GET .../registrations/{id}/ticket
    A-->>U: kod biletu (frontend generuje z niego QR)
    Note over U,S: dzień konferencji
    S->>A: POST /api/conferences/{id}/check-ins (kod z QR)
    A->>DB: sprawdzenie uprawnień, terminu i wcześniejszego użycia
    alt pierwszy skan
        A->>DB: zapis ConferenceCheckIn
        A-->>S: 201 + imię i nazwisko uczestnika
    else bilet już użyty
        A-->>S: 409 Ticket.AlreadyScanned
    else nieznany bilet
        A-->>S: 404 Ticket.Invalid
    end
```

Skan na wejściu na wystąpienie działa tak samo (`POST .../sessions/{sessionId}/check-ins`). Jeśli uczestnik nie był jeszcze zeskanowany przy wejściu na konferencję, wpis wejścia na konferencję tworzy się automatycznie. Kod QR generuje i odczytuje wyłącznie frontend, API operuje na samym kodzie biletu.

### Ocena wystąpienia

Uczestnik może ocenić wystąpienie (1–5) dopiero po jego zakończeniu i tylko wtedy, gdy był na nim zeskanowany. Ocenę można później zmienić (`PUT .../rating`). Organizator widzi średnie oceny i frekwencję w statystykach konferencji.
