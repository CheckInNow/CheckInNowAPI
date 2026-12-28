# CI/CD i wdrożenie

## Środowiska

| Środowisko | Do czego | Kiedy się aktualizuje |
|---|---|---|
| lokalne | praca deweloperska | ręcznie (Aspire lub Docker Compose) |
| `development` | stanowisko testowe całego zespołu, frontend łączy się z nim podczas prac | automatycznie po każdym merge do `main` |
| `production` | wersja pokazywana na zewnątrz | po opublikowaniu release w GitHubie |

Oba wdrożone środowiska to osobne instancje Azure App Service uruchamiające ten sam obraz Dockera z Azure Container Registry. Każde ma własną bazę PostgreSQL, ustawienia aplikacji, konfigurację Grafana Cloud i sekrety zapisane w GitHub Environments (`development`, `production`). Frontend jest wdrażany osobno z repozytorium `CheckInNowFront`.

## Infrastruktura

```mermaid
flowchart LR
    gh[GitHub Actions]
    acr[(Azure Container<br/>Registry)]
    subgraph azure [Azure]
        dev[App Service<br/>development]
        prod[App Service<br/>production]
        kv[Key Vault]
    end
    dbdev[(PostgreSQL<br/>development)]
    dbprod[(PostgreSQL<br/>production)]
    graf[Grafana Cloud]
    mg[Mailgun]

    gh -- obraz :sha --> acr
    acr --> dev
    acr --> prod
    gh -- migracje --> dbprod
    dev --> dbdev
    prod --> dbprod
    dev --> kv
    prod --> kv
    dev --> graf
    prod --> graf
    dev --> mg
    prod --> mg
```

## Workflowy GitHub Actions

| Workflow | Wyzwalacz | Co robi |
|---|---|---|
| `build-and-test.yml` | pull request i push do `main` | restore, build z `--warnaserror` (ostrzeżenia, w tym podatności pakietów NuGet, przerywają build), wszystkie testy |
| `deploy-to-dev.yml` | push do `main` (bez zmian wyłącznie w dokumentacji), ręcznie | buduje obraz Dockera, publikuje go w ACR z tagami `:sha` i `:latest`, wdraża `:sha` na App Service `development` |
| `deploy-to-prod.yml` | opublikowanie release, ręcznie (z wyborem commita) | sprawdza, że commit jest na `main` i jego obraz istnieje w ACR, stosuje migracje bazy, wdraża ten sam obraz na App Service `production` |
| `deploy-docs.yml` | zmiany w `docs/` (PR i push do `main`), ręcznie | buduje tę dokumentację (VitePress). W PR tylko sprawdza build, po merge publikuje ją na GitHub Pages |

## Przepływ zmian

```mermaid
flowchart LR
    branch[gałąź z zadaniem] --> pr[pull request]
    pr -- build & test --> review[code review]
    review --> main[merge do main]
    main -- deploy-to-dev --> dev[development]
    main -- tag vX.Y.Z + release --> rel[release]
    rel -- deploy-to-prod --> prod[production]
```

1. Każde zadanie z backlogu realizujemy na osobnej gałęzi i zgłaszamy jako pull request do `main`, który przechodzi code review.
2. Pull request musi przejść `build-and-test`.
3. Po merge `deploy-to-dev` automatycznie aktualizuje środowisko `development`.
4. Gdy stan `main` jest gotowy do wydania, tworzymy release z tagiem w formacie SemVer (`v0.1.0`, `v0.2.0`…). Opublikowanie release uruchamia `deploy-to-prod`.

Produkcja dostaje dokładnie ten obraz, który był już przetestowany na `development` (ten sam tag `:sha`), a nie budowany od nowa.

## Migracje na produkcji

`deploy-to-prod` buduje [EF Core migration bundle](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying#bundles) z commita, który jest wdrażany, i uruchamia go z connection stringiem produkcyjnej bazy przed podmianą obrazu. Jeśli migracja się nie powiedzie, nowa wersja nie zostanie wdrożona. Na środowisku `development` migracje stosuje samo API przy starcie.

Migracje muszą być kompatybilne wstecz z poprzednią wersją aplikacji, bo przez chwilę stara wersja działa już na nowym schemacie.

## Obraz Dockera

Obraz budujemy z `src/Api/Dockerfile` w dwóch etapach. Najpierw na obrazie `sdk:10.0` aplikacja jest kompilowana i publikowana. Obraz końcowy bazuje na lżejszym `aspnet:10.0` i zawiera tylko opublikowane pliki, bez SDK i kodu źródłowego. Aplikacja działa w nim jako zwykły użytkownik, a nie root, i nasłuchuje na porcie `8080`.

## Dokumentacja

Ta strona jest generowana przez [VitePress](https://vitepress.dev) z plików Markdown w katalogu `docs/`. Lokalny podgląd:

```bash
cd docs
npm install
npm run dev
```

Nowa historyjka, ADR, persona lub retrospektywa pojawia się w menu automatycznie, jeśli plik ma nagłówek `# `. Przed publikacją build sprawdza, czy linki między stronami nie są zepsute.
