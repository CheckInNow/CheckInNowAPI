# Retrospektywa Sprintu 4 - Projekt "CheckInNow"

- **Data:** 2026-12-25
- **Sprint:** 2026-11-30 - 2026-12-13
- **Uczestnicy:** Julia Kozłowska, Stanislav Zhuk, Paweł Miedzieński
- **Format:** Mad-Sad-Glad (Co nas złościło, smuciło, cieszyło)

---

## 1. Podsumowanie Sprintu

**Cel Sprintu**, czyli "Udostępnienie uczestnikom własnego planu konferencji, rozszerzenie narzędzi organizatora i administratora w API oraz przygotowanie widoków zarządzania konferencją i zapisów", **został osiągnięty**, choć widoki frontendu scaliliśmy dzień po zakończeniu sprintu.

Z zakresu 56 SP do końca sprintu zamknęliśmy 42 SP (75%), czyli cały zakres backendu. Prace nad frontendem trwały przez cały sprint, a zadania FE-04 do FE-08 (12 SP) zamknęliśmy 14 grudnia. Łącznie daje to 54 z 56 SP (96%). Zadanie FE-03 (logowanie przez Google, 2 SP) z przyczyn niezależnych od zespołu przenieśliśmy do Sprintu 5.

W trakcie sprintu świadomie rozszerzyliśmy zakres o sześć zadań backendowych (BE-39 do BE-43 oraz BE-49, razem 16 SP).

### Zrealizowane zadania

