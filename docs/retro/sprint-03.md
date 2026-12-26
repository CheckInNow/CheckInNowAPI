# Retrospektywa Sprintu 3 - Projekt "CheckInNow"

- **Data:** 2026-12-25
- **Sprint:** 2026-11-16 - 2026-11-29
- **Uczestnicy:** Julia Kozłowska, Stanislav Zhuk, Paweł Miedzieński
- **Format:** Mad-Sad-Glad (Co nas złościło, smuciło, cieszyło)

---

## 1. Podsumowanie Sprintu

**Cel Sprintu**, czyli "Umożliwienie uczestnikom zapisu na konferencję, otrzymania biletu i odprawy przy wejściu po stronie API oraz przygotowanie podstaw frontendu", **został osiągnięty**. Zrealizowaliśmy wszystkie zaplanowane zadania (30 z 30 SP). Przed czasem ukończyliśmy też BE-19 (odprawa na wystąpieniach, 3 SP), zaplanowane na Sprint 4.

### Zrealizowane zadania

| Zadanie | SP | Issue | Pull request |
|---|---|---|---|
| BE-14: Zapis na konferencję | 5 | [#32](https://github.com/CheckInNow/CheckInNowAPI/issues/32) | [#35](https://github.com/CheckInNow/CheckInNowAPI/pull/35) |
| BE-15: Bilet dla zapisu | 2 | [#33](https://github.com/CheckInNow/CheckInNowAPI/issues/33) | [#40](https://github.com/CheckInNow/CheckInNowAPI/pull/40) |
| BE-16: Blokada konta po nieudanych logowaniach, oddzielona od bana | 2 | [#31](https://github.com/CheckInNow/CheckInNowAPI/issues/31) | [#43](https://github.com/CheckInNow/CheckInNowAPI/pull/43) |
| BE-17: Odprawa uczestnika na konferencji | 5 | [#38](https://github.com/CheckInNow/CheckInNowAPI/issues/38) | [#61](https://github.com/CheckInNow/CheckInNowAPI/pull/61) |
| BE-18: Lista zapisów użytkownika | 2 | [#36](https://github.com/CheckInNow/CheckInNowAPI/issues/36) | [#62](https://github.com/CheckInNow/CheckInNowAPI/pull/62) |
| DOC-04: Wersje technologii frontendu w ADR-005 | 1 | [#20](https://github.com/CheckInNow/CheckInNowAPI/issues/20) | [#44](https://github.com/CheckInNow/CheckInNowAPI/pull/44) |
| DOC-05: Dokumentacja produktowa (PRD, backlog, historyjki, persony) | 5 | [#47](https://github.com/CheckInNow/CheckInNowAPI/issues/47) | [#60](https://github.com/CheckInNow/CheckInNowAPI/pull/60) |
| FE-01: Konfiguracja projektu frontendowego | 5 | [Front #1](https://github.com/CheckInNow/CheckInNowFront/issues/1) | [Front #17](https://github.com/CheckInNow/CheckInNowFront/pull/17), [Front #18](https://github.com/CheckInNow/CheckInNowFront/pull/18) |
| FE-02: Ekrany rejestracji, logowania i potwierdzenia adresu e-mail | 3 | [Front #2](https://github.com/CheckInNow/CheckInNowFront/issues/2) | [Front #19](https://github.com/CheckInNow/CheckInNowFront/pull/19) |

Poza zakresem sprintu: BE-19 ([#39](https://github.com/CheckInNow/CheckInNowAPI/issues/39), PR [#63](https://github.com/CheckInNow/CheckInNowAPI/pull/63)) oraz poprawka workflow wdrożenia (PR [#64](https://github.com/CheckInNow/CheckInNowAPI/pull/64)).

---

## 2. Co poszło dobrze? (Co nas cieszyło)

- **Szybkie `code reviews`:** Większość pull requestów scalaliśmy w ciągu kilku godzin od otwarcia, więc nie blokowaliśmy się nawzajem.
- **Dokładne estymaty po korekcie:** W trakcie sprintu poprawiliśmy początkowe estymaty. Po tej zmianie dobrze oddawały nakład pracy, a cały zakres zmieścił się w sprincie.
- **Cel sprintu został osiągnięty:** API obsługuje ścieżkę od zapisu, przez bilet, do odprawy przy wejściu, a frontend ma gotowe podstawy do budowy kolejnych widoków.

---

## 3. Co można poprawić? (Co nas złościło i smuciło)

- **Nieprecyzyjna dokumentacja:** Pierwsza wersja dokumentacji wymagała późniejszych poprawek.
- **Nieprecyzyjny backlog:** Zadania nie były odpowiednio podzielone na sprinty, a początkowe estymaty były błędne. Wymagało to poprawek już w trakcie sprintu.

---

## 4. Główne Wnioski i Plan Działania

### Problem 1: Nieprecyzyjna dokumentacja i backlog

- **Przyczyna:** Sprint rozpoczęliśmy bez dopracowanego podziału zadań na sprinty i bez zweryfikowanych estymat. Pełna dokumentacja produktowa i backlog powstały dopiero w jego trakcie.
- **Działanie 1:** **Przeglądamy backlog i dokumentację przed rozpoczęciem każdego sprintu.** Sprawdzamy przypisanie zadań do sprintów i wspólnie weryfikujemy estymaty, zanim zaczniemy pracę.
- **Odpowiedzialna:** Project Manager pisząca dokumentację.

---

## 5. Podsumowanie Retrospektywy

Sprint 3 był udany. Osiągnęliśmy cel, a estymaty po korekcie w trakcie sprintu okazały się trafne. W kolejnych sprintach zadbamy o to, aby podział zadań, estymaty i dokumentacja były dopracowane jeszcze przed rozpoczęciem pracy.
