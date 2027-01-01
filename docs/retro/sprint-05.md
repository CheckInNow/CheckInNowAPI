# Retrospektywa Sprintu 5 - Projekt "CheckInNow"

- **Data:** 2027-01-01
- **Sprint:** 2026-12-14 - 2026-12-27
- **Uczestnicy:** Julia Kozłowska, Stanislav Zhuk, Paweł Miedzieński
- **Format:** Mad-Sad-Glad (Co nas złościło, smuciło, cieszyło)

---

## 1. Podsumowanie Sprintu

**Cel Sprintu**, czyli "Dokończenie prac backendowych, wdrożenie produkcyjne oraz przygotowanie widoków biletu, skanera QR i planu konferencji", **został osiągnięty częściowo**. Dokończyliśmy prace backendowe i wdrożyliśmy backend na produkcję, ale nie powstały zaplanowane widoki frontendu.

Z zakresu 47 SP zamknęliśmy 34 SP (72%), w całości po stronie backendu i dokumentacji. Zadania frontendowe (13 SP) przenieśliśmy do Sprintu 6.

W trakcie sprintu rozszerzyliśmy zakres o trzy zadania backendowe (BE-50 do BE-52, razem 11 SP). Zrezygnowaliśmy też z zadania BE-47 (zmiana adresu e-mail, 3 SP, [#80](https://github.com/CheckInNow/CheckInNowAPI/issues/80)), którego nie wliczamy do zakresu.

### Zrealizowane zadania

| Zadanie | SP | Issue | Pull request |
|---|---|---|---|
| BE-24: Konto administratora na produkcji i wdrożenie produkcyjne | 2 | [#50](https://github.com/CheckInNow/CheckInNowAPI/issues/50) | [#101](https://github.com/CheckInNow/CheckInNowAPI/pull/101) |
| BE-26: Ocenianie wystąpień | 2 | [#51](https://github.com/CheckInNow/CheckInNowAPI/issues/51) | [#95](https://github.com/CheckInNow/CheckInNowAPI/pull/95) |
| BE-27: Statystyki konferencji | 4 | [#52](https://github.com/CheckInNow/CheckInNowAPI/issues/52) | [#97](https://github.com/CheckInNow/CheckInNowAPI/pull/97) |
| BE-44: Testy integracyjne z prawdziwą bazą PostgreSQL | 5 | [#77](https://github.com/CheckInNow/CheckInNowAPI/issues/77) | [#109](https://github.com/CheckInNow/CheckInNowAPI/pull/109) |
| BE-46: Zmiana hasła | 2 | [#78](https://github.com/CheckInNow/CheckInNowAPI/issues/78) | [#99](https://github.com/CheckInNow/CheckInNowAPI/pull/99) |
| BE-48: Zabezpieczenie limitu uczestników przy równoczesnych zapisach | 2 | [#76](https://github.com/CheckInNow/CheckInNowAPI/issues/76) | [#100](https://github.com/CheckInNow/CheckInNowAPI/pull/100) |
| BE-50: Pamięć podręczna z HybridCache | 6 | [#96](https://github.com/CheckInNow/CheckInNowAPI/issues/96) | [#107](https://github.com/CheckInNow/CheckInNowAPI/pull/107) |
| BE-51: Ustawianie pierwszego hasła przez link z wiadomości e-mail | 3 | [#102](https://github.com/CheckInNow/CheckInNowAPI/issues/102) | [#105](https://github.com/CheckInNow/CheckInNowAPI/pull/105) |
| BE-52: Logowanie operacji zakończonych niepowodzeniem | 2 | [#103](https://github.com/CheckInNow/CheckInNowAPI/issues/103) | [#106](https://github.com/CheckInNow/CheckInNowAPI/pull/106) |
| DOC-06: ADR-007 (magazyn logów) | 2 | [#53](https://github.com/CheckInNow/CheckInNowAPI/issues/53) | [#104](https://github.com/CheckInNow/CheckInNowAPI/pull/104) |
| DOC-08: ADR-008 (przechowywanie kluczy Data Protection) | 2 | [#91](https://github.com/CheckInNow/CheckInNowAPI/issues/91) | [#94](https://github.com/CheckInNow/CheckInNowAPI/pull/94) |
| DOC-09: ADR-009 (zdarzenia domenowe) | 2 | [#92](https://github.com/CheckInNow/CheckInNowAPI/issues/92) | [#94](https://github.com/CheckInNow/CheckInNowAPI/pull/94) |
| DOC-10: Retrospektywy Sprintów 3 i 4 | - | [#93](https://github.com/CheckInNow/CheckInNowAPI/issues/93) | [#111](https://github.com/CheckInNow/CheckInNowAPI/pull/111) |

### Zadania przeniesione do Sprintu 6

| Zadanie | SP | Issue |
|---|---|---|
| FE-03: Logowanie przez Google (przeniesione wcześniej ze Sprintu 4) | 2 | [Front #3](https://github.com/CheckInNow/CheckInNowFront/issues/3) |
| FE-09: Widok biletu z kodem QR | 2 | [Front #9](https://github.com/CheckInNow/CheckInNowFront/issues/9) |
| FE-10: Mobilny skaner biletów QR | 5 | [Front #10](https://github.com/CheckInNow/CheckInNowFront/issues/10) |
| FE-11: Widok planu konferencji | 3 | [Front #11](https://github.com/CheckInNow/CheckInNowFront/issues/11) |
| FE-12: Oznaczanie nakładających się wystąpień w planie | 1 | [Front #12](https://github.com/CheckInNow/CheckInNowFront/issues/12) |

---

## 2. Co poszło dobrze? (Co nas cieszyło)

- **Wdrożenie:** Wdrożyliśmy backend na środowisko produkcyjne (PR [#101](https://github.com/CheckInNow/CheckInNowAPI/pull/101)).
- **Dokończenie prac backendowych:** Dodaliśmy ostatnie duże funkcje API, czyli oceny wystąpień i statystyki konferencji. Nadrobiliśmy też zaległości ze Sprintu 4: testy integracyjne i zabezpieczenie limitu uczestników.

---

## 3. Co można poprawić? (Co nas złościło i smuciło)

- **Nieuwzględniona przerwa świąteczna:** Harmonogram sprintów nie przewidywał przerwy świątecznej, mimo że przypadała ona na końcówkę sprintu. Był to błąd Project Managerki.
- **Niezrealizowane zadania frontendu:** Nie ukończyliśmy żadnego z zadań frontendowych zaplanowanych na ten sprint, ponieważ frontendowiec miał problemy z wdrożeniem funkcjonalności.
- **Opóźnienia w obowiązkach Project Managerki:** Ze względu na sprawy prywatne Project Managerka brała mniejszy udział w sprincie, co spowodowało większe opóźnienie w jej obowiązkach. Finalnie zostało ono nadrobione.

---

## 4. Główne Wnioski i Plan Działania

### Problem 1: Nieuwzględniona przerwa świąteczna

- **Przyczyna:** Przy układaniu harmonogramu sprintów Project Managerka nie uwzględniła świąt, więc zaplanowany zakres nie odpowiadał faktycznej dostępności zespołu.
- **Działanie 1:** **Przed rozpoczęciem sprintu sprawdzamy dni wolne i dostępność zespołu.** Zakres sprintu dopasowujemy do faktycznej liczby dni pracy.
- **Odpowiedzialna:** Project Managerka.

### Problem 2: Niezrealizowane zadania frontendu

- **Przyczyna:** Problemy frontendowca z wdrożeniem zaplanowanych funkcjonalności.
- **Działanie 1:** **Przenosimy zadania FE-03 oraz FE-09 do FE-12 (13 SP) do Sprintu 6.**
- **Odpowiedzialny:** Frontendowiec.

---

## 5. Podsumowanie Retrospektywy

Sprint 5 zakończył się częściowym osiągnięciem celu. Dokończyliśmy prace backendowe i wdrożyliśmy backend na produkcję, ale zadania frontendowe przeszły do Sprintu 6. W kolejnym sprincie skupimy się na ich ukończeniu, a przy planowaniu będziemy uwzględniać dni wolne i dostępność zespołu.
