# Historyjka: Przeglądanie logów aplikacji przez administratora

## Opis

**Jako** administrator,  
**chcę** przeglądać logi aplikacji w panelu administracyjnym,  
**aby** szybko diagnozować błędy zgłaszane przez użytkowników bez logowania się na serwer.

## Kryteria akceptacji

- [ ] Logi widzi tylko użytkownik z rolą `Admin`.
- [ ] Logi są zapisywane trwale, a nie tylko na konsolę.
- [ ] Lista logów jest posortowana od najnowszych, a liczbę wpisów ogranicza parametr `limit` (1–500, domyślnie 100).
- [ ] Logi można filtrować po poziomie (np. `info`, `warn`, `error`), zakresie dat (maks. 7 dni, domyślnie ostatnia godzina) i treści komunikatu.
- [ ] Każdy wpis zawiera czas, poziom, komunikat oraz – jeśli wystąpił – szczegóły wyjątku.
- [ ] Logi nie zawierają haseł, tokenów ani innych danych wrażliwych.
- [ ] Logi starsze niż okres retencji określony przez plan Grafana Cloud są automatycznie usuwane.

## Scenariusze (Given – When – Then)

### Scenariusz 1: Przegląd ostatnich błędów

- **Zakładając, że (Given)** w ostatniej godzinie wystąpiły błędy aplikacji,
- **Gdy (When)** administrator przefiltruje logi po poziomie `error` i ostatniej godzinie,
- **Wtedy (Then)** widzi listę błędów od najnowszego wraz ze szczegółami wyjątków.

### Scenariusz 2: Wyszukiwanie po treści

- **Zakładając, że (Given)** organizator zgłosił problem z dodaniem wystąpienia,
- **Gdy (When)** administrator wyszuka logi zawierające „Session”,
- **Wtedy (Then)** widzi tylko wpisy z pasującym komunikatem.

### Scenariusz 3: Brak uprawnień

- **Zakładając, że (Given)** użytkownik nie ma roli `Admin`,
- **Gdy (When)** spróbuje pobrać logi,
- **Wtedy (Then)** system zwraca `403 Forbidden`.

## Dodatkowe informacje

### Zależności

- Decyzja o magazynie logów opisana w ADR-007 (DOC-06).
- Konto Grafana Cloud i token Loki tylko do odczytu.

### Notatki techniczne

- Serilog zapisuje logi na konsolę i przekazuje je do OpenTelemetry, które wysyła je do Grafana Cloud (Loki).
- Endpoint `GET /api/admin/logs` odczytuje logi przez API Loki z filtrami `from`, `to`, `level`, `search` i `limit`.
- Loki nie obsługuje przesunięcia (offset), dlatego zamiast stronicowania używany jest `limit`.
- Pozostało do wykonania: szczegóły wyjątku w odpowiedzi endpointu oraz wyłączenie logowania zapytań o logi na poziomie Information.

### Przypadki brzegowe

- Bardzo duża liczba wpisów – zwracane są najnowsze wpisy do wartości `limit`, starsze można pobrać przez zmianę zakresu dat.
- Brak konfiguracji lub niedostępność Loki – endpoint zwraca `503 Service Unavailable`, aplikacja działa dalej, logi trafiają na konsolę.
- Pętla logowania (odczyt logów generuje logi) – zapytania o logi nie są logowane na poziomie Information.

## Priorytet i estymacja

- **Priorytet:** Must Have
- **Estymacja (Story Points):** 9 – suma elementów backlogu: DOC-06 (#53): 2, BE-28 (#54): 5, FE-16 (Front#16): 2
- **Status:** backend – częściowo (pozostało: szczegóły wyjątku, wyłączenie logowania zapytań o logi); frontend – FE-16 – Backlog
- **Sprint docelowy:** Sprint 6
