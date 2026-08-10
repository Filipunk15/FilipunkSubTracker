# FilipunkSubTracker (SubTrackerPro)

🇨🇿 [Čeština](#čeština) &nbsp;|&nbsp; 🇬🇧 [English](#english)

---

## Čeština

**SubTrackerPro** je webová aplikace pro správu opakovaných plateb a předplatných — s podporou více měn, sdílení předplatných mezi uživateli a skupinového rozúčtování (např. rodinné/domácnostní účty).

### Hlavní funkce

- **Účty a přihlášení** — registrace s potvrzením e-mailu, reset hesla, dvoufaktorové ověření (TOTP + recovery kódy), přehled a správa aktivních relací (refresh tokeny, odhlášení ze všech zařízení)
- **Předplatná** — evidence částky, měny, cyklu platby, kategorie a data další platby; přepočet do preferované měny podle aktuálního kurzu
- **Sdílení 1:1** — pozvání dalšího uživatele ke sdílení předplatného, QR platba (česká "QR platba"/SPAYD) pro úhradu podílu
- **Skupiny** — víceuživatelské rozúčtování jednoho předplatného mezi členy skupiny podle procentuálního podílu
- **Administrace** — správa uživatelů a plánů, statistiky, log viewer, správa tiketů podpory
- **Podpora** — formulář pro nahlášení problému/dotazu, e-mailová upozornění (blížící se platba, přihlášení z nového zařízení, změny účtu)
- **Lokalizace** — čeština a angličtina

### Architektura

| Projekt | Popis |
|---|---|
| `SubTrackerPro.Server` | ASP.NET Core 8 Web API — ASP.NET Identity, JWT autentizace s refresh tokeny, EF Core + SQL Server, Serilog, rate limiting, e-maily přes MailKit, generování QR plateb (QRCoder), kurzy měn (Frankfurter API) |
| `SubTrackerPro` | Blazor WebAssembly klient |
| `SubTrackerPro.Tests` | xUnit testy (kontrolery, služby, DTO validace, entity) |

### Požadavky

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (nebo LocalDB) pro `SubTrackerPro.Server`
- SMTP účet pro odesílání e-mailů (volitelné pro lokální vývoj — bez nastavení odesílání e-mailů selže)

### Spuštění lokálně

1. **Naklonujte repozitář** a otevřete `SubTrackerPro.sln`.

2. **Nastavte konfiguraci serveru** (`SubTrackerPro.Server`):
   - `ConnectionStrings:DefaultConnection` v `appsettings.json` (nebo přes `dotnet user-secrets`/proměnné prostředí)
   - `Jwt:Key` — **musí být nastaven mimo Development prostředí** přes proměnnou prostředí (`Jwt__Key`) nebo secrets store; v `appsettings.Development.json` je pro pohodlí lokálního vývoje vývojářský klíč, který **nikdy nepoužívejte v produkci**
   - `Smtp:*` — přihlašovací údaje k SMTP serveru pro odesílání e-mailů
   - `AllowedOrigins` — CORS whitelist pro adresu klienta

   Databázová schémata se při startu aplikace automaticky migrují (`db.Database.MigrateAsync()`), není potřeba spouštět `dotnet ef database update` ručně.

3. **Nastavte adresu API pro klienta** v `SubTrackerPro/wwwroot/appsettings.json` (`ApiBaseUrl`), výchozí hodnota `https://localhost:56133` odpovídá výchozímu launch profilu serveru.

4. **Spusťte oba projekty** (např. `dotnet run --project SubTrackerPro.Server` a `dotnet run --project SubTrackerPro`, nebo přes Visual Studio se startup projekty pro oba projekty).

### Testy

```bash
dotnet test SubTrackerPro.Tests/SubTrackerPro.Tests.csproj
```

Testy běží nad EF Core InMemory databází, žádné externí služby nejsou potřeba.

### CI

Na každý push a pull request na `main` proběhne automaticky build a testy — viz `.github/workflows/ci.yml`.

---

## English

**SubTrackerPro** is a web app for tracking recurring payments and subscriptions — with multi-currency support, 1:1 subscription sharing between users, and group-based cost splitting (e.g. for families/households).

### Key features

- **Accounts & auth** — registration with email confirmation, password reset, two-factor authentication (TOTP + recovery codes), active session management (refresh tokens, revoke all sessions)
- **Subscriptions** — track amount, currency, billing cycle, category and next billing date; converted to your preferred currency using live exchange rates
- **1:1 sharing** — invite another user to share a subscription, with a payment QR code (Czech "QR platba"/SPAYD) for settling their share
- **Groups** — split a single subscription's cost across multiple group members by percentage
- **Admin panel** — user and plan management, stats, log viewer, support ticket management
- **Support** — an issue/question form, email notifications (upcoming payments, new-device logins, account changes)
- **Localization** — Czech and English

### Architecture

| Project | Description |
|---|---|
| `SubTrackerPro.Server` | ASP.NET Core 8 Web API — ASP.NET Identity, JWT auth with refresh tokens, EF Core + SQL Server, Serilog, rate limiting, email via MailKit, payment QR generation (QRCoder), exchange rates (Frankfurter API) |
| `SubTrackerPro` | Blazor WebAssembly client |
| `SubTrackerPro.Tests` | xUnit tests (controllers, services, DTO validation, entities) |

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (or LocalDB) for `SubTrackerPro.Server`
- An SMTP account for sending email (optional for local dev — email sending will fail without it configured)

### Running locally

1. **Clone the repo** and open `SubTrackerPro.sln`.

2. **Configure the server** (`SubTrackerPro.Server`):
   - `ConnectionStrings:DefaultConnection` in `appsettings.json` (or via `dotnet user-secrets`/environment variables)
   - `Jwt:Key` — **must be set outside Development** via an environment variable (`Jwt__Key`) or a secrets store; `appsettings.Development.json` ships a development-only key for local convenience that **must never be used in production**
   - `Smtp:*` — SMTP credentials for sending email
   - `AllowedOrigins` — CORS allow-list for the client's origin

   The database schema is migrated automatically on startup (`db.Database.MigrateAsync()`) — no need to run `dotnet ef database update` manually.

3. **Point the client at the API** in `SubTrackerPro/wwwroot/appsettings.json` (`ApiBaseUrl`); the default `https://localhost:56133` matches the server's default launch profile.

4. **Run both projects** (e.g. `dotnet run --project SubTrackerPro.Server` and `dotnet run --project SubTrackerPro`, or set both as startup projects in Visual Studio).

### Tests

```bash
dotnet test SubTrackerPro.Tests/SubTrackerPro.Tests.csproj
```

Tests run against an EF Core InMemory database — no external services required.

### CI

Every push and pull request to `main` triggers an automated build and test run — see `.github/workflows/ci.yml`.
