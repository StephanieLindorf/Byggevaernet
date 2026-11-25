# Proposal

## Why

Brugeren kan i dag kun se AI-fund på den enkelte dokumentdetaljeside. Det gør
det svært at sammenholde frister og økonomiske forhold på tværs af projektets
dokumenter og giver ikke en samlet, tillidsvækkende indgang til resultaterne.
Denne deterministiske change samler de eksisterende analyseresultater på
Dashboard-siden og gør fristernes datoer og status beregnelige og testbare uden
at ændre analyseflowet.

## What Changes

- Tilføj et samlet dashboard-overblik over frister og økonomiske forhold fra
  alle brugerens dokumenter med en færdig analyse via et nyt endpoint.
- Vis dokumentnavn, side, citat og verificeringsstatus for hvert fund, og vis
  ikke-verificerede fund med advarsel overalt.
- Tilføj klientfiltrering med valgene "Alle", "Frister" og "Økonomi", hvor
  "Alle" er standard, samt korrekte tomme sektioner og tom-tilstand.
- Tilføj en tidslinje for frister med aflæsning af absolutte datoer fra citater,
  årsager for frister uden dato, sortering, fremhævning og status beregnet med
  `TimeProvider` i tidszonen Europe/Copenhagen.
- Tilføj en genanvendelig disclaimer-tilstand i klienten som singleton og vis
  disclaimeren som en lukkbar `RadzenAlert` på dokumentdetaljesiden, når
  analysen er færdig. Disclaimeren vises ikke på dashboardet.
- Ændr genanalysens bekræftelsestekst til "De eksisterende fund slettes." og
  opdater det tilsvarende krav og den ene fastlagte forventning i den
  eksisterende test.
- Tilføj en note i `docs/domaenemodel.md` om, at datoer med `Datokilde
  Aflaest` er afledte og ikke gemmes.
- Gem ikke aflæste datoer, tilføj ingen migration, og ændr ikke prompten,
  sprogmodellen eller analyseflowet.

## Capabilities

### New Capabilities

- `ai-tillid-overblik`: Samlet dashboard-overblik, fundtypefilter og
  gentagelig disclaimer om AI som supplement til professionel rådgivning.

### Modified Capabilities

- `deadlines-tidsfrister`: Dashboardet viser frister fra alle færdige analyser,
  og deterministisk kode aflæser absolutte datoer, angiver årsager for
  manglende dato og beregner status uden at gemme datoen.
- `dokumenthaandtering`: Bekræftelsen ved genanalyse siger kun, at de
  eksisterende fund slettes.

## Impact

- API: nyt beskyttet dashboard-endpoint, nye Shared response- og fund-DTO'er
  samt service- og mappinglogik filtreret på den indloggede bruger og færdige
  analyser.
- Klient: eksisterende `Dashboard.razor` udvides, Refit-kontrakt og
  singleton-tilstand til disclaimer tilføjes, og dokumentdetaljesiden viser
  disclaimeren.
- Deterministiske API- og klienttests udvides med endpoint-integrationstests,
  dato- og status-unit-tests samt test af disclaimer-tilstanden. Klienten
  dækkes ikke med bUnit; visningen verificeres manuelt.
- Ingen nye NuGet-pakker, databaseændringer eller ændringer i AI-output.
