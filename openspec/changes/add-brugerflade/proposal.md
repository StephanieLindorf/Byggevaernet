# Proposal

## Why

Brugerfladen viser i dag fund og dokumenter som lange tekstblokke, og enkelte
kendte rettelser mangler: dokumentfilteret nulstilles ikke, når listen bliver
tom, og en sletning kan efterlade en gammel upload-besked. Desuden vises AI-
forklaringer altid, og frister uden dato kan vise den samme hændelsesoplysning
to gange. Changen samler de deterministiske klientrettelser med et visuelt løft,
så husbyggeren får en mere overskuelig dokument- og fundvisning uden at ændre
analyseflowet.

## What Changes

- Retter B2 (opfølgning i #11): tydeliggør dokumentfilterets label, tilføjer overskriften
  "Dine dokumenter", sikrer at alle filtervalg kan ses, nulstiller filteret
  ved tom dokumentliste og viser den fastsatte succesbesked efter sletning.
- Retter B1 (opfølgning i #29) ved at gøre `OverblikFilterVisning` statisk; de eksisterende tests
  ændres kun i kaldet som den godkendte A5-undtagelse.
- Introducerer `FristKort` og `OekonomiKort` i klientens `Components`-mappe og
  bruger dem på Dashboard og dokumentdetaljesiden.
- Retter C6 (opfølgning i #29) med den fastsatte årsags- og hændelsesvisning
  for frister uden dato og folder AI-forklaringen for økonomiske forhold
  sammen, indtil brugeren vælger at vise den (US-5.2 kriterie 1, #17).
- Viser kommende og fremhævede frister i en Radzen-tidslinje, mens overskredne
  og frister uden dato fortsat behandles separat.
- Giver Dashboard, Dokumenter og Dokumentdetaljer en fælles sideopbygning og
  et fælles tema; den konkrete udformning afklares af projektejeren før sektion 4 (Open Questions i `design.md`).
- Tilføjer fokuserede unit tests for filter-nulstillingen og
  `FormaterHaendelse`. Komponenter og sider verificeres ved manuel test, ikke
  med bUnit.

## Capabilities

### New Capabilities

Ingen.

### Modified Capabilities

- `oekonomiske-forhold`: Tilføjer (ADDED) kravet "Folde AI-forklaringen ud"
  (US-5.2 kriterie 1). Det eksisterende krav ændres ikke.
- `struktur-organisering`: Ændrer kravet "Filtrere dokumentliste efter
  dokumenttype", så filteret nulstilles, når dokumentlisten bliver tom.
- `dokumenthaandtering`: Ændrer kravet "Slette dokument", så en gennemført
  sletning giver den fastsatte besked og fjerner en tidligere upload-besked.

## Impact

Changen ændrer kun Blazor WebAssembly-klienten og dens eksisterende unit tests.
Den berører Dashboard, dokumentlisten, dokumentdetaljesiden, klientens
formaterings- og filterhjælpere, layout/imports og Radzen-komponenternes
klientbrug. Der ændres ikke i API, EF-modeller, migrationer, analyseflow,
prompt eller shared DTO'er, og der tilføjes ingen afhængigheder. Arbejdet er
deterministisk og følger ADR-0005, ADR-0006 og den eksisterende
klientarkitektur.

### Uden for scope

- API, EF-modeller, migrationer, analyseflowet og prompten.
- US-1.3 kriterie 2 og punkterne i #70 om alerts, `NavLink` og fælles
  login-tjek.
- Login- og Opret konto-siderne samt `BrugerkontoLayout`, bortset fra at det
  nye tema gælder hele appen.
- En fælles komponent til kildehenvisningen og flytning af
  `RedigerDokumentDialog`.
- bUnit; komponenter og sider verificeres ved manuel test.
