# Byggeværnet

AI-understøttet beslutningsstøtte til private husbyggere. Proof of concept udviklet som semesterprojekt på 4. semester, Datamatiker (UCL).

## Om projektet

Private husbyggere modtager kontrakter, tilbud og tidsplaner med frister og økonomiske vilkår, som er svære at overskue for lægfolk. Byggeværnet lader brugeren samle sine byggedokumenter ét sted og analysere dem med en lokal sprogmodel.

MVP'en fokuserer på de to funktioner, som spørgeskemaundersøgelsen prioriterede højest:

- **Deadlines og tidsfrister**, både absolutte og relative til en hændelse.
- **Økonomiske forhold og potentielle ekstraudgifter**, med en kort forklaring på almindeligt dansk.

Alle fund vises med sidetal og ordret citat fra dokumentet. Backend kontrollerer, at citatet faktisk står på den angivne side, og markerer fundet som verificeret eller ikke verificeret.

Byggeværnet er et supplement til, ikke en erstatning for, professionel rådgivning.

## Status

Implementering påbegyndt. Første change: add-brugerkonto (brugerstyring).

## Arkitektur

Se [docs/arkitektur.md](docs/arkitektur.md) for komponentoversigt og analyseflow, og [docs/adr/](docs/adr/README.md) for de bindende arkitekturbeslutninger. De bærende principper er:

- **AI udtrækker, kode beregner** ([ADR-0003](docs/adr/0003-ai-udtraekker-kode-beregner.md)): sprogmodellen finder og klassificerer; al datoberegning sker i deterministisk C#-kode.
- **Verificerbare fund** ([ADR-0004](docs/adr/0004-verifikation-af-ai-fund-via-citat.md)): ethvert fund skal have et ordret citat, som valideres mod dokumentets tekst.
- **Lokal sprogmodel** ([ADR-0009](docs/adr/0009-lokal-sprogmodel-via-ollama.md)): dokumenterne forlader aldrig maskinen.

## Teknologistak

| Lag | Teknologi |
|---|---|
| Frontend | Blazor WebAssembly, Radzen Blazor Components, Refit |
| Backend | ASP.NET Core Web API, C#, ASP.NET Core Identity (cookie) |
| Data | SQL Server, Entity Framework Core |
| AI | Ollama med lokal sprogmodel, struktureret output via JSON-skema |
| Proces | OpenSpec (Spec-Driven Development), GitHub Copilot, GitHub Projects |

## Kom i gang

Forudsætninger:

- .NET 10 SDK
- SQL Server eller LocalDB
- [Ollama](https://ollama.com) med modellen hentet: `ollama pull qwen3.5:4b`

Opsætningsvejledning tilføjes, når projektskelettet er oprettet.

## Projektstruktur

```
src/
├── Byggevaernet.Api/       Web API, EF Core, AI-integration, hoster klienten
├── Byggevaernet.Client/    Blazor WebAssembly, Radzen, Refit
└── Byggevaernet.Shared/    DTO'er og kontrakter
tests/
└── Byggevaernet.Tests/
docs/
├── adr/                    Arkitekturbeslutninger
└── arkitektur.md           Komponent- og sekvensdiagrammer
prompts/                    Prompt og JSON-skema til dokumentanalysen
openspec/                   Specifikationer og changes (OpenSpec)
```

## Udviklingsproces

Projektet følger AI Specification Driven Development. Krav beskrives som user stories med Given/When/Then-acceptkriterier og omsættes til OpenSpec-specifikationer, som en AI-agent implementerer ud fra.

- **ADR'er er bindende** for implementering, også for AI-agenter. Se [.github/copilot-instructions.md](.github/copilot-instructions.md).
- **Changes afgrænses** efter grænsen mellem AI-funktionalitet og deterministisk kode ([ADR-0006](docs/adr/0006-opdeling-af-openspec-changes.md)).
- **AI's bidrag dokumenteres** løbende i hvert issues AI-standup-log.

### Definition of Done

Et issue må først flyttes til Done, når:

- [ ] alle acceptkriterier er opfyldt,
- [ ] automatiserede tests er skrevet og består,
- [ ] AI-genereret kode er gennemlæst og forstået,
- [ ] AI's bidrag er noteret i issuets AI-standup-log,
- [ ] koden er merget til master via pull request.

## Afgrænsning

Proof of concept, ikke et produktionsklart system. Følgende er bevidst udeladt i denne version:

- Kun dansksprogede, tekstbaserede PDF'er; scannede dokumenter gemmes, men analyseres ikke (ingen OCR).
- Ingen aktive notifikationer; deadlines fremhæves kun i overblikket.
- Frister i hverdage eller arbejdsdage beregnes ikke.
- Ét byggeprojekt pr. bruger.
- Ikke fuld GDPR-compliance.
