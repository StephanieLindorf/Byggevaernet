# Tasks

Manuel verifikation nævnt i sektion 1–4 udføres af projektejeren og krydses af i sektion 5. En implementeringstask krydses af, når koden er skrevet, og build og den fulde testkørsel består.

## 1. Rettelser: B2 og B1

- [x] 1.1 Implementér B2 i `Dokumenter.razor`: bevar upload-labelen
  "Dokumenttype (valgfri)", ændr filter-labelen til "Vis dokumenttype", tilføj
  H4-overskriften "Dine dokumenter", og konfigurer dropdownens `PopupStyle`
  efter verifikation mod Radzen.Blazor 12.0.1; verificér de synlige labels og
  alle otte valgmuligheder ved manuel test.
- [x] 1.2 Tilføj en ren statisk nulstillingsmetode i `DokumentlisteFilter`,
  kald den når dokumentlisten bliver tom efter sletning, og skriv unit tests
  for scenariet "Filteret nulstilles, når dokumentlisten bliver tom"
  (MODIFIED `struktur-organisering`, US-3.2 kriterie 1-3 bevares);
  verificér med `dotnet test Byggevaernet.slnx`.
- [x] 1.3 Opdatér sletteforløbet, så en gennemført sletning viser
  "Dokumentet "{navn}" er slettet." ved dokumentlisten og fjerner en tidligere
  upload-besked, mens redigering fortsat ikke viser en succesbesked
  (MODIFIED `dokumenthaandtering`, US-2.3 kriterie 1-2); verificér adfærden ved
  manuel test.
- [x] 1.4 Gør `OverblikFilterVisning` statisk og ændr kun kaldet i
  `OverblikFilterVisningTests`, ikke forventningerne (B1; godkendt
  undtagelse fra reglen om, at eksisterende tests ikke ændres); verificér de eksisterende tests med
  `dotnet test Byggevaernet.slnx`.
- [x] 1.5 Byg og kør hele testpakken efter sektion 1 med
  `dotnet build Byggevaernet.slnx --configuration Release -warnaserror` og
  `dotnet test Byggevaernet.slnx`; sektionen er først færdig, når begge
  kommandoer består.

## 2. Kort: Components, C6 og fold-ud

- [ ] 2.1 Opret `src/Byggevaernet.Client/Components` med namespace
  `Byggevaernet.Client.Components`, importer namespace i `_Imports.razor`, og
  implementér `FristKort` med de fastsatte parametre og RadzenCard-baseret
  markup; verificér at dokumentlinket kun vises, når både id og navn er sat,
  ved manuel test.
- [ ] 2.2 Implementér `OekonomiKort` med den fastsatte
  `OekonomiskForholdDto`-parameter, RadzenCard og egen midlertidig fold-ud-
  tilstand; opdatér Dashboard og DokumentDetaljer til at bruge kortet med
  knapperne "Vis AI-forklaring" og "Skjul AI-forklaring" (ADDED
  `oekonomiske-forhold`, US-5.2 kriterie 1); verificér uafhængig fold-ud og
  fold-sammen for flere fund ved manuel test.
- [ ] 2.3 Fjern `FristVisning`, brug `FristKort` på Dashboard og
  DokumentDetaljer, og bevar indhold, tekster og rækkefølge samt
  `FormaterFrist` på detaljesiden; verificér at eksisterende fund fortsat viser
  citat, side, dokumentlink og kildehenvisning ved manuel test.
- [ ] 2.4 Tilføj den statiske `FormaterHaendelse` i `DokumentFormatering` og
  brug den i `FristKort`: vis "Årsag: {årsag}" uden dato, derefter
  "Hændelse: {hændelse}" og kun ved komplet antal/enhed `({antal} {enhed})`;
  vis ingen fristtype for absolutte frister uden dato, og ændr ikke
  årsagsteksterne eller `FormaterFrist` (C6).
- [ ] 2.5 Tilføj unit tests for `FormaterHaendelse` med antal i ental, antal i
  flertal og uden antal (C6). Metoden bruges kun til relative frister
  ; verificér med `dotnet test Byggevaernet.slnx`.
- [ ] 2.6 Byg og kør hele testpakken efter sektion 2 med
  `dotnet build Byggevaernet.slnx --configuration Release -warnaserror` og
  `dotnet test Byggevaernet.slnx`; sektionen er først færdig, når begge
  kommandoer består.

