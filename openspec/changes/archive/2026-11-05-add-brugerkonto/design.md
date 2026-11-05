# Design

## Context

Se `proposal.md` for motivation og `specs/brugerstyring-adgang/spec.md` for adfærdskrav. API- og klientprojekterne er nu kun et .NET 10-skelet: API'et hoster Blazor WebAssembly-klienten på samme domæne, men har hverken database, Identity eller autentificeringsendpoints. Der findes ingen OpenSpec-kapabiliteter endnu.

Løsningen skal følge domænemodellen, hvor `Bruger` er Identity-brugeren, og hver `Bruger` har præcis ét `Byggeprojekt`. ADR-0007 kræver cookie-baseret Identity-login på samme domæne, ADR-0005 kræver Radzen til UI, og ADR-0008 fastlægger EF Core med SQL Server.

## Goals / Non-Goals

**Goals:**

- Etablere den første vedvarende datamodel for `Bruger` og `Byggeprojekt`.
- Gøre konto-oprettelse, login, logout og cookie-session tilgængelige for Blazor WASM-klienten via API'et.
- Etablere en reproducerbar LocalDB-udviklingsdatabase med den første EF Core-migration.
- Oprette konto og tilhørende byggeprojekt atomisk, så en vellykket konto aldrig mangler sit ene byggeprojekt.

**Non-Goals:**

- Opbygge dashboardets indhold eller vise byggeprojektet i sidemenuen.
- Implementere kontosletning, dokumenter eller efterfølgende domæneentiteter.
- Indføre JWT, CORS eller klientadgang til database og Identity.

## Decisions

### Identity og datamodel

API-projektet definerer `Bruger` som en afledning af ASP.NET Core Identitys brugerklasse og `Byggeprojekt` som en EF Core-entitet med en obligatorisk, unik relation til `Bruger`. `Byggeprojekt` oprettes sammen med brugeren i samme transaktion; fejler projektoprettelsen, må kontoen ikke bestå.

`ByggevaernetDbContext` afleder fra `IdentityDbContext<Bruger>` og indeholder `DbSet<Byggeprojekt>`. Fluent-konfigurationen håndhæver én-til-én-relationen med en unik fremmednøgle fra `Byggeprojekt` til `Bruger`. Identity-tabellerne og byggeprojekt-tabellen oprettes af den samme migration.

Dette genbruger Identity som den eneste brugertabel og følger domænemodellen. Relationen fra `Bruger` til `Byggeprojekt` konfigureres med kaskadesletning (`DeleteBehavior.Cascade`) allerede i den første migration, jf. ADR-0008. En separat `Bruger`-domænetabel fravælges, fordi den ville duplikere Identity-data og bryde den gældende model.

### EF Core, LocalDB og første migration

API-projektet refererer EF Core SQL Server-provider, EF Core design-time-værktøjer og de Identity-komponenter, der ikke allerede leveres af den delte ASP.NET Core-platform. `Program.cs` registrerer `ByggevaernetDbContext` med SQL Server og læser forbindelsesstrengen fra konfiguration.

`appsettings.Development.json` indeholder alene udviklingsforbindelsen `ConnectionStrings:Byggevaernet`, der peger på `(localdb)\MSSQLLocalDB` og databasen `Byggevaernet`. Forbindelsesstrengen bliver i API-projektet og placeres ikke i klienten.

Efter model og DbContext er tilføjet, genereres den første code-first-migration i API-projektet med `dotnet ef migrations add InitialCreate --project src\Byggevaernet.Api --startup-project src\Byggevaernet.Api`. Migrationen anvendes lokalt med `dotnet ef database update --project src\Byggevaernet.Api --startup-project src\Byggevaernet.Api`. Udviklingsdatabasen oprettes ikke implicit ved opstart; migrationen er den eksplicitte og reproducerbare ændringsmekanisme.

### Cookie-baseret API-adgang

