# Tasks

## 1. Disclaimer (US-11.1) og bekræftelsestekst

- [x] 1.1 Tilføj en klienttilstandsklasse for disclaimerens sessions-lokale
  lukkestatus, registrér den som singleton, og vis en lukkbar `RadzenAlert` på
  `src\Byggevaernet.Client\Pages\DokumentDetaljer.razor`, når analysen er
  `Faerdig`. Unit-test tilstanden isoleret, så lukning respekteres under
  navigation, men ny instans efter genindlæsning eller ny fane viser
  disclaimeren igen (US-11.1 kriterie 1–2).
- [x] 1.2 Ændr genanalysens faste tekst til "De eksisterende fund slettes.",
  opdatér kun den forventede tekst i
  `DokumentFormatering_BekraeftelsestekstErDenFastsatteTekst`, og behold
  testens navn og kontrol uændret. Kør de berørte
  `DokumentFormateringTests` og analyse-API-tests for at verificere den
  godkendte undtagelse (US-2.5 kriterie 9).
- [x] 1.3 Kør solution-build og de fokuserede klient-/dokumenttests efter
  sektion 1; alle skal bestå, så sektionen kan merges uafhængigt (US-11.1,
  US-2.5 kriterie 9).

## 2. Overblik (US-11.2): endpoint, DTO'er, Dashboard-lister, filter og tom-tilstand

- [ ] 2.1 Tilføj nye Shared overbliks-response- og fund-DTO'er uden at ændre
  eksisterende DTO'er, og implementér et beskyttet endpoint med Refit-kontrakt,
  der returnerer antal dokumenter med færdig analyse samt frister og
  økonomiske forhold med dokumentnavn, side, citat og verificeringsstatus.
  Filtrér altid på den indloggede brugers byggeprojekt og analyse-status
  `Faerdig`, og sortér fund efter dokumentnavn og side. Verificér med
  integrationstests, at andre brugeres dokumenter og ikke-færdige analyser
  udelukkes, at hvert fund har dokumentnavn, og at ingen færdige analyser
  giver antal `0` og tomme lister (US-11.2 kriterie 1–2 og
  integrationstestkravene).
- [ ] 2.2 Udvid den eksisterende
  `src\Byggevaernet.Client\Pages\Dashboard.razor` til at hente overblikket og
  vise frister og økonomiske forhold som separate lister med dokumentnavn,
  side, citat og verificeringsadvarsel. Tilføj klientfilteret "Alle",
  "Frister" og "Økonomi" med "Alle" som standard; vis den samlede
  upload-/analyse-tom-tilstand kun ved nul færdige analyser og ellers de
  separate faste sektionsbeskeder. Verificér filter- og tom-tilstandsdata via
  endpointets kontrakt og manuel visning i sektion 5, da klienten ikke bruger
  bUnit (US-11.2 kriterie 1–4, ADR-0004).
- [ ] 2.3 Kør solution-build og alle relevante API-integrationstests efter
  sektion 2, inklusive brugerisolering, færdig-status, dokumentnavn,
  nul/tomme lister og de eksisterende analysefundtests; alle skal bestå, så
  overblikket kan merges til `master` før dato- og tidslinjearbejdet
  (US-11.2 kriterie 1–4).

## 3. Aflæsning af datoer og beregning af status (ADR-0003)

- [ ] 3.1 Implementér en ren datoaflæser, der returnerer enten én `DateOnly`
  eller en fast årsag fra citat, fristtype og enhed. Dæk unit tests for
  `d. måned åååå` med valgfri "den"/ugedag og begge store/lille
  månedsbogstaver, `d/m-åååå`, `dd-mm-åååå` og `dd.mm.åååå`
  efter den vedtagne formatdefinition. Test også ugenumre, dato uden år,
  forkortede månedsnavne, ugyldige datoer, ingen dato og flere datoer
  (US-4.2 kriterie 4, ADR-0003).
- [ ] 3.2 Implementér årsager for relative frister uden datoberegning:
  "Regnes i arbejdsdage", "Regnes i hverdage" og "Afhænger af en hændelse".
  Implementér statusberegning med `TimeProvider` og dags dato i
  `Europe/Copenhagen`; brug en egen testklasse, der arver fra `TimeProvider`,
  og unit-test datoen før i dag, i dag, i dag plus 14 dage og i dag plus 15
  dage samt grænser omkring lokal midnat (ADR-0003, US-4.2 kriterie 2–3).
  - [ ] 3.3 Registrér den indbyggede `TimeProvider`, udvid kun de nye
  overbliksdata med afledt dato/status eller årsag, og beregn dem ved
  overbliksopslaget uden at ændre EF-entiteter eller gemme datoer. Sortér
  fristlisten i API'et: frister med dato efter dato, dokumentnavn og side,
  derefter frister uden dato efter dokumentnavn og side. Tilføj noten i
  `docs\domaenemodel.md` om, at `Datokilde Aflaest` er afledt og ikke gemmes.
  Verificér med integrationstests med en egen `TimeProvider`-testklasse, at
  svaret indeholder aflæst dato, status og årsag, og at fristlisten har den
  fastsatte rækkefølge. Projektejeren kontrollerer med
  `dotnet ef migrations has-pending-model-changes`, at modellen er uændret
  (ADR-0003, US-4.2 kriterie 1–4).
- [ ] 3.4 Kør solution-build, dato-/status-unit-tests og API-tests efter
  sektion 3; alle skal bestå uden ændringer af prompt, sprogmodel,
  analyseflow eller database (ADR-0003, ADR-0006).

## 4. Tidslinje (US-4.2 kriterie 1–4) på Dashboard

- [ ] 4.1 Omdan Dashboardets fristliste til en tidslinje uden egen sortering,
  der viser frister med dato i API'ets rækkefølge, grupperer overskredne
  frister adskilt fra kommende, og fremhæver frister fra i dag til og med
  14 dage frem. Vis frister uden dato i sektionen "Uden dato" med citat og
  årsag, aldrig i tidslinjen (US-4.2 kriterie 1–4).
- [ ] 4.2 Sørg for at filtervalget "Frister" omfatter både tidslinjen og
  "Uden dato", at "Økonomi" fortsat viser økonomisektionen alene, og at
  ikke-verificerede frister viser advarslen både i tidslinjen og under "Uden
  dato". Visningsgrupperne verificeres ved den manuelle test; sorteringen er
  dækket af integrationstesten i 3.3 (US-11.2 kriterie 3, ADR-0004).
- [ ] 4.3 Kør solution-build, alle dato-/status-unit-tests og relevante API-
  integrationstests samt kontroller at dashboardets nye tidslinjekode ikke
  kræver bUnit; alle automatiske checks skal bestå (US-4.2 kriterie 1–4).

## 5. Manuel test

- [ ] 5.1 Projektejer gennemfører og afkrydser manuel test af Dashboard og
  dokumentdetaljeside: disclaimer ved færdig analyse og gentagelse efter
  genindlæsning/ny fane, bekræftelsesteksten ved genanalyse, lister og filter,
  tom-tilstand versus tomme sektioner, dokumentnavn/side/citat,
  verificeringsadvarsler, tidslinjesortering, fremhævede og overskredne
  frister samt "Uden dato" med alle årsager. Kontroller også at dashboardet
  kun viser egne færdige analyser, og at disclaimeren ikke vises på
  dashboardet (US-11.1 kriterie 1–2, US-11.2 kriterie 1–4, US-4.2 kriterie
  1–4, US-2.5 kriterie 9).
