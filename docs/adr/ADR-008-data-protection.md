# ADR-008: Przechowywanie kluczy Data Protection

- **Status:** Zaakceptowana
- **Data:** 15.12.2026
- **Autorzy:** Stanislav Zhuk

---

## Kontekst

ASP.NET Core Data Protection szyfruje tokeny potwierdzenia adresu e-mail i resetu hasła. Domyślnie klucze zapisywane są w systemie plików kontenera, który jest czyszczony przy każdym restarcie i wdrożeniu w Azure App Service. Po restarcie aplikacja generowała nowe klucze, a linki wysłane wcześniej w e-mailach przestawały działać.

Klucze muszą przetrwać restart i wdrożenie, nie mogą być przechowywane jawnym tekstem w środowisku produkcyjnym, a lokalne uruchomienie nie powinno wymagać konta w Azure.

---

## Rozważane opcje

### Opcja 1: System plików kontenera
- **Zalety:**
  - brak dodatkowej konfiguracji.
- **Wady:**
  - klucze giną przy każdym restarcie i wdrożeniu,
  - klucze nie są szyfrowane.

### Opcja 2: Azure Blob Storage + Azure Key Vault
- **Zalety:**
  - oficjalnie zalecane rozwiązanie dla aplikacji w Azure,
  - klucze zaszyfrowane kluczem z Key Vault.
- **Wady:**
  - dodatkowy zasób w Azure do utworzenia, skonfigurowania i opłacenia,
  - lokalnie wymaga emulatora lub osobnej konfiguracji.

### Opcja 3: Baza danych + Azure Key Vault
- **Zalety:**
  - korzysta z istniejącej bazy PostgreSQL, bez nowego zasobu do przechowywania,
  - klucze zaszyfrowane kluczem z Key Vault,
  - lokalnie działa bez Azure.
- **Wady:**
  - klucze trafiają do tej samej bazy co dane aplikacji i do jej kopii zapasowych,
  - wymaga dodatkowej tabeli i migracji.

## Decyzja

Wybrano **bazę danych** (`Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` 10.0.16, tabela `DataProtectionKeys`) z szyfrowaniem kluczem z **Azure Key Vault** (`Azure.Extensions.AspNetCore.DataProtection.Keys` 1.6.4). Dostęp do Key Vault odbywa się przez managed identity aplikacji (`Azure.Identity` 1.21.0, `DefaultAzureCredential`), bez sekretów w konfiguracji.

Szyfrowanie włączane jest tylko wtedy, gdy ustawiony jest parametr `DataProtection:KeyVaultKeyId`. Lokalnie parametr jest opcjonalny, więc projekt uruchamia się bez Azure. Nazwa aplikacji ustawiona jest na stałe (`CheckInNow`), aby klucze były wspólne dla wszystkich instancji.

Rozwiązanie nie wymaga nowego zasobu do przechowywania, a baza i tak musi przetrwać restart aplikacji.

**Konsekwencje:**

- tokeny w e-mailach pozostają ważne po restarcie i wdrożeniu,
- usunięcie lub wyłączenie klucza w Key Vault unieważnia wszystkie wydane tokeny i uniemożliwia odczyt zapisanych kluczy,
- lokalnie klucze przechowywane są w bazie bez szyfrowania,
- migracja `AddDataProtectionKeys` musi zostać zastosowana przed uruchomieniem aplikacji.
