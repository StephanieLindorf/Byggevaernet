# Arbejdsgang for OpenSpec-changes

> Tjekliste og skabeloner til projektejer. Dokumentet er ikke instruktioner til AI-agenter;
> agentens regler står i `.github/copilot-instructions.md` og `openspec/config.yaml`.

Hver change gennemløber de samme fem faser. Ingen kode skrives, før planen er godkendt i fase 1.

## Fase 0: Forberedelse

```text
git checkout master
git pull
git checkout -b <change-navn>
```

- [ ] Issues for changen har opdateret OpenSpec-reference
- [ ] Change-navnet følger konventionen `add-…` (ADR-0006)

## Fase 1: Propose og godkendelse af planen

### Prompt-skabelon

```text
Brug skillen openspec-propose til at oprette changen "<change-navn>".

Changen dækker:
- US-x.x (issue #n), alle acceptkriterier
- US-x.x (issue #n), kun acceptkriterie n

Uden for scope: <user stories eller kriterier, der bevidst udskydes>

Særlige forhold: <fx første brug af en teknologi, eller at AI-output verificeres mod testsættet>

Lav kun planlægningsartefakter. Skriv ingen kode.
```

### Review-tjekliste

**proposal.md**
- [ ] Henviser til de rigtige user stories og ADR'er
- [ ] Har afsnittet "Uden for scope"
- [ ] Blander ikke AI-funktionalitet og deterministisk kode (ADR-0006)