API'et konfigurerer ASP.NET Core Identity med de uændrede standardkrav til adgangskoder og med cookie-autentifikation. En cookie udløber efter 14 dages inaktivitet; fornyelse ved brugeraktivitet bevarer dermed en aktiv session. Middleware-rækkefølgen inkluderer både autentifikation og autorisation, og alle endpoints kræver en autentificeret bruger undtagen konto-oprettelse og login.

API'et udstiller anonyme endpoints for oprettelse og login samt et autoriseret endpoint for logout. Login og ukendt e-mail returnerer den samme generiske fejl. Oprettelsesfejl bygger på Identity's valideringsfejl, men oversættes til dansk med en egen `IdentityErrorDescriber`, så brugeren får danske beskeder om eksisterende e-mail og manglende adgangskodekrav (US-1.1 kriterie 2 og 4).  Klienten kalder API'et med samme-domæne-cookies inkluderet og bruger DTO'er i Shared og Refit-interfaces i Client; API-entiteter sendes aldrig til klienten.

En minimal beskyttet dashboard-rute er login-målet. Når en session er udløbet eller mangler, leder klientens autentifikationshåndtering brugeren til login i stedet for at vise beskyttet indhold. Radzen-komponenter bruges til felter, valideringsfejl, knapper og vis/skjul-adgangskoder.

### Teststrategi

Unit tests dækker den deterministiske validerings- og konto-oprettelseslogik, inklusive oprettelse af nøjagtigt ét byggeprojekt og ingen konto ved fejl. Testnavne henviser til den relevante user story og det relevante kriterie. HTTP- og cookieflow verificeres med fokuserede integrationstests, hvor det er nødvendigt for at dække login, logout og autorisation uden at kræve en lokal SQL Server-instans i almindelige unit tests.
Integrationstests bruger `WebApplicationFactory` med SQLite i hukommelsen, så de kan køre i CI uden LocalDB. SQLite understøtter transaktioner, hvilket er nødvendigt for at verificere, at kontoen rulles tilbage, hvis oprettelsen af byggeprojektet fejler.

## Risks / Trade-offs

- [LocalDB findes ikke på alle udviklermaskiner] → Udviklingsopsætningen dokumenteres med kravet om LocalDB; andre miljøer angiver en SQL Server-forbindelsesstreng via konfiguration.
- [Cookie fra WASM-klienten bliver ikke sendt med API-kald] → Klientens HTTP-handler konfigureres eksplicit til at inkludere same-origin-credentials, og login/logout testes som HTTP-flow.
- [Delvist oprettet konto eller byggeprojekt] → Oprettelsen kører i én database-transaktion og ruller tilbage ved fejl.
- [Identity-fejl kan afsløre kontoeksistens ved login] → Login svarer altid med den samme generiske fejl for ukendt e-mail og forkert adgangskode.
- [Dashboardet er ikke implementeret i denne change] → Der oprettes kun den minimale beskyttede destination; visning af byggeprojektet forbliver uden for scope.
- [Oprettelse afslører, om en e-mail er registreret] → Accepteret afvejning: US-1.1 kriterie 2 kræver en fejlbesked ved eksisterende e-mail af hensyn til brugervenligheden. Login afslører det ikke.
- [Login låser ikke konti efter gentagne forsøg] → `lockoutOnFailure: false` er accepteret: kontolåsning er ikke et krav, og den giver mulighed for at låse andre brugere ude. Beskyttelse mod gentagne login-forsøg er en kendt begrænsning i proof of concept.
- [Logout ugyldiggør ikke cookien på serveren] → Logout sletter cookien i browseren, men en kopieret cookie virker indtil udløb, fordi cookien selv bærer identiteten. Kan løses ved at opdatere sikkerhedsstemplet ved logout, men er ikke et krav i proof of concept.

## Migration Plan

1. Tilføj pakker, entiteter, DbContext, konfiguration og den første migration.
2. Kør migrationen mod LocalDB i udvikling, og verificer at Identity- og byggeprojekt-tabeller oprettes.
3. Ved rollback før senere changes er databasen ny og uden brugerdata; rollback sker ved at rulle den første migration tilbage eller fjerne den lokalt. Efter data findes, kræver rollback en sikker backup og en særskilt databeskyttelsesplan.
