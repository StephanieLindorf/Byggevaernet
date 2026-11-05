# Tasks

## 1. Data og Identity-grundlag

- [x] 1.1 Tilføj EF Core SQL Server-, EF Core design-time- og `Microsoft.AspNetCore.Identity.EntityFrameworkCore`-pakkerne i API-projektet samt `Microsoft.AspNetCore.Mvc.Testing` og `Microsoft.EntityFrameworkCore.Sqlite` i testprojektet, og verificer med `dotnet restore`.
- [x] 1.2 Implementer `Bruger`, `Byggeprojekt` og `ByggevaernetDbContext` med Identity som eneste brugertabel og en obligatorisk én-til-én-relation, og verificer modelkonfigurationen med en fokuseret test. Relationen fra `Bruger` til `Byggeprojekt` konfigureres med kaskadesletning (ADR-0008).
- [x] 1.3 Konfigurer Identity, cookie-autentifikation med 14 dages inaktivitetsudløb, autentifikations-/autorisationmiddleware og LocalDB-forbindelsesstreng kun i API-projektet; verificer ved opstart og konfigurationskontrol for US-1.4 kriterie 2.
- [x] 1.4 Opret den første EF Core-migration for Identity- og byggeprojekttabellerne og anvend den mod LocalDB med `dotnet ef database update --project src\Byggevaernet.Api --startup-project src\Byggevaernet.Api`.

## 2. Konto-oprettelse

- [x] 2.1 Opret Shared DTO'er, Refit-kontrakt og anonymt API-endpoint for konto-oprettelse uden at eksponere EF-entiteter; verificer med en API-test for US-1.1 kriterie 1.
- [x] 2.2 Implementer atomisk konto-oprettelse med Identity, automatisk login og præcis ét tilknyttet byggeprojekt; verificer med unit tests for US-1.1 kriterie 1 og US-1.3 kriterie 1. 
- [x] 2.3 Implementer en dansk `IdentityErrorDescriber`, så Identity's fejlbeskeder om eksisterende e-mail og adgangskodekrav vises på dansk; verificer med unit test `US_1_1_Kriterie4_ViserDanskeFejlbeskeder`.
- [x] 2.4 Returner en tydelig fejl uden at oprette konto, når e-mailen allerede findes, og verificer med unit test `US_1_1_Kriterie2_AfviserEksisterendeEmail`.
- [x] 2.5 Returner Identitys konkrete adgangskodefejl ved ugyldig adgangskode, og verificer med unit test `US_1_1_Kriterie4_AfviserUgyldigAdgangskode`.
- [x] 2.6 Afvis uens adgangskoder før konto-oprettelse med den angivne fejlbesked, og verificer med unit test `US_1_1_Kriterie5_AfviserUensAdgangskoder`.
- [x] 2.7 Implementer Radzen-siden til konto-oprettelse med synlige standardkrav til adgangskode og vis/skjul for adgangskodefelter; verificer manuelt mod US-1.1 kriterie 3 og 6.

## 3. Login og beskyttet adgang

- [x] 3.1 Opret Shared DTO'er, Refit-kontrakt og anonymt API-endpoint for login, og verificer med en API-test for US-1.2 kriterie 1.
- [x] 3.2 Implementer login med cookie ved korrekte legitimationsoplysninger og omdirigering til den minimale beskyttede dashboard-rute; verificer med integrationstest for US-1.2 kriterie 1.
- [x] 3.3 Returner samme generiske fejl ved forkert adgangskode og ukendt e-mail, uden at oprette en session; verificer med tests `US_1_2_Kriterie2_AfviserForkertAdgangskode` og `US_1_2_Kriterie3_SkjulerUkendtEmail`.
- [x] 3.4 Implementer Radzen-login med vis/skjul for adgangskoden og visning af fejlbeskeder; verificer manuelt mod US-1.2 kriterie 2 og 4.
- [x] 3.5 Konfigurer klientens same-origin-kald til at medtage autentifikationscookien og omdirigere uautoriserede brugere til login; verificer med integrationstest for US-1.4 kriterie 2.

## 4. Logout og samlet verificering

- [x] 4.1 Implementer autoriseret logout-endpoint og Radzen-handling "Log ud", som fjerner sessionen og forhindrer videre adgang til beskyttet indhold; verificer med integrationstest for US-1.4 kriterie 1.
- [x] 4.2 Tilføj unit tests for den deterministiske konto- og byggeprojektslogik, inklusive rollback ved fejl, og kør `dotnet test tests\Byggevaernet.Tests` for US-1.1 kriterie 1, 2, 4 og 5 samt US-1.3 kriterie 1. Rollback-testen kører mod SQLite i hukommelsen, så transaktionen faktisk afprøves.
- [ ] 4.3 Kør `dotnet test` og `dotnet build Byggevaernet.slnx --configuration Release -warnaserror`, og gennemfør de manuelle UI-flows for konto-oprettelse, login, adgangskodevisning, logout og udløbet session mod alle inkluderede acceptkriterier.