**specs/**
- [ ] Hvert acceptkriterie er præcis ét scenarie
- [ ] Ingen krav, der ikke står i user storyen
- [ ] OpenSpecs nøgleord (SHALL, MUST, Scenario, WHEN, THEN) er bevaret

**design.md**
- [ ] Følger de vedtagne ADR'er
- [ ] Bruger begreberne fra `docs/domaenemodel.md` og ae/oe/aa i navne
- [ ] Ingen NuGet-pakker ud over dem i `copilot-instructions.md`
- [ ] Ingen hemmeligheder eller forbindelsesstrenge med adgangskode i committede filer
- [ ] DTO'er ligger i `Byggevaernet.Shared`, og databaseopslag filtreres på brugerens id

**tasks.md**
- [ ] Hver task henviser til et acceptkriterie
- [ ] Deterministisk kode har tasks til unit tests

```text
openspec.cmd validate <change-navn>
git add openspec
git commit -m "Propose <change-navn>"
```

## Fase 2: Apply

Start en frisk Copilot-session (`/clear`).

### Prompt-skabelon

```text
Brug skillen openspec-apply-change til at implementere changen "<change-navn>".

Arbejd én sektion i tasks.md ad gangen. Efter hver sektion:
1. Kør dotnet build Byggevaernet.slnx --configuration Release -warnaserror og dotnet test.
2. Afkryds kun tasks, der er verificeret; tasks med manuel verifikation krydses af af mig.
3. Stop og giv mig et resumé af ændrede filer og hvad jeg bør kontrollere.

Fortsæt først til næste sektion, når jeg skriver "fortsæt".
```

- [ ] Commit efter hver godkendt sektion
- [ ] Godkend kun `dotnet`, `dotnet ef` og `openspec.cmd` som kommandoer, aldrig generel tilladelse
- [ ] Bed om testlisten før koden, skrevet som almindelig tekst i chatten
- [ ] Ved ændringer over ca. 15 linjer: bed agenten vise hele filen i chatten før godkendelse, da godkendelsesdialogen afkorter store diffs
- [ ] Det er filen på disken, der gælder: kontrollér med `type`, især efter flere runder med delvise rettelser. Passer linjetallet ikke med chatversionen, sammenlignes filen med den godkendte version uden mellemrum og linjeskift
- [ ] Store testfiler skrives i trin (fx hjælpeklasser, derefter testgrupper). Sig eksplicit, at senere trin indsættes før klassens afsluttende klammeparentes og ikke tilføjer en ny
- [ ] Nye mapper kontrolleres med `git add --dry-run` før commit, da `git status` kun viser mappen
- [ ] Prompten angiver, hvor ny datahentning i en Blazor-komponent skal ligge (ikke i en eksisterende `try` i `OnInitializedAsync`)
- [ ] Gennemgangen før commit sker på den fulde diff fra disken (`git status --short`, `git add -N .`, `git diff > ..\sektionN.diff`). Dialogen i Copilot bruges kun til at afvise åbenlyse brud

## Fase 3: Verifikation

```text
dotnet build Byggevaernet.slnx --configuration Release -warnaserror
dotnet test Byggevaernet.slnx
dotnet list Byggevaernet.slnx package --vulnerable --include-transitive
dotnet ef migrations has-pending-model-changes --project src/Byggevaernet.Api
```

Kommandoerne svarer til CI, så fejl fanges lokalt før PR.

- [ ] Det forventede antal tests er beregnet ud fra den godkendte testliste før kørslen (`[Theory]` med `InlineData` tæller pr. tilfælde)
- [ ] Antallet aflæses fra opsummeringen i en faktisk kørsel (`Passed: N`), ikke fra `--list-tests`
- [ ] Ved kode med samtidighed køres hele testsuiten 5–10 gange. Fejler én kørsel, stoppes der, og årsagen findes; der køres ikke igen, til det bliver grønt
- [ ] `--no-build` bruges kun lige efter et nyt Release-build
- [ ] `has-pending-model-changes` melder, at modellen ikke er ændret siden seneste migration

Før den manuelle test:

```text
dotnet ef database update --project src/Byggevaernet.Api
```

- [ ] Nye migrationer er kørt mod den lokale SQL Server (API'et kører ikke migrationer ved opstart)
- [ ] Browseren er genindlæst uden cache (F12 → Network → Disable cache, Ctrl+Shift+R), så gamle Blazor-filer ikke bruges
- [ ] Browserens automatiske oversættelse er slået fra, da den ændrer tekst, tal og filnavne
- [ ] Hvert acceptkriterie er afprøvet manuelt i browseren
- [ ] Testnavne følger `US_x_x_KriterieN_…`
- [ ] Jeg kan forklare den genererede kode

## Fase 4: AI-standup-log

Indsættes i hvert issue, changen dækker.

```markdown
### <Fase> – <change-navn> (dato)
**Prompt:** (indsæt prompten)

**Mine rettelser:**
- Fil: hvad Copilot havde skrevet → hvad jeg ændrede det til, og hvorfor

**Godkendt uden ændringer:**
- (fx tasks.md)
```

## Fase 5: Archive og pull request

```text
openspec.cmd archive <change-navn>
git add openspec
git commit -m "Arkivér <change-navn>"
git push -u origin <change-navn>
```

- [ ] PR'en har `Closes #n` for hvert issue, der er fuldt implementeret
- [ ] Delvist implementerede issues står som `Relateret til #n` med begrundelse
- [ ] CI er grøn, og Definition of Done er krydset af
- [ ] Krav, der er arkiveret som MODIFIED, er kontrolleret med `git diff --word-diff -w openspec/specs`, da arkiveringen ombryder linjerne

## Miljø og kommandoer

- En opdatering af Visual Studio kan fjerne .NET 10 SDK. Kør `dotnet --list-sdks` efter hver opdatering; .NET-SDK'er installeres med Microsofts standalone-installer.
- Fra PowerShell kaldes OpenSpec som `openspec.cmd`, ikke `openspec` (execution policy), ikke via `cmd /c` og ikke via `npm exec` (kan hente pakker fra registret).
- Tekstfiler læses i Windows PowerShell 5.1 med `-Encoding UTF8`, ellers bliver æ, ø og å forkerte ved optælling og sammenligning.
- I Command Prompt kopieres kun kommandoer ind, aldrig udskrift. Linjer som `C:\...>git status` læses som en kommando med `>` og laver tomme filer.
- Kør `chcp 65001` i Command Prompt før `type`, så æ, ø og å vises korrekt.
- I Command Prompt er `^` et escape-tegn. Git-kommandoer med `^` (fx `prompt-laast-v1^{commit}`) sættes i anførselstegn, eller man bruger `git rev-list -n 1 <tag>`.
- `git checkout <commit> -- <fil>` stager filen med det samme, så den vises med `git diff --cached`, ikke med `git diff`.
- `ollama list` starter selv Ollama-serveren og kan ikke bruges til at kontrollere, at Ollama er stoppet. Brug `tasklist | findstr /i ollama` og `curl http://localhost:11434`.
- "Stop Debugging" i Visual Studio stopper ikke altid `Byggevaernet.Api.exe`. Kontrollér med `tasklist | findstr /i Byggevaernet`, og stop med `taskkill /im Byggevaernet.Api.exe /f`.
