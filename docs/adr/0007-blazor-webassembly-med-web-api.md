# ADR-0007: Blazor WebAssembly med ASP.NET Core Web API på samme domæne

**Status:** Vedtaget. Punkt 4 ændret af ADR-0009.
**Dato:** 2026-09-28
**Relaterede user stories:** US-1.1, US-1.2, US-1.4, US-2.1, US-4.1
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Frontend udvikles i Blazor med Radzen. Blazor kan køre enten på serveren (Blazor Server) eller i brugerens browser (Blazor WebAssembly). Valget afgør projektstruktur, kommunikation mellem frontend og backend, login-håndtering og hvor hemmeligheder som API-nøglen til sprogmodellen kan opbevares.

Projektbeskrivelsen fastlægger en teknologistak med ASP.NET Core Web API, Refit og Swagger/OpenAPI. Projektejer har erfaring med client-server-arkitektur fra et studiejob. Projektet har en kort tidsramme.

## Beslutning
Frontend udvikles som Blazor WebAssembly, der kommunikerer med et ASP.NET Core Web API via Refit. For at holde kompleksiteten nede gælder:

1. **Samme domæne:** Klienten hostes fra API-projektet. Der er ingen CORS-opsætning og kun én udrulning.
2. **Cookie-baseret login:** Autentifikation sker med ASP.NET Core Identity og cookies, ikke JWT-tokens. Automatisk logud ved inaktivitet (US-1.4) håndteres via cookiens udløbstid. Opsætningen følger Microsofts officielle dokumentation for den anvendte .NET-version.
3. **Delte kontrakter:** DTO'er placeres i et delt projekt, som både klient og API refererer til.
4. **AI-kald kun i API'et:** Klienten kalder aldrig sprogmodellen direkte. API-nøglen opbevares på serveren (User Secrets under udvikling) og må aldrig findes i klientprojektet, da al klientkode downloades til brugerens browser.

Projektstruktur:

```
src/
├── Byggevaernet.Api/      Web API, EF Core, AI-integration, hoster klienten
├── Byggevaernet.Client/   Blazor WebAssembly, Radzen, Refit
└── Byggevaernet.Shared/   DTO'er og kontrakter
tests/
└── Byggevaernet.Tests/
```

## Alternativer
- **Blazor Server:** fravalgt. Den kræver mindre kode i starten, men gør Refit og Swagger overflødige, afviger fra projektbeskrivelsens teknologistak og er et setup, projektejer har mindre erfaring med.
- **Blazor WebAssembly på separat domæne med JWT-tokens:** fravalgt, fordi CORS-opsætning, token-håndtering og to udrulninger øger kompleksiteten uden gevinst for et proof of concept.

## Konsekvenser
**Positive**
- Følger projektbeskrivelsens teknologistak og projektejers erfaring.
- API'et kan afprøves og dokumenteres uafhængigt af UI via Swagger.
- Klar adskillelse mellem præsentation og forretningslogik, herunder AI-integration.

**Negative / accepterede risici**
- Mere kode end Blazor Server: API-endpoints, Refit-interfaces og DTO'er.
- AI-analyse kan tage fra sekunder til et minut. Et synkront HTTP-kald risikerer timeout og en frossen brugerflade. Analysen skal derfor have en status (Afventer, I gang, Færdig, Fejlet), som klienten viser. Dette skal specificeres som acceptkriterie, før AI-analysen implementeres.
- Første indlæsning af klienten er langsommere end ved Blazor Server, fordi .NET-runtime downloades til browseren. Accepteres i et proof of concept.

## Tillæg 2026-12-03: mappestruktur inden for projekterne
Projektstrukturen ovenfor er uændret. Inden for projekterne er koden flyttet fra lagdelte mapper (`Controllers`, `Services`, `Models`) til mapper pr. område, så Api, Client, Shared og Tests følger samme opdeling:

- **Api:** `Brugerkonto`, `Dokumenter` (med `Pdf`), `Analyser` (med `Koe`, `Sprogmodel`, `Efterbehandling`) og `Overblik`. Entiteterne ligger i det område, der ejer dem, fx `Dokument` i `Dokumenter` og `Fund` i `Analyser`. Interface og implementering ligger samlet, fx `IDokumentAnalysator` og `OllamaDokumentAnalysator` i `Analyser/Sprogmodel`. `Data`, `Identity` og `Migrations` er fælles for alle områder og ligger fortsat for sig.
- **Client:** Ikke-visuel logik ligger i `Dokumenter` og `Overblik`. `Pages`, `Layout` og `Components` følger Blazors konventioner.
- **Shared:** `Brugerkonto`, `Dokumenter`, `Analyser` og `Overblik`.
- **Navngivning:** Interne resultattyper i API'et hedder `…Resultat` (`OpretBrugerkontoResult` er omdøbt til `OpretBrugerkontoResultat`). DTO'er i Shared beholder `Request`/`Response`/`Dto`.

Flytningen er en ren refaktorering: kun filplacering, namespaces og usings er ændret. Adfærd, tests, prompt og JSON-skema er uændrede. Typenavnene i modelsnapshottet er opdateret til de nye namespaces, så det svarer til modellen; tabeller og kolonner er uændrede, og der er ikke lavet en ny migrering. `HentOverblikAsync` ligger fortsat i `DokumentService`; en udskillelse til `Overblik` vil være en kodeændring og er ikke foretaget.
