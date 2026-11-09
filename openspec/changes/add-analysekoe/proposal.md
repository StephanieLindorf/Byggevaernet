# Proposal

## Why

US-2.5 (#40) kræver, at husbyggeren kan starte en analyse uden at holde en HTTP-request åben og kan se, om den venter, kører eller er afsluttet. En vedvarende analysemodel og en kø, der følger ADR-0011, gør desuden status tydelig og håndterer API-genstart uden at miste ventende analyser.

## What Changes

- Tilføj Analyse som en vedvarende ressource med højst én analyse pr. dokument og statusforløbet Afventer, I gang, Færdig eller Fejlet.
- Lad en logget ind bruger starte analyse for egne dokumenter, der er Analyserbare, og afvis opstart, når dokumentet allerede har en Afventer- eller Igang-analyse.
- Opret analyser som Afventer, svar straks med `202 Accepted`, og afvikl dem én ad gangen fra en in-memory `Channel` via en `BackgroundService`, der opretter et separat scope pr. analyse.
- Gendan køen ved API-opstart: markér analyser, der var I gang, som Fejlet med ADR-0011's afbrudsbesked, og genindlæs Afventer-analyser i oprettelsesrækkefølge.
- Vis status på `/dokumenter/{id}` og hent den med få sekunders interval, indtil analysen er Færdig eller Fejlet. Vis en forståelig fejlbesked og gør det muligt at starte analysen igen efter en fejl.
- Kræv bekræftelse før en ny analyse erstatter en eksisterende Færdig analyse; annullering bevarer den eksisterende analyse uændret, og bekræftelse fjerner den gamle Analyse-record.
- Afvis analyse af dokumenter med analysegrundlag `Scannet` eller `ForLang`, og vis årsagen på detaljesiden.
- Afgræns analysen bag en grænseflade. Registrér kun en simuleret implementering i udviklingsmiljøet; den venter et antal sekunder og afslutter uden fund. Brug en fake i automatiske tests, som også kan fejle. Tilføj ingen brugerfunktion til at fremprovokere fejl.

### Uden for scope

- Kald til sprogmodellen, prompt, JSON-skema og validering af modelsvaret.
- `Fund`, `Frist`, `OekonomiskForhold` samt visning af fund (US-2.5 kriterie 2).
- Fejl, der skyldes sprogmodellen, herunder timeout, utilgængelig model og ugyldigt svarformat.
- Sletning af fund og deres hændelsesdatoer eller manuelt angivne datoer, når en eksisterende analyse erstattes (US-2.5 kriterie 9). Dette håndteres i `add-dokumentanalyse`.

## Capabilities

### New Capabilities

Ingen.

### Modified Capabilities

- `dokumenthaandtering`: Tilføj krav til at starte og følge en analyse på dokumentdetaljesiden, kø- og genstartsadfærd, genforsøg, analysegrundlag og bekræftelse ved erstatning af en færdig analyse.

## Impact

- `Byggevaernet.Api`: Analysemodel og status, EF Core-lagring/migration, brugerafgrænset API, kø, baggrundstjeneste, genstartshåndtering og analysegrænseflade.
- `Byggevaernet.Shared` og `Byggevaernet.Client`: API-kontrakter og status/opstart/bekræftelsesdialog på dokumentdetaljesiden.
- `Byggevaernet.Tests`: automatiske unit- og integrationstests af statusforløb, kø, genstart, validering, ejerskab og dialogens handlinger med en fake analysator.
- Ingen nye NuGet-pakker forventes; køen bruger .NETs indbyggede `Channel` og `BackgroundService`.
- Ændringen følger ADR-0006 og ADR-0011 samt Analyse-reglerne i `docs/domaenemodel.md`. Den deler sigte med `add-dokumentanalyse`, som senere leverer AI-analysen og fundene.
