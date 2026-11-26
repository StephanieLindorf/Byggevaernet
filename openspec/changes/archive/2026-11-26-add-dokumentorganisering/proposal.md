# Proposal

## Why

Dokumenter kan allerede få en fast kategori ved upload, men brugeren kan ikke
senere organisere dokumentlisten efter kategori eller rette en forkert kategori
og et generisk dokumentnavn. Changen samler filtrering og redigering af
dokumentmetadata, så brugeren kan finde og identificere dokumenter uden at
ændre dokumenternes filer eller analysegrundlag.

## What Changes

- Tilføj et klientfilter på `Dokumenter.razor` med alle syv
  `DokumentKategori`-værdier og en standardvisning for alle dokumenter.
- Tilføj en ren, statisk klientklasse til filtreringen med unit tests.
- Tilføj `PUT /api/dokumenter/{id}`, der opdaterer navn og kategori samlet og
  returnerer den opdaterede `DokumentDto`.
- Tilføj validering af trimmet visningsnavn med faste danske fejlbeskeder og
  grænsen på 255 tegn uden databaseændring.
- Tilføj en redigeringsdialog på dokumentlisten, som opdaterer rækken med
  endpointets svar uden at hente dokumentlisten igen.
- Tilføj integrationstests for endpointet, navnevalideringen, brugerafgrænsning
  og visning af det nye navn i dokumentdetaljer og overblik.
- Tilføj krav for filtrering og redigering som `ADDED` i
  `struktur-organisering`-specifikationen.

### Uden for scope

- Redigering på dokumentdetaljesiden.
- Ændringer af EF-modeller, migrationer, analyseflowet, prompten eller
  `Dashboard.razor`.
- Download af PDF-filer.
- Ændringer af det eksisterende upload-endpoint, dokumentliste-endpoint eller
  eksisterende DTO'er.
- AI-funktionalitet; changen er deterministisk i henhold til ADR-0006.

## Capabilities

### New Capabilities

Ingen.

### Modified Capabilities

- `struktur-organisering`: Tilføj filtrering af dokumentlisten samt opdatering
  af dokumentnavn og kategori med de angivne validerings- og visningsregler.

## Impact

- `Byggevaernet.Shared`: Ny request-type til opdatering af dokumentmetadata.
- `Byggevaernet.Api`: Nyt PUT-endpoint og servicevalidering uden ændring af
  EF-modellen eller databaseopbygningen.
- `Byggevaernet.Client`: Refit-metode, statisk filterlogik og
  redigeringsdialog på dokumentlisten.
- `Byggevaernet.Tests`: Unit tests for filterlogikken og integrationstests i
  den eksisterende `DokumentApiTests`.
- `openspec/specs/struktur-organisering/spec.md`: Delta-krav for US-3.1
  kriterie 2, US-3.2 kriterie 1-3 og US-3.3 kriterie 1-2.
- ADR-0006 følges ved at holde al ændring deterministisk og uden AI-flow.
