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
openspec validate <change-navn>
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
- [ ] Godkend kun `dotnet`, `dotnet ef` og `openspec` som kommandoer, aldrig generel tilladelse

## Fase 3: Verifikation

```text
dotnet build Byggevaernet.slnx --configuration Release -warnaserror
dotnet test Byggevaernet.slnx
dotnet list Byggevaernet.slnx package --vulnerable --include-transitive
```

Kommandoerne svarer til CI, så fejl fanges lokalt før PR.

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
openspec archive <change-navn>
git add openspec
git commit -m "Arkivér <change-navn>"
git push -u origin <change-navn>
```

- [ ] PR'en har `Closes #n` for hvert issue, der er fuldt implementeret
- [ ] Delvist implementerede issues står som `Relateret til #n` med begrundelse
- [ ] CI er grøn, og Definition of Done er krydset af
