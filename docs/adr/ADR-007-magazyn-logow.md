# ADR-007: Magazyn logów

- **Status:** Zaakceptowana
- **Data:** 20.12.2026
- **Autorzy:** Julia Kozłowska

---

## Kontekst

Administrator musi mieć możliwość przeglądania logów aplikacji w panelu, bez logowania się na serwer (US-15). Logi zapisywane były wyłącznie na konsolę kontenera i ginęły przy każdym restarcie, dlatego nie było z czego ich odczytać.

Magazyn logów musi przetrwać restart i wdrożenie, umożliwiać filtrowanie po czasie, poziomie i treści oraz nie zajmować ograniczonego miejsca w bazie danych aplikacji (Supabase). Skala projektu nie uzasadnia utrzymywania własnego serwera logów.

---

## Rozważane opcje

### Opcja 1: Tabela w PostgreSQL (sink Serilog)
- **Zalety:**
  - korzysta z istniejącej bazy, bez nowej usługi,
  - proste filtrowanie i stronicowanie w SQL.
- **Wady:**
  - logi zajmują limit miejsca w Supabase i obciążają bazę aplikacji,
  - wymaga dodatkowej tabeli, indeksów i własnego mechanizmu usuwania starych wpisów,
  - przy awarii bazy nie można zapisać ani odczytać logów.

### Opcja 2: Pliki w kontenerze
- **Zalety:**
  - najprostsza konfiguracja, bez zewnętrznych usług.
- **Wady:**
  - pliki giną przy restarcie i wdrożeniu, tak jak logi z konsoli,
  - wyszukiwanie i filtrowanie trzeba zaimplementować samodzielnie.

### Opcja 3: Własny serwer Seq lub ELK
- **Zalety:**
  - rozbudowane wyszukiwanie i gotowy interfejs do przeglądania logów,
  - pełna kontrola nad danymi i okresem retencji.
- **Wady:**
  - dodatkowy serwer do uruchomienia, opłacenia i utrzymania,
  - ELK ma duże wymagania sprzętowe, nadmiarowe przy obecnej skali projektu.

### Opcja 4: Grafana Cloud (Loki)
- **Zalety:**
  - usługa zarządzana, bez własnego serwera,
  - przyjmuje dane z OpenTelemetry, które jest już używane w projekcie (ADR-001),
  - logi, metryki i ślady w jednym miejscu.
- **Wady:**
  - zależność od zewnętrznej usługi i limitów jej planu,
  - API Loki nie obsługuje przesunięcia (offset), więc nie ma klasycznego stronicowania.

## Decyzja

Wybrano **Grafana Cloud (Loki)**. Logi z Serilog przekazywane są do **OpenTelemetry** i wysyłane protokołem OTLP (`OpenTelemetry.Exporter.OpenTelemetryProtocol` 1.21.0). Wysyłanie włączane jest tylko wtedy, gdy ustawiona jest zmienna `OTEL_EXPORTER_OTLP_ENDPOINT`. Logi nadal trafiają również na konsolę.

Administrator odczytuje logi przez endpoint `GET /api/admin/logs`, dostępny tylko dla roli `Admin`. Backend pobiera wpisy z API Loki (`/loki/api/v1/query_range`) za pomocą tokenu tylko do odczytu. Token pozostaje po stronie backendu i nie trafia do frontendu. Odczyt wymaga ustawienia `LOKI_URL`, `LOKI_USER`, `LOKI_TOKEN` i `LOKI_SERVICE_NAME`.

Rozwiązanie zapewnia trwałe logi bez obciążania bazy danych i bez utrzymywania dodatkowego serwera.

**Konsekwencje:**

- logi nie zajmują limitu miejsca w Supabase,
- metryki i ślady wysyłane są tą samą konfiguracją co logi,
- okres retencji zależy od planu Grafana Cloud, a nie od aplikacji,
- endpoint zwraca `503 Service Unavailable`, gdy Loki nie jest skonfigurowane lub nie odpowiada; pozostałe funkcje aplikacji działają dalej,
- zamiast stronicowania endpoint przyjmuje parametr `limit` (1–500, domyślnie 100), a starsze wpisy pobiera się przez zmianę zakresu dat,
- jedno zapytanie obejmuje maksymalnie 7 dni, a bez podania dat zwracana jest ostatnia godzina.
