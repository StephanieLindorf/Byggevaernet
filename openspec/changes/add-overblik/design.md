# Design

## Context

Se `proposal.md` for motivation. API'et har i dag dokument- og analysefund
pr. dokument via `DokumenterController` og `DokumentService`, mens
`Dashboard.razor` kun kontrollerer sessionen. Fund-DTO'erne indeholder ikke
dokumentnavn eller en beregnet dato, og den eksisterende Refit-kontrakt
indeholder kun dokumentvise opslag.

Designet skal følge ADR-0003 og ADR-0004: analyseoutput og fundlagring
forbliver uændret, datoer beregnes deterministisk i C#, og ikke-verificerede
fund forbliver synlige med en advarsel. Der tilføjes ingen databasefelter,
migrationer, NuGet-pakker eller bUnit.

## Goals / Non-Goals

**Goals:**

- Levere ét brugerafgrænset endpoint til et samlet overblik over færdige
  analyser med dokumentnavn og antal færdige analysedokumenter.
- Vise eksisterende frister og økonomiske forhold på Dashboard med klientfilter,
  korrekte tomme tilstande og samme kildeoplysninger som på dokumentdetaljen.
- Aflæse absolutte datoer fra citater uden lagring og beregne status med en
  injiceret `TimeProvider` og dags dato i Europe/Copenhagen.
- Holde de fire implementeringssektioner uafhængigt byggbare, så overblikket
  kan merges efter sektion 2 før dato- og tidslinjearbejdet.
- Gøre disclaimerens visningstilstand unit-testbar uden at teste Razor-visning
  med bUnit.

**Non-Goals:**

- Ingen ændringer af prompt, JSON-skema, modelkald, analyseflow eller
  eksisterende analysefund.
- Ingen manuelle datoer, hændelsesdatoer, beregning af relative frister eller
  ændring af `US-4.2` kriterie 5 og `US-4.3`.
- Ingen ændring af eksisterende endpoints eller eksisterende DTO'er; nye
  overbliks-DTO'er får deres egne typer.
- Ingen dashboard-disclaimer, spørgsmål, manglende information, risici eller
  forklaringer som nye fundtyper.

## Decisions

### Nyt samlet endpoint og nye DTO'er

Tilføj et særskilt beskyttet overbliks-endpoint i API'et og en særskilt Refit-
metode. Et nyt response-objekt indeholder antal dokumenter med status
`Faerdig`, en liste med overbliksfrister og en liste med overbliksøkonomiske
forhold. De nye fund-DTO'er kopierer kun de nødvendige funddata og tilføjer
`Dokumentnavn`; de ændrer ikke `FristDto`, `OekonomiskForholdDto` eller de
eksisterende dokumentendpoints.

Serviceforespørgslen starter ved den indloggede brugers byggeprojekt, filtrerer
på analyse-status `Faerdig` før fundene hentes og projicerer direkte fra EF
Core. Den bruger ingen id'er fra klienten og kan derfor ikke lække andre
brugeres data. Al sortering sker i API'et. I sektion 2 sorteres frister og
økonomiske forhold efter dokumentnavn og side. Fra sektion 3 sorteres
fristlisten, så frister med dato kommer først efter dato, dokumentnavn og
side, efterfulgt af frister uden dato efter dokumentnavn og side. Svaret
beholder én fristliste, så ændringen er additiv.

Et særskilt endpoint vælges frem for at ændre `HentAnalyseFundAsync`, fordi
det eksisterende endpoint har dokument-id som kontrakt og bevidst returnerer
fund for ét dokument. Et dashboardfilter som queryparameter fravælges, fordi
filteret er en ren klientvisning og skal kunne skifte uden nyt netværkskald.

### Ren datoaflæsning og statusberegning

Placér en ren datoaflæser i API'ets domæne-/serviceområde. Den tager citat,
fristtype og eventuel enhed og returnerer enten en `DateOnly` eller en fast
årsagstekst. Den bruger en eksplicit liste over fuldt udskrevne danske
månedsnavne og separate mønstre for præcis de fire godkendte formater
"d. måned åååå", "d/m-åååå", "dd-mm-åååå" og "dd.mm.åååå". Parseren
validerer hver kandidat med `DateOnly`, tæller genkendte datoer og accepterer
kun præcis én kandidat for absolutte frister. Tekst omkring datoen, herunder
"den" og en ugedag, ignoreres uden at udvide de tilladte formater.

For relative frister returnerer parseren aldrig en dato. Årsagen vælges ud fra
enheden (`Arbejdsdage`, `Hverdage` eller øvrige enheder), så parseren ikke
forsøger at beregne arbejdsdage, hverdage eller hændelsesdatoer.

En separat statusberegner modtager datoen og en `DateOnly` for i dag. API'et
registrerer den indbyggede `TimeProvider` som singleton og beregner dags dato
ved hvert overbliksopslag efter konvertering til `Europe/Copenhagen`. Den
offentlige service afhænger af `TimeProvider`, så tests kan erstatte den med
en egen testklasse, der arver fra `TimeProvider`. Statusgrænserne er
inklusiv i fremhævelsesintervallet: før i dag er overskredet, i dag til og
med i dag plus 14 dage er fremhævet, og resten er kommende.

