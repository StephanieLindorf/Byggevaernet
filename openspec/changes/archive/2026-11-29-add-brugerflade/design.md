# Design

## Context

Se `proposal.md` for motivation og afgrænsning. Klienten har i dag
Dashboard, Dokumenter og DokumentDetaljer som separate Razor-sider med
gentaget markup for frister og økonomiske forhold. `FristTidslinjeGruppering`
findes allerede og skal fortsat levere grupperingen af overskredne, kommende
og datoløse frister. Radzen Blazor 12.0.1 er den eksisterende UI-afhængighed,
og projektets klienttests er unit tests uden bUnit.

## Goals / Non-Goals

**Goals:**

- Gennemføre B2- og B1-rettelserne i klienten uden API-ændringer.
- Samle visningen af frister og økonomiske forhold i genbrugelige kort med
  uafhængig fold-ud-tilstand for hvert økonomisk fund.
- Bevare eksisterende tekster, rækkefølge, datahentning, fejlbehandling og
  `FormaterFrist` på detaljesiden, hvor denne change ikke fastsætter en ændring.
- Gøre tidslinje, layout og tema til selvstændige sektioner, så change kan
  afsluttes efter sektion 1, 2 eller 3.
- Verificere deterministisk logik med unit tests og resten med manuel test.

**Non-Goals:**

- Ingen ændringer i API, shared DTO'er, EF, analyseflow, prompt eller
  loginfunktionalitet.
- Ingen bUnit-komponenttests.
- Ingen fælles komponent til kildehenvisning og ingen flytning af
  `RedigerDokumentDialog`.
- Ingen ændring af `BrugerkontoLayout` eller login- og Opret konto-siderne,
  bortset fra at et nyt globalt tema kan gælde for hele appen.

## Decisions

### Fem prioriterede sektioner

Implementeringen planlægges i fem sektioner i denne rækkefølge: 1) rettelser,
2) kort, 3) Dashboard-tidslinje, 4) fælles layout og tema, 5) manuel test.
Hver af sektion 1-4 skal kunne bygge og bestå alle tests alene.
Sektion 5 indeholder projektejerens manuelle kontrolpunkter grupperet efter
sektion 1-4.

**Alternativ:** Én samlet implementering blev fravalgt, fordi den gør det
sværere at afslutte changen ved de aftalte kontrolpunkter.

### Dokumentfilter og slettebesked

Upload-feltets label bevares som "Dokumenttype (valgfri)". Filterets label
ændres til "Vis dokumenttype", og listen får overskriften "Dine dokumenter"
som H4 på samme niveau som "Upload et dokument". Filterets RadzenDropDown
konfigureres med en `PopupStyle`, der viser alle otte valg uden rulning; den
konkrete parameter kontrolleres mod Radzen.Blazor 12.0.1 før kodeændringen.

Nulstilling af filteret, når dokumentlisten bliver tom, placeres som en ren statisk metode i
`DokumentlisteFilter`, så den kan testes isoleret. Efter en gennemført
sletning sættes upload-beskeden til null, og dokumentlisten viser den
fastsatte besked `Dokumentet "{navn}" er slettet.`. Redigering viser fortsat
ingen succesbesked.

**Alternativ:** Nulstillingen blev ikke lagt direkte som UI-betingelse, fordi
den rene beslutningslogik skal kunne testes uden komponenttest.

### Statisk filtervisning

`OverblikFilterVisning` gøres `static`, fordi klassen ikke har tilstand.
Eksisterende `OverblikFilterVisningTests` ændres kun i instansieringskaldet;
forventningerne og testscenarierne bevares. Dette er den af projektejeren
godkendte undtagelse fra reglen om, at eksisterende tests ikke må ændres.

### Genbrugelige fundkort

Der oprettes `src/Byggevaernet.Client/Components` med namespace
`Byggevaernet.Client.Components`, og namespace importeres i `_Imports.razor`.
`FristKort` får den påkrævede parameter `FristDto Frist` samt de valgfrie
parametre `DateOnly? Dato`, `FristStatus? Status`, `string? Aarsag`,
`Guid? DokumentId` og `string? Dokumentnavn`. `OekonomiKort` får den
påkrævede parameter `OekonomiskForholdDto Forhold` samt `Guid? DokumentId` og
`string? Dokumentnavn`.

Hvert fund vises i et `RadzenCard`. Dokumentlinket vises kun, når både
`DokumentId` og `Dokumentnavn` er sat. Kortene sammensættes af eksisterende
Radzen-komponenter; de erstatter ikke nogen Radzen-komponent. Dashboard og
DokumentDetaljer bruger kortene, og den nuværende `FristVisning` fjernes.
Indhold, tekster og rækkefølge bevares ellers.

`OekonomiKort` starter foldet sammen. Hvert kort ejer sin egen midlertidige
tilstand, og knapperne bruger præcis "Vis AI-forklaring" og
"Skjul AI-forklaring". Ved udvidelse vises den eksisterende etiket
"AI-forklaring:" adskilt fra citatet.