| Zadanie | SP | Issue | Pull request |
|---|---|---|---|
| BE-19: Odprawa na wystąpieniach (ukończona 28 listopada, przed startem sprintu) | 3 | [#39](https://github.com/CheckInNow/CheckInNowAPI/issues/39) | [#63](https://github.com/CheckInNow/CheckInNowAPI/pull/63) |
| BE-20: Skanowanie biletów przez obsługę wejścia | 4 | [#48](https://github.com/CheckInNow/CheckInNowAPI/issues/48) | [#83](https://github.com/CheckInNow/CheckInNowAPI/pull/83) |
| BE-21: Ulubione wystąpienia | 3 | [#41](https://github.com/CheckInNow/CheckInNowAPI/issues/41) | [#68](https://github.com/CheckInNow/CheckInNowAPI/pull/68) |
| BE-22: Ostrzeżenia o nakładających się wystąpieniach w planie | 3 | [#42](https://github.com/CheckInNow/CheckInNowAPI/issues/42) | [#70](https://github.com/CheckInNow/CheckInNowAPI/pull/70) |
| BE-23: Filtrowanie konferencji (nadchodzące i zakończone) | 2 | [#37](https://github.com/CheckInNow/CheckInNowAPI/issues/37) | [#69](https://github.com/CheckInNow/CheckInNowAPI/pull/69) |
| BE-25: Reset hasła | 3 | [#49](https://github.com/CheckInNow/CheckInNowAPI/issues/49) | [#85](https://github.com/CheckInNow/CheckInNowAPI/pull/85) |
| BE-28: Trwałe logi i endpoint logów dla administratora | 5 | [#54](https://github.com/CheckInNow/CheckInNowAPI/issues/54) | [#73](https://github.com/CheckInNow/CheckInNowAPI/pull/73) |
| BE-29: Edycja i usuwanie sal oraz prelegentów | 3 | [#55](https://github.com/CheckInNow/CheckInNowAPI/issues/55) | [#81](https://github.com/CheckInNow/CheckInNowAPI/pull/81) |
| BE-39: Wylogowanie | 2 | [#66](https://github.com/CheckInNow/CheckInNowAPI/issues/66) | [#67](https://github.com/CheckInNow/CheckInNowAPI/pull/67) |
| BE-40: Usuwanie konferencji zbanowanego organizatora | 5 | [#71](https://github.com/CheckInNow/CheckInNowAPI/issues/71) | [#82](https://github.com/CheckInNow/CheckInNowAPI/pull/82) |
| BE-41: Poprawka błędu 500 przy logowaniu przez Google z pustym tokenem | 1 | [#72](https://github.com/CheckInNow/CheckInNowAPI/issues/72) | [#73](https://github.com/CheckInNow/CheckInNowAPI/pull/73) |
| BE-42: Trwałe przechowywanie kluczy Data Protection | 4 | [#74](https://github.com/CheckInNow/CheckInNowAPI/issues/74) | [#88](https://github.com/CheckInNow/CheckInNowAPI/pull/88) |
| BE-43: Kontrola dat konferencji względem istniejących wystąpień | 2 | [#75](https://github.com/CheckInNow/CheckInNowAPI/issues/75) | [#89](https://github.com/CheckInNow/CheckInNowAPI/pull/89) |
| BE-49: Wyszukiwanie na listach konferencji i zapisów | 2 | [#84](https://github.com/CheckInNow/CheckInNowAPI/issues/84) | [#90](https://github.com/CheckInNow/CheckInNowAPI/pull/90) |
| FE-04: Tworzenie i edycja konferencji (scalone 14 grudnia) | 3 | [Front #4](https://github.com/CheckInNow/CheckInNowFront/issues/4) | [Front #22](https://github.com/CheckInNow/CheckInNowFront/pull/22) |
| FE-05: Zarządzanie salami (scalone 14 grudnia) | 1 | [Front #5](https://github.com/CheckInNow/CheckInNowFront/issues/5) | [Front #23](https://github.com/CheckInNow/CheckInNowFront/pull/23) |
| FE-06: Zarządzanie prelegentami (scalone 14 grudnia) | 1 | [Front #6](https://github.com/CheckInNow/CheckInNowFront/issues/6) | [Front #23](https://github.com/CheckInNow/CheckInNowFront/pull/23) |
| FE-07: Publiczna lista konferencji i edytor agendy (scalone 14 grudnia) | 5 | [Front #7](https://github.com/CheckInNow/CheckInNowFront/issues/7) | [Front #23](https://github.com/CheckInNow/CheckInNowFront/pull/23) |
| FE-08: Zapis na konferencję i widok zapisów (scalone 14 grudnia) | 2 | [Front #8](https://github.com/CheckInNow/CheckInNowFront/issues/8) | [Front #24](https://github.com/CheckInNow/CheckInNowFront/pull/24) |

---

## 2. Co poszło dobrze? (Co nas cieszyło)

- **Szybkie `code reviews`:** Większość pull requestów scalaliśmy tego samego lub następnego dnia, mimo dużej liczby zmian.
- **Dobra komunikacja:** Na bieżąco uzgadnialiśmy zmiany, a decyzję o rozszerzeniu zakresu podjęliśmy świadomie.
- **Sprawne rozwiązywanie problemów:** Pojawiły się drobne problemy techniczne, na przykład z wolumenem PostgreSQL 18 w Dockerze (PR [#86](https://github.com/CheckInNow/CheckInNowAPI/pull/86)), ale szybko je naprawiliśmy.

---

## 3. Co można poprawić? (Co nas złościło i smuciło)

- **Drobne zaległości w kodzie:** Część prac została do dokończenia po sprincie. W backendzie były to między innymi testy integracyjne z prawdziwą bazą PostgreSQL ([#77](https://github.com/CheckInNow/CheckInNowAPI/issues/77)) i zabezpieczenie limitu uczestników przy równoczesnych zapisach ([#76](https://github.com/CheckInNow/CheckInNowAPI/issues/76)), a we frontendzie scalenie widoków FE-04 do FE-08.

---

## 4. Główne Wnioski i Plan Działania

### Problem 1: Drobne zaległości w kodzie

- **Przyczyna:** Zakres sprintu był znacznie większy niż w Sprincie 3 (56 SP wobec 30 SP), a część zadań doszła już w jego trakcie.
- **Działanie 1:** **Zaległości zapisujemy jako osobne zadania i planujemy na początku kolejnego sprintu.** Większe zmiany dzielimy na mniejsze pull requesty i scalamy je na bieżąco.
- **Odpowiedzialny:** Zespół deweloperski.

---

## 5. Podsumowanie Retrospektywy

Sprint 4 miał najszerszy dotychczas zakres i zakończył się osiągnięciem celu, z niewielkim opóźnieniem po stronie frontendu. Szybkie `code reviews` i dobra komunikacja pozwoliły nam sprawnie pracować mimo dodatkowych zadań. W kolejnym sprincie skupimy się na nadrobieniu zaległości i częstszym scalaniu mniejszych zmian.
