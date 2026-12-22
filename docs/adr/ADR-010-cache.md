# ADR-010: Cache odczytów

- **Status:** Zaakceptowana
- **Data:** 21.12.2026
- **Autorzy:** Stanislav Zhuk

---

## Kontekst

Najczęściej wywoływane endpointy to odczyty publicznych danych: lista konferencji, szczegóły konferencji oraz sale, prelegenci i agenda. Dane te zmieniają się rzadko, a każdy odczyt trafia do bazy PostgreSQL. Statystyki konferencji wykonują kilka agregacji przy każdym odświeżeniu widoku organizatora.

Po zmianie danych użytkownik musi od razu widzieć nowy stan. Wdrożona instancja działa jako jedna instancja Azure App Service, a lokalnie Aspire uruchamia Redis. Aplikacja musi działać zarówno z Redisem, jak i bez niego.

[ADR-002](ADR-002-baza-danych.md) wybrał HybridCache z Redisem jako L2. Ten dokument opisuje, co jest cache'owane, jak dane są unieważniane po zmianach i dlaczego Redis jest opcjonalny.

---

## Rozważane opcje

### Opcja 1: Brak cache
- **Zalety:**
  - brak dodatkowego kodu i ryzyka nieaktualnych danych.
- **Wady:**
  - każdy odczyt trafia do bazy, także dla danych, które prawie się nie zmieniają.

### Opcja 2: IMemoryCache
- **Zalety:**
  - prosty i wbudowany w .NET.
- **Wady:**
  - brak unieważniania grupy wpisów (np. wszystkich stron agendy jednej konferencji),
  - brak ochrony przed jednoczesnym ładowaniem tego samego klucza przez wiele żądań,
  - przy kilku instancjach każda ma osobny, niespójny cache.

### Opcja 3: IDistributedCache (Redis)
- **Zalety:**
  - wspólny cache dla wielu instancji.
- **Wady:**
  - każdy odczyt to zapytanie sieciowe do Redisa,
  - Redis staje się wymaganym zasobem także dla jednej instancji,
  - brak unieważniania po tagach.

### Opcja 4: HybridCache z tagami
- **Zalety:**
  - cache w pamięci (L1) z opcjonalnym cache rozproszonym (L2),
  - unieważnianie wielu wpisów jednym tagiem,
  - ochrona przed jednoczesnym ładowaniem tego samego klucza: przy wielu równoległych żądaniach zapytanie do bazy wykonuje się raz.
- **Wady:**
  - nowsza biblioteka, mniej materiałów niż dla IMemoryCache.

## Decyzja

Wybrano **HybridCache** (`Microsoft.Extensions.Caching.Hybrid` 10.11.0) ukryty za interfejsem `ICacheService` w warstwie Application, tak aby handlery nie zależały od konkretnej biblioteki.

- Redis jest rejestrowany tylko wtedy, gdy ustawiony jest connection string `cache`. Bez niego HybridCache korzysta wyłącznie z pamięci. Lokalnie Aspire uruchamia Redis, a wdrożona instancja działa bez niego, ponieważ jest jedną instancją, a zewnętrzny Redis dodałby opóźnienie.
- Cache obejmuje publiczną listę konferencji, szczegóły konferencji, sale, prelegentów i agendę (domyślnie 5 minut, w pamięci 2 minuty) oraz statystyki konferencji (30 sekund).
- Wpisy mają tagi: `conferences` dla listy i `conference:{id}` dla wszystkich danych jednej konferencji. Tworzenie, zmiana i usunięcie konferencji, sali, prelegenta lub wystąpienia, a także blokada organizatora, unieważniają odpowiednie tagi zaraz po zapisie w bazie.
- Dane zależne od użytkownika (moje zapisy, mój plan, moje oceny) nie są cache'owane. Sprawdzenie właściciela przed statystykami wykonuje się przy każdym żądaniu.

**Konsekwencje:**

- po zmianie danych użytkownik od razu widzi nowy stan, bo zapis unieważnia tag konferencji,
- zmiana jednej sali unieważnia wszystkie dane konferencji (także prelegentów i statystyki); to celowe uproszczenie, ponieważ dane są ze sobą powiązane (np. agenda zawiera nazwy sal),
- unieważnienie tagu nie usuwa wpisów fizycznie, tylko zapisuje czas unieważnienia; wpis utworzony wcześniej jest traktowany jako nieaktualny przy następnym odczycie,
- filtr nadchodzących i minionych konferencji zależy od bieżącego czasu, więc konferencja, która właśnie się rozpoczęła, może do 5 minut pozostać na liście nadchodzących,
- statystyki mogą być nieaktualne do 30 sekund, ponieważ zapisy, check-iny i oceny nie unieważniają cache,
- przy skalowaniu do kilku instancji trzeba ustawić Redis, inaczej każda instancja będzie miała osobny cache.