Dato og status beregnes efter API'et har læst fundene og før response-DTO'erne
serialiseres. Resultatet gemmes ikke og ændrer ikke EF-modellen. Overblikkets
frister får derfor en afledt dato/status eller en årsag, mens citat,
side- og verifikationsdata bevares uændret.

### Dashboardvisning og tidslinje

Udvid den eksisterende `Dashboard.razor` og brug Radzen-komponenter. Siden
henter overblikket én gang, viser indlæsnings- og faste danske fejlbeskeder og
holder filteret lokalt med "Alle" som startværdi. I sektion 2 vises frister
som almindelig liste i API'ets rækkefølge. I sektion 4 deler Dashboardet
fristlisten uden egen sortering: frister med dato vises i tidslinjen
grupperet efter den status, API'et har beregnet, med overskredne adskilt fra
fremhævede og kommende, og frister uden dato vises i "Uden dato" med årsag.
"Frister" filtrerer både dato- og uden-dato-sektioner.

Dashboardet viser tom-tilstanden ud fra response-objektets antal færdige
analysedokumenter, ikke ud fra antallet af fund. Når antallet er større end
nul, vises hver manglende fundtype med sin egen faste besked. Fundets
dokumentnavn, side og citat vises altid, og `Verificeret == false` giver samme
advarselsalert som på dokumentdetaljesiden. Klienten sorterer ikke; den viser
fund i den rækkefølge, API'et returnerer.

### Disclaimer-tilstand

Tilføj en lille klienttype med en session-lokal dismissed-tilstand og
registrér den som singleton i `Byggevaernet.Client`'s DI-container. Singleton
levetiden gør, at lukning kan respekteres under navigation i samme
WASM-session, mens genindlæsning eller en ny fane opretter en ny tilstand og
viser disclaimeren igen. `DokumentDetaljer.razor` viser en lukkbar
`RadzenAlert`, når status er `Faerdig`, og nulstiller ikke tilstanden ved
almindelig statuspolling. Tilstanden testes isoleret; Razor-komponenten
verificeres ved manuel test.

### Bekræftelsestekst og domænemodelnote

Opdatér den eksisterende konstant og den ene forventede tekst i
`DokumentFormatering_BekraeftelsestekstErDenFastsatteTekst`; testnavn og
kontrol bevares som den godkendte, afgrænsede undtagelse. Den fulde ændring af
kravet ligger i delta-specifikationen for `dokumenthaandtering`.

Tilføj en note i `docs/domaenemodel.md` under `Datokilde` om, at en dato med
`Aflaest` er afledt fra citatet ved visning og ikke gemmes. Det afspejler den
nye beregningsregel uden at ændre domæneentiteten.

### Sektionernes mergegrænse

Sektion 1 ændrer kun disclaimer, bekræftelsestekst og tilhørende tests og
spec. Sektion 2 leverer nye overbliks-DTO'er uden afledte datofelter,
endpointet, integrationstests og Dashboardets liste/filter/tom-tilstand uden
datoaflæsning. Efter sektion 2 skal solution build og alle relevante tests
bestå.

Sektion 3 tilføjer datoaflæser, statusberegner, `TimeProvider`-registrering,
afledte felter i de nye overbliks-DTO'er, noten i `docs/domaenemodel.md` og
unit tests for alle formater og grænser.
Sektion 4 ændrer kun Dashboardets fristvisning til tidslinje,
fremhævning, overskredne frister og "Uden dato" samt den manuelle
verifikation. Hver sektion bygger oven på den foregående, men har sin egen
komplette testkørsel og efterlader ingen midlertidig API-kontrakt.

## Risks / Trade-offs

- **[Citatet indeholder ingen eller flere genkendte datoer]** → Returnér den
  faste årsag "Datoen kunne ikke aflæses" i stedet for at gætte eller vælge
  første kandidat; test også ugyldige og forkortede formater.
- **[Tidszonen har forskellig systemrepræsentation]** → Slå
  Europe/Copenhagen op gennem .NETs tidszone-API og test overgangen ved
  dagsdato-grænser med den injicerede `TimeProvider`.
- **[Et færdigt dokument har nul fund]** → Brug dokumentantallet fra endpointet
  til tom-tilstanden og separate sektionstekster, ikke en kontrol af
  fundlisterne.
- **[Et ikke-verificeret fund mister synlighed i den nye visning]** → Genbrug
  samme advarselsregel for begge fundtyper og alle tidslinjegrupper.
- **[Sektion 2 og 3 kræver kompatible DTO'er]** → Sektion 2 definerer de nye
  overbliks-DTO'er uden afledte felter, så `master` ikke får tomme felter
  efter mergen. Sektion 3 tilføjer dato, status og årsag til de samme nye
  DTO'er; ændringen er additiv og bruges kun af Dashboard. Eksisterende DTO'er
  forbliver uændrede, og build og tests køres ved mergegrænsen efter sektion 2.

## Migration Plan

Der er ingen database- eller data-migration. Deploy ændringerne som almindelig
API- og klientkode; eksisterende analyser og fund kan læses direkte. Rollback
består i at rulle applikationsversionen tilbage, fordi aflæste datoer og
statusser ikke gemmes.

## Open Questions

Ingen.
