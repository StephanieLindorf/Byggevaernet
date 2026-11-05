# Proposal

## Why

Husbyggere skal kunne have private data og adgang til deres eget byggeprojekt. Løsningen mangler i dag konto, login, logout og den første vedvarende datalagring, som er forudsætninger for dette.

## What Changes

- Indfør oprettelse af konto med ASP.NET Core Identity, automatisk login og tydelige fejl for eksisterende e-mail, ugyldig adgangskode og uens adgangskoder. (US-1.1)
- Vis Identitys adgangskodekrav ved oprettelse, og lad brugeren vise eller skjule indtastede adgangskoder ved både oprettelse og login. (US-1.1, US-1.2)
- Indfør login med generisk fejlbesked ved ukendt e-mail eller forkert adgangskode, og send en godkendt bruger til dashboardet. (US-1.2)
- Indfør logout og udløb af inaktive sessioner efter 14 dage. (US-1.4)
- Opret ét byggeprojekt til den nye bruger som en del af en vellykket konto-oprettelse. (US-1.3 kriterie 1)
- Indfør EF Core med SQL Server og ASP.NET Core Identity som den første vedvarende datalagring, herunder den første code-first-migration og LocalDB-konfiguration til udvikling. (ADR-0008)

## Capabilities

### New Capabilities

- `brugerstyring-adgang`: Kontooprettelse, autentifikation, sessioner, logout og automatisk oprettelse af brugerens ene byggeprojekt.

### Modified Capabilities

- Ingen.

## Uden for scope

- Visning af byggeprojektet i dashboardets sidemenu ved login (US-1.3, kriterie 2).
- Sletning af konto og tilknyttede data (US-1.6).
- Dokumenthåndtering, AI-funktionalitet og øvrige byggeprojektsfunktioner.

## Impact

- Berører API-projektets opstart, datamodel, migrations og konfiguration samt klientens konto-, login- og dashboardnavigation.
- Tilføjer EF Core SQL Server-, EF Core design-time- og ASP.NET Core Identity-afhængigheder i API-projektet samt Refit-kontrakter og DTO'er i Shared/Client efter projektets lagdeling.  Testprojektet får `Microsoft.AspNetCore.Mvc.Testing` og `Microsoft.EntityFrameworkCore.Sqlite`.
- Følger ADR-0005 for Radzen UI, ADR-0006 for afgrænsning til deterministisk funktionalitet, ADR-0007 for cookie-baseret login på samme domæne og ADR-0008 for SQL Server/EF Core.
