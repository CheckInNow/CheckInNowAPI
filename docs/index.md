---
layout: home

hero:
  name: CheckInNow
  text: Dokumentacja projektu
  tagline: System do zarządzania konferencjami, agendą i check-inem uczestników przez kody QR
  actions:
    - theme: brand
      text: PRD
      link: /prd
    - theme: alt
      text: Dokumentacja techniczna
      link: /tech/
    - theme: alt
      text: Historyjki
      link: /stories/story-01
    - theme: alt
      text: ADR
      link: /adr/ADR-001-architektura

features:
  - title: Dokumentacja techniczna
    details: Jak działa system, architektura, model danych, uruchomienie lokalne, konfiguracja, CI/CD i testy.
    link: /tech/
  - title: Historyjki użytkownika
    details: Kryteria akceptacji, scenariusze i status realizacji backendu i frontendu.
    link: /stories/story-01
  - title: Decyzje architektoniczne
    details: Architektura, baza danych, uwierzytelnianie, logi, cache i inne decyzje w formie ADR.
    link: /adr/ADR-001-architektura
  - title: Event storming
    details: Ustalenia z warsztatu event stormingu dla poszczególnych obszarów domeny.
    link: /event-storming/event-storming
---

## Środowiska

| Środowisko | API (dokumentacja Scalar) |
|---|---|
| Testowe (`development`) | [checkinnowapiwebapp…azurewebsites.net](https://checkinnowapiwebapp-ayf7aadjgwfrdcdq.polandcentral-01.azurewebsites.net/scalar/v1) |
| Produkcyjne (`production`) | [checkinwebappprod…azurewebsites.net](https://checkinwebappprod-dkf5fpcsbgcfgvhp.polandcentral-01.azurewebsites.net/scalar/v1) |

Jak uruchomić system lokalnie, opisuje [Getting started](tech/uruchomienie.md).
