# REST API

Pełna, zawsze aktualna specyfikacja (modele żądań i odpowiedzi, kody błędów) jest generowana z kodu i dostępna w Scalarze pod `/scalar/v1` (zob. [Uruchomienie lokalne](uruchomienie.md#adresy-po-uruchomieniu)). Ta strona opisuje konwencje i daje przegląd zasobów. Styl API opisuje [ADR-004](../adr/ADR-004-api.md).

## Konwencje

- Wszystkie trasy zaczynają się od `/api`. Zasoby należące do konferencji są zagnieżdżone pod `/api/conferences/{conferenceId}`.
- Identyfikatory to UUIDv7.
- Dane w formacie JSON, nazwy pól w camelCase, daty w ISO 8601 z przesunięciem strefy (zapisywane w UTC).
- Częściowa aktualizacja przez `PATCH`: pominięte pola się nie zmieniają.
- `PUT` dla operacji idempotentnych „ustaw” (dodanie do planu, ocena wystąpienia).
- Listy są stronicowane parametrami `page` (domyślnie 1) i `pageSize` (zwykle domyślnie 10) i zwracają `items`, `page`, `pageSize`, `totalCount`, `totalPages`, `hasNextPage`, `hasPreviousPage`.
- Uwierzytelnianie nagłówkiem `Authorization: Bearer <accessToken>`.
- Błędy w formacie ProblemDetails z polem `errorCode` (zob. [Obsługa błędów](architektura.md#obsługa-błedow)).

## Kody odpowiedzi

| Kod | Znaczenie |
|---|---|
| `200` / `201` / `204` | sukces (odczyt / utworzenie / brak treści) |
| `400` | błędne dane wejściowe lub naruszona reguła walidacji |
| `401` | brak lub nieważny access token |
| `403` | brak uprawnień (rola, własność zasobu, niepotwierdzony e-mail) |
| `404` | zasób nie istnieje lub jest usunięty |
| `409` | konflikt ze stanem (np. bilet już użyty, konferencja jeszcze się nie zaczęła) |
| `429` | przekroczony limit żądań |
| `503` | zależność zewnętrzna niedostępna lub nieskonfigurowana (np. logi) |

## Zasoby

Kolumna „Dostęp”: **publiczny** – bez logowania, **zalogowany** – dowolny zalogowany użytkownik, **Organizer** / **Admin** – wymagana rola. Dodatkowe warunki (np. tylko właściciel konferencji) sprawdza API.

### Konto – `/api/identity`

| Metoda i trasa | Opis | Dostęp |
|---|---|---|
| `POST /register` | rejestracja, wysyła link potwierdzający | publiczny |
| `POST /confirm-email` | potwierdzenie e-maila tokenem z linku | publiczny |
| `POST /resend-verification` | ponowne wysłanie linku | publiczny, limit |
| `POST /login` | logowanie e-mailem i hasłem | publiczny |
| `POST /google` | logowanie przez Google | publiczny |
| `POST /refresh` | nowy access token na podstawie refresh tokena | publiczny |
| `POST /logout` | unieważnienie refresh tokena | zalogowany |
| `GET /me` | profil zalogowanego użytkownika: role, potwierdzenie e-maila, czy konto ma hasło | zalogowany |
| `POST /forgot-password` | link do resetu hasła (zawsze `204`) | publiczny, limit |
| `POST /reset-password` | nowe hasło tokenem z linku | publiczny, limit |
| `POST /change-password` | zmiana hasła | zalogowany, limit |

### Konferencje – `/api/conferences`

| Metoda i trasa | Opis | Dostęp |
|---|---|---|
| `GET /` | lista z wyszukiwaniem i filtrem `upcoming`/`past` | publiczny |
| `GET /{id}` | szczegóły | publiczny |
| `GET /my` | konferencje bieżącego organizatora | Organizer |
| `GET /staffed` | konferencje, w których użytkownik jest obsługą wejścia | zalogowany |
| `POST /` | utworzenie | Organizer |
| `PATCH /{id}` | edycja | Organizer, właściciel |
| `DELETE /{id}` | odwołanie (miękkie usunięcie, e-mail do uczestników) | Organizer, właściciel |
| `GET /{id}/statistics` | statystyki zapisów, obecności i ocen | Organizer, właściciel |

### Sale, prelegenci, agenda

| Metoda i trasa | Opis | Dostęp |
|---|---|---|
| `GET /api/conferences/{id}/rooms` | sale | publiczny |
| `POST`, `PATCH /{roomId}`, `DELETE /{roomId}` | zarządzanie salami | Organizer, właściciel |
| `GET /api/conferences/{id}/speakers` | prelegenci | publiczny |
| `POST`, `PATCH /{speakerId}`, `DELETE /{speakerId}` | zarządzanie prelegentami | Organizer, właściciel |
| `GET /api/conferences/{id}/sessions` | agenda (stronicowana) | publiczny |
| `GET /api/conferences/{id}/sessions/{sessionId}` | szczegóły wystąpienia | publiczny |
| `POST`, `PATCH /{sessionId}`, `DELETE /{sessionId}` | zarządzanie agendą | Organizer, właściciel |

### Zapisy i bilety

| Metoda i trasa | Opis | Dostęp |
|---|---|---|
| `POST /api/conferences/{id}/registrations` | zapis bieżącego użytkownika | zalogowany, potwierdzony e-mail |
| `GET /api/conferences/{id}/registrations` | lista zapisanych z wyszukiwaniem | Organizer, właściciel |
| `GET /api/conferences/{id}/registrations/{registrationId}` | szczegóły zapisu | uczestnik lub właściciel |
| `GET /api/conferences/{id}/registrations/{registrationId}/ticket` | bilet z kodem | uczestnik |
| `DELETE /api/conferences/{id}/registrations/{registrationId}` | rezygnacja przed startem konferencji | uczestnik |
| `GET /api/registrations/my` | moje zapisy | zalogowany |

### Obsługa wejścia i check-in

| Metoda i trasa | Opis | Dostęp |
|---|---|---|
| `GET /api/conferences/{id}/staff` | lista obsługi wejścia | Organizer, właściciel |
| `POST /api/conferences/{id}/staff` | przypisanie użytkownika | Organizer, właściciel |
| `DELETE /api/conferences/{id}/staff/{userId}` | usunięcie przypisania | Organizer, właściciel |
| `POST /api/conferences/{id}/check-ins` | skan biletu przy wejściu na konferencję | właściciel lub obsługa |
| `POST /api/conferences/{id}/sessions/{sessionId}/check-ins` | skan biletu przy wejściu na wystąpienie | właściciel lub obsługa |

### Plan i oceny

| Metoda i trasa | Opis | Dostęp |
|---|---|---|
| `GET /api/conferences/{id}/plan` | mój plan z oznaczonymi kolizjami | zalogowany |
| `PUT /api/conferences/{id}/plan/sessions/{sessionId}` | dodanie do planu, zwraca kolidujące wystąpienia | zalogowany |
| `DELETE /api/conferences/{id}/plan/sessions/{sessionId}` | usunięcie z planu | zalogowany |
| `PUT /api/conferences/{id}/sessions/{sessionId}/rating` | ocena 1–5 lub jej zmiana | uczestnik obecny na wystąpieniu |
| `GET /api/conferences/{id}/sessions/{sessionId}/rating` | moja ocena | zalogowany |

### Administracja

| Metoda i trasa | Opis | Dostęp |
|---|---|---|
| `GET /api/admin/users` | lista użytkowników z wyszukiwaniem | Admin |
| `GET /api/admin/users/{id}` | szczegóły z rolami | Admin |
| `POST`, `DELETE /api/admin/users/{id}/roles/organizer` | nadanie / odebranie roli organizatora | Admin |
| `POST /api/admin/users/{id}/ban`, `/unban` | zablokowanie / odblokowanie konta | Admin |
| `GET /api/admin/logs` | logi aplikacji z filtrami `from`, `to`, `level`, `search`, `limit` | Admin |