### Fristårsag og hændelse

`DokumentFormatering` får den nye statiske metode `FormaterHaendelse`.
`FristKort` viser ved manglende dato først `Årsag: {årsag}`. For relative
frister vises derefter `Hændelse: {hændelse}` og kun når både antal og enhed
findes, tilføjes ` ({antal} {enhed})`. Absolutte frister uden dato får ingen
linje med fristtypen. Årsagsteksterne og `FormaterFrist` ændres ikke;
detaljesiden viser fortsat `FormaterFrist`.

### Dashboard-tidslinje

`FristTidslinjeGruppering` genbruges uændret. Kommende og fremhævede frister
renderes i `RadzenTimeline` med `FristKort` som indhold. Overskredne frister
forbliver adskilt, og frister uden dato renderes uden for tidslinjen under
overskriften "Uden dato". RadzenTimeline-parametrene er kontrolleret mod
pakkens XML-dokumentation for Radzen.Blazor 12.0.1.

Projektejerens beslutninger (task 3.1):

- Overskredne frister vises fortsat som en separat sektion med kort og får
  ingen egen tidslinje. En tidslinje viser et forløb fremad, mens overskredne
  frister kræver handling nu.
- Punkterne har ingen label; fristens dato står i `FristKort`. En label med
  datoen (`LabelContent`) blev implementeret i sektion 3, men ses ikke ved
  `LinePosition.Start` og fjernes derfor i sektion 4 (task 4.1).
- Punktet har `PointStyle.Warning` for fremhævede frister (samme farve som
  mærket "Inden for 14 dage") og `PointStyle.Base` for øvrige kommende frister.
- Tidslinjen bruger `LinePosition.Start`, så kortene får sidens bredde.
  `Orientation`, `AlignItems` og `Reverse` bruger standardværdierne.

### Fælles layout og tema

Dashboard, Dokumenter og DokumentDetaljer får samme sideopbygning,
overskriftsniveau og maksimale bredde under `MainLayout`. På Dokumenter
placeres upload og dokumentliste hver i sin egen `RadzenCard`. Temaet anvendes
globalt, så det også gælder appens øvrige sider uden at ændre deres
indhold eller layoutlogik.

Projektejerens beslutninger (task 4.1):

- Temaet er Radzens `material-base.css` med WCAG-laget `material-wcag.css`
  indlæst efter den i `index.html`. Udtrykket er fortsat Material, men laget har
  farver tilpasset kontrastkravene, så frister og advarsler kan læses af alle
  brugere. Temaet gælder hele appen; login- og Opret konto-siderne og
  `BrugerkontoLayout` ændres ikke i indhold.
- Den fælles maksimale bredde er 80rem på Dashboard, Dokumenter og
  DokumentDetaljer, fordi dokumentlistens faste kolonner fylder 70rem.
- Det fælles overskriftsniveau er sidetitlen (H1), som allerede er ens på de
  tre sider. Underoverskrifterne følger hver sides hierarki, så "Dine
  dokumenter" forbliver H4.
- På Dokumenter placeres upload og dokumentliste hver i sin `RadzenCard` med
  en indre `RadzenStack Gap="1rem"`. H4-overskriften står inde i kortet, og
  indhold og rækkefølge er uændret.
- "Kilde før fortolkning", en Danger-farve for overskredne frister og
  knappens størrelse holdes uden for changen og samles i et opfølgningsissue.

**Alternativ:** Der oprettes ikke egne HTML/CSS-komponenter, hvor Radzen har
en passende komponent; dette følger ADR-0005.

## Risks / Trade-offs

- **[Radzen API-parametre kan afvige fra forventningen]** → Kontroller
  `PopupStyle` og `RadzenTimeline` mod version 12.0.1 før kode og hold
  ændringen inden for den installerede version.
- **[Kortene kan utilsigtet ændre eksisterende visning]** → Bevar indhold,
  tekster og rækkefølge eksplicit, og verificer dem i den manuelle test.
- **[Uafklaret tidslinjeudformning kan give ombygning]** → Afklar punkter,
  labels og håndtering af overskredne frister før apply af sektion 3.
- **[Uafklaret tema kan give ombygning]** → Afklar tema, farver og fælles
  bredde før apply af sektion 4.
- **[Ingen bUnit-dækning]** → Brug unit tests til rene beslutningsmetoder og
  en struktureret manuel test for komponenter og sider.

## Migration Plan

Der er ingen database- eller API-migration. Ændringerne deployes som en
almindelig klientopdatering. Ved rollback rulles klientændringen tilbage til
den foregående version; serverkontrakter og gemte data er kompatible.

## Open Questions

Ingen. Tidslinjen er afklaret i task 3.1, og tema, bredde, overskriftsniveau
og labelen er afklaret i task 4.1.