## 3. Tidslinje på Dashboard

- [ ] 3.1 Projektejeren afklarer tidslinjens punkter, labels og om overskredne frister skal have
  egen tidslinje, som angivet i design.md's Open Question, før implementering;
  skriv beslutningen ind i design.md og verificér RadzenTimeline-parametrene
  mod Radzen.Blazor 12.0.1.
- [ ] 3.2 Erstat visningen af kommende og fremhævede frister på Dashboard med
  `RadzenTimeline` og `FristKort`, genbrug `FristTidslinjeGruppering` uændret,
  og bevar overskredne frister separat samt frister uden dato under
  "Uden dato" uden for tidslinjen (US-4.2 kriterie 3-4); verificér alle tre
  grupper og deres rækkefølge ved manuel test.
- [ ] 3.3 Byg og kør hele testpakken efter sektion 3 med
  `dotnet build Byggevaernet.slnx --configuration Release -warnaserror` og
  `dotnet test Byggevaernet.slnx`; sektionen er først færdig, når begge
  kommandoer består.

## 4. Fælles layout og tema

- [ ] 4.1 Projektejeren afklarer tema, farver og fælles maksimal bredde, som angivet i
  design.md's Open Question, før implementering; skriv beslutningen ind i
  design.md og verificér at den ikke ændrer login- eller
  BrugerkontoLayout-indholdet.
- [ ] 4.2 Giv Dashboard, Dokumenter og DokumentDetaljer en fælles
  sideopbygning med samme overskriftsniveau og maksimale bredde under
  MainLayout, og placer upload og dokumentliste i hver sin RadzenCard på
  Dokumenter; verificér den fælles opbygning og temaet ved manuel test.
- [ ] 4.3 Anvend det valgte tema globalt uden at indføre egne komponenter, hvor
  Radzen-komponenter dækker behovet (ADR-0005); verificér at appens øvrige
  sider får temaet, mens de uden for scope ikke får ændret funktionalitet.
- [ ] 4.4 Byg og kør hele testpakken efter sektion 4 med
  `dotnet build Byggevaernet.slnx --configuration Release -warnaserror` og
  `dotnet test Byggevaernet.slnx`; sektionen er først færdig, når begge
  kommandoer består.

## 5. Manuel test

- [ ] 5.1 Sektion 1 – kontrollér B2: upload-labelen er
  "Dokumenttype (valgfri)", filter-labelen er "Vis dokumenttype", "Dine
  dokumenter" står som H4, alle otte filtervalg kan ses uden rulning, filteret
  nulstilles efter sletning af sidste dokument, slettebeskeden vises,
  upload-beskeden fjernes, og redigering viser ingen succesbesked; projektejer
  krydser hvert punkt af.
- [ ] 5.2 Sektion 1 – kontrollér B1: Dashboardets tre filtervalg viser de
  samme fundtyper som før efter den statiske omlægning; projektejer krydser
  punktet af.
- [ ] 5.3 Sektion 2 – kontrollér kortene: frist- og økonomifund vises i hvert
  sit RadzenCard, kortene på Dashboard har dokumentlink og kortene på detaljesiden har ikke, hvert økonomifund
  starter foldet sammen på både Dashboard og detaljesiden, og "Vis AI-forklaring"/"Skjul AI-forklaring" påvirker
  kun det valgte fund; projektejer krydser hvert punkt af.
- [ ] 5.4 Sektion 2 – kontrollér C6: frist uden dato viser "Årsag: …",
  relative frister viser "Hændelse: …" med antal og enhed når de findes, og
  absolutte frister uden dato ikke viser fristtypen, og detaljesiden viser fortsat fristen med "Afhænger af en hændelse: ..."; projektejer krydser hvert
  punkt af.
- [ ] 5.5 Sektion 3 – kontrollér tidslinjen: kommende og fremhævede frister
  vises i datorækkefølge i den aftalte RadzenTimeline, overskredne frister er adskilt, og
  frister uden dato står under "Uden dato" uden for tidslinjen; projektejer
  krydser hvert punkt af.
- [ ] 5.6 Sektion 4 – kontrollér fælles layout og tema: Dashboard,
  Dokumenter og DokumentDetaljer har samme overskriftsniveau og maksimale
  bredde, upload og dokumentliste er separate RadzenCard, og det valgte tema
  og farver anvendes som aftalt; projektejer krydser hvert punkt af.
