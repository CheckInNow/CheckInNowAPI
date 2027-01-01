# Logi i monitoring

Wybór magazynu logów opisuje [ADR-007](../adr/ADR-007-magazyn-logow.md).

## Jak to działa

```mermaid
flowchart LR
    api[API]
    serilog[Serilog]
    otel[OpenTelemetry SDK]
    console[konsola / log App Service]
    subgraph grafana [Grafana Cloud]
        loki[Loki]
        tempo[Tempo]
        prom[Prometheus]
    end

    api -- logi --> serilog
    serilog -- logi --> console
    serilog -- logi --> otel
    api -- ślady i metryki --> otel
    otel -- logi, OTLP --> loki
    otel -- ślady, OTLP --> tempo
    otel -- metryki, OTLP --> prom
```

- **Logi** zapisuje Serilog. Trafiają na konsolę i przez OpenTelemetry do Loki.
- **Ślady** (traces) obejmują żądania HTTP, zapytania do bazy i wywołania HTTP do usług zewnętrznych.
- **Metryki** obejmują ASP.NET Core, klienta HTTP i środowisko .NET (pamięć, GC, wątki).
- Konfiguracja OpenTelemetry jest w projekcie `ServiceDefaults`. Eksport OTLP włącza się, gdy ustawiony jest `OTEL_EXPORTER_OTLP_ENDPOINT`.

Lokalnie z Aspire wszystko to widać w Aspire Dashboard, bez konta w Grafanie. Na wdrożonych środowiskach dane trafiają do Grafana Cloud, a środowiska rozróżniają atrybuty ustawione w `OTEL_RESOURCE_ATTRIBUTES`.

## Co jest logowane

| Źródło | Poziom | Treść |
|---|---|---|
| request logging (Serilog) | Information, Error dla 5xx | metoda, ścieżka, status, czas odpowiedzi |
| `LoggingBehavior` | Warning, Error dla `Failure` | nieudany wynik: nazwa żądania, użytkownik, kod i typ błędu |
| `GlobalExceptionHandler` | Error | nieobsłużony wyjątek ze stack trace |
| handlery, e-mail, usługi w tle | Information / Warning / Error | np. liczba usuniętych niepotwierdzonych kont, odwołane konferencje zablokowanego organizatora, błąd wysyłki e-maila z resetem hasła |
| `OutboxProcessingService` | Warning, Error po ostatniej próbie | nieudana wiadomość outboxu: identyfikator, typ, numer próby, termin kolejnej próby |

Logi nie zawierają haseł, tokenów ani treści żądań. Biblioteki Microsoft i klient HTTP logują od poziomu Warning. Żądania do `GET /api/admin/logs` są logowane na poziomie Debug, żeby odświeżanie panelu logów nie zaśmiecało logów.

## Panel logów administratora

```mermaid
sequenceDiagram
    actor A as Administrator
    participant F as Frontend
    participant API as API
    participant L as Loki (Grafana Cloud)

    A->>F: otwiera panel logów, ustawia filtry
    F->>API: GET /api/admin/logs?from&to&level&search&limit
    API->>API: sprawdzenie roli Admin i walidacja filtrów
    API->>L: GET /loki/api/v1/query_range (zapytanie LogQL, Basic auth)
    L-->>API: strumienie logów
    API-->>F: lista wpisów od najnowszych
    F-->>A: tabela logów
```

`GET /api/admin/logs` (rola Admin) zamienia filtry na zapytanie LogQL, odpytuje Loki przez jego HTTP API i zwraca wpisy od najnowszych:

| Parametr | Opis |
|---|---|
| `from`, `to` | zakres czasu, maks. 7 dni, domyślnie ostatnia godzina |
| `level` | np. `info`, `warn`, `error` |
| `search` | fragment treści komunikatu |
| `limit` | 1–500, domyślnie 100 |

Każdy wpis ma czas, poziom, komunikat, źródło i identyfikator śladu (`traceId`), po którym można znaleźć całe żądanie w Tempo. Retencję logów określa plan Grafana Cloud.

## Wiadomości outboxu

Stan zdarzeń w tle można sprawdzić bezpośrednio w bazie:

```sql
-- wiadomości oczekujące na ponowienie
SELECT "Id", "Type", "Attempts", "NextAttemptAt", "Error"
FROM "OutboxMessages"
WHERE "ProcessedAt" IS NULL AND "Attempts" > 0
ORDER BY "NextAttemptAt";

-- ponowienie wiadomości, które wyczerpały próby (po usunięciu przyczyny błędu)
UPDATE "OutboxMessages"
SET "Attempts" = 0, "NextAttemptAt" = now()
WHERE "ProcessedAt" IS NULL AND "Attempts" >= 5;
```

## Health checki

| Endpoint | Znaczenie |
|---|---|
| `/alive` | proces działa |
| `/health` | aplikacja jest gotowa do obsługi żądań |
