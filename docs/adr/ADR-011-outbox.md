# ADR-011: Outbox dla zdarzeń domenowych

- **Status:** Zaakceptowana
- **Data:** 30.12.2026
- **Autorzy:** Stanislav Zhuk

---

## Kontekst

[ADR-009](ADR-009-zdarzenia-domenowe.md) wprowadził zdarzenia w procesie: zdarzenie jest publikowane przez MediatR po zapisaniu zmiany, a handlery wykonują się w tym samym żądaniu. W praktyce pojawiły się problemy:

- odwołanie konferencji z wieloma uczestnikami wysyła wszystkie e-maile w trakcie żądania, więc organizator czeka na odpowiedź,
- błąd wysyłki e-maila jest tylko logowany, więc uczestnik nigdy nie dostaje wiadomości,
- awaria aplikacji między zapisem zmiany a obsługą zdarzenia powoduje utratę zdarzenia, np. konferencje zablokowanego organizatora pozostają aktywne,
- przy kaskadzie zdarzeń (blokada organizatora, odwołanie konferencji, e-maile) błąd w środku zostawia system w niespójnym stanie.

Potrzebne jest gwarantowane przetworzenie zdarzeń z ponawianiem, bez wydłużania żądań i bez nowej infrastruktury.

---

## Rozważane opcje

### Opcja 1: Pozostawienie zdarzeń w procesie (ADR-009)
- **Zalety:**
  - brak zmian w kodzie.
- **Wady:**
  - wszystkie problemy opisane w kontekście pozostają.

### Opcja 2: Broker wiadomości (RabbitMQ, Azure Service Bus)
- **Zalety:**
  - standardowe rozwiązanie, wspiera wiele instancji i konsumentów.
- **Wady:**
  - nowa infrastruktura i dodatkowy koszt,
  - wysłanie wiadomości do brokera nie jest częścią transakcji bazy danych, więc bez outboxa nadal można stracić zdarzenie albo wysłać je mimo wycofania zmiany.

### Opcja 3: Biblioteka zadań w tle (Hangfire)
- **Zalety:**
  - gotowe ponawianie i panel do podglądu zadań.
- **Wady:**
  - duża zależność z własnymi tabelami,
  - zlecenie zadania odbywa się osobnym połączeniem, poza transakcją zmiany.

### Opcja 4: Własny outbox w PostgreSQL
- **Zalety:**
  - zdarzenie zapisywane jest w tej samej transakcji co zmiana,
  - brak nowej infrastruktury, istniejące handlery MediatR działają bez zmian w logice,
  - pełna kontrola nad ponawianiem.
- **Wady:**
  - własny kod do utrzymania,
  - zdarzenia są obsługiwane z opóźnieniem wynikającym z odpytywania tabeli.

## Decyzja

Wybrano **własny outbox w PostgreSQL**.

- Handler zamiast publikować zdarzenie dodaje je przez `IDomainEventQueue.Add`. Implementacja `DatabaseDomainEventQueue` dodaje wpis do tabeli `OutboxMessages` w tym samym `AppDbContext`, więc zdarzenie zapisuje się tym samym `SaveChanges` co zmiana. Tam, gdzie zmianę zapisuje ASP.NET Core Identity (rejestracja, blokada), całość jest objęta transakcją z `IUnitOfWork`.
- Tabela przechowuje typ i treść zdarzenia (`jsonb`), czas zdarzenia, czas przetworzenia, liczbę prób, czas następnej próby i ostatni błąd. Nazwy typów pochodzą ze słownika `OutboxEventTypes`, a nie z nazw klas, dzięki czemu zmiana nazwy klasy nie psuje zapisanych wiadomości.
- `OutboxProcessingService` (usługa w tle) pobiera jedną wiadomość naraz przez `SELECT … FOR UPDATE SKIP LOCKED`, publikuje zdarzenie przez MediatR i ustawia `ProcessedAt` w tej samej transakcji co zmiany wykonane przez handlery. Dzięki `SKIP LOCKED` kilka procesorów (np. stara i nowa wersja aplikacji podczas wdrożenia) nie przetworzy tej samej wiadomości.
- Przed publikacją ustawiany jest savepoint. Przy błędzie zmiany handlerów są wycofywane do savepointu, a w tej samej transakcji zapisywane są: liczba prób, błąd i czas następnej próby (1 min, 5 min, 30 min, 2 h, z losowym rozrzutem ±20%). Po 5 nieudanych próbach wiadomość nie jest już ponawiana i zostaje w tabeli z błędem.
- Handlery zdarzeń nie przechwytują błędów, aby nieudana wiadomość mogła zostać ponowiona.
- Procesor odczekuje `Outbox:PollingInterval` (domyślnie 5 s) tylko wtedy, gdy nie ma nic do przetworzenia. Gdy wiadomości czekają, przetwarza je jedna po drugiej bez przerw.
- Odwołanie konferencji nie wysyła e-maili bezpośrednio. `ConferenceCancelledEvent` tworzy osobną wiadomość `CancellationEmailRequestedEvent` dla każdego uczestnika, a nowe wiadomości i oznaczenie zdarzenia jako przetworzonego zapisują się w jednej transakcji. Błąd wysyłki jednego e-maila ponawia tylko ten e-mail.

Przepływ przy blokadzie organizatora:

```mermaid
flowchart LR
    ban[Blokada użytkownika] --> e1[UserBannedEvent]
    e1 --> e2[ConferenceCancelledEvent<br/>dla każdej konferencji]
    e2 --> e3[CancellationEmailRequestedEvent<br/>dla każdego uczestnika]
    e3 --> mail[E-mail]
```

Każdy krok to osobna wiadomość w outboxie, przetwarzana w osobnej transakcji.

**Konsekwencje:**

- żądania nie czekają na wysyłkę e-maili, a e-maile wychodzą z opóźnieniem do jednego interwału odpytywania,
- dostarczenie jest typu at-least-once: awaria między wysłaniem e-maila a zatwierdzeniem transakcji powoduje ponowne wysłanie, więc w rzadkich przypadkach uczestnik może dostać e-mail dwa razy,
- wiadomości, które wyczerpały próby, zostają w tabeli z błędem; po usunięciu przyczyny można je ponowić, zerując `Attempts` i `NextAttemptAt`,
- przetworzone wiadomości zostają w tabeli; czyszczenie starych wiadomości można dodać, gdy tabela urośnie,
- nowe zdarzenie trzeba dodać do słownika `OutboxEventTypes`, inaczej zapis zdarzenia kończy się wyjątkiem,
- decyzja zastępuje sposób publikowania zdarzeń z ADR-009; podział handlerów między slice'y pozostaje bez zmian,
- przejście na broker wiadomości nie wymaga zmian w handlerach: wystarczy, że procesor zamiast publikować przez MediatR przekaże wiadomość do brokera.
