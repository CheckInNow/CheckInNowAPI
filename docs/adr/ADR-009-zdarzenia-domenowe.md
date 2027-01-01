# ADR-009: Zdarzenia domenowe między slice'ami

- **Status:** Zastąpiona przez [ADR-011](ADR-011-outbox.md) w zakresie publikowania zdarzeń
- **Data:** 15.12.2026
- **Autorzy:** Stanislav Zhuk

---

## Kontekst

Niektóre operacje mają skutki uboczne w innych częściach systemu. Zablokowanie organizatora musi usunąć jego nadchodzące i trwające konferencje oraz powiadomić uczestników e-mailem. Rejestracja użytkownika musi wysłać e-mail z potwierdzeniem adresu, a usunięcie konferencji powiadomienie dla zapisanych uczestników.

Projekt korzysta z vertical slices (ADR-001), dlatego slice `Users` nie powinien zależeć od slice'a `Conferences`. Skala projektu nie uzasadnia dodatkowej infrastruktury, takiej jak broker wiadomości.

---

## Rozważane opcje

### Opcja 1: Bezpośrednie wywołanie w handlerze
- **Zalety:**
  - najprostsza implementacja, cała logika w jednym miejscu.
- **Wady:**
  - handler blokowania użytkownika zależy od logiki konferencji i wysyłki e-maili,
  - każdy nowy skutek uboczny wymaga zmiany istniejącego handlera.

### Opcja 2: Zdarzenia w procesie przez notyfikacje MediatR
- **Zalety:**
  - MediatR jest już używany w projekcie (ADR-001),
  - slice publikujący nie wie, kto reaguje na zdarzenie,
  - nowa reakcja to nowy handler, bez zmian w istniejącym kodzie.
- **Wady:**
  - handlery wykonują się w tym samym żądaniu,
  - brak ponawiania w razie błędu.

### Opcja 3: Wzorzec outbox
- **Zalety:**
  - zdarzenie zapisywane jest w tej samej transakcji co zmiana,
  - gwarantowane dostarczenie i ponawianie.
- **Wady:**
  - wymaga tabeli outbox i procesu w tle,
  - nadmiarowe przy obecnej skali projektu.

## Decyzja

Wybrano **zdarzenia w procesie** oparte na `INotification` z **MediatR 14.3.0**. Zdarzenia (`UserRegisteredEvent`, `UserBannedEvent`, `ConferenceCancelledEvent`) publikowane są po zapisaniu głównej zmiany w bazie. Handlery znajdują się w slice'ie, który reaguje na zdarzenie, np. `Conferences/DeleteOnBan` reaguje na `UserBannedEvent` ze slice'a `Users`.

Rozwiązanie zachowuje niezależność slice'ów i nie wymaga nowej infrastruktury.

**Konsekwencje:**

- handlery wykonują się w tym samym żądaniu, co wydłuża jego czas, np. przy wysyłce wielu e-maili,
- błąd wysyłki e-maila jest logowany i nie przerywa żądania,
- błąd zapisu w bazie w handlerze nie jest ponawiany, a główna zmiana pozostaje zapisana,
- zdarzenie nie przetrwa awarii aplikacji między zapisem a obsługą,
- wzorzec outbox został rozważony i odłożony; można go dodać, gdy pojawi się potrzeba gwarantowanego dostarczenia.
