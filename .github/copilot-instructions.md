# Instruktioner til AI-agenter i Byggeværnet

Byggeværnet er et proof of concept, der hjælper private husbyggere med at finde frister og økonomiske forhold i deres byggedokumenter ved hjælp af en lokal sprogmodel. Systemet er et supplement til, ikke en erstatning for, professionel rådgivning.

## Arbejdsgang

- Implementér kun ud fra en OpenSpec-change. Læs changens proposal, specifikationer og tasks, før du skriver kode, og afkryds tasks løbende.
- Afkryds først en task, når du har vist resultatet af den fulde testkørsel (antal bestået, fejlet og sprunget over). Resultatet af en fokuseret kørsel er ikke nok.
- Implementér kun det, changen beskriver. Tilføj ikke funktioner, felter eller endpoints, der ikke er specificeret.
- Er specifikationen uklar, eller vil opgaven afvige fra en vedtagen ADR, så stop og spørg i stedet for at gætte.
- Tilføj ikke NuGet-pakker ud over dem, der er nævnt nedenfor, uden at spørge først.
- Afslut hver opgave med et kort resumé: hvad du har lavet, hvilke filer der er ændret, og hvad projektejer bør kontrollere. Resuméet bruges i issuets AI-standup-log.
- OpenSpec kaldes fra PowerShell som `openspec.cmd`, ikke som `openspec` (execution policy), ikke via `cmd /c` (Copilot CLI læser `/c` som C-drevet) og ikke via `npm exec` (kan hente pakker fra registret).
- Tekstfiler læses i Windows PowerShell 5.1 med `-Encoding UTF8`. Ellers bliver æ, ø og å forkerte ved optælling og sammenligning.
- Brug relative stier fra repoets rod. Læs og skriv aldrig uden for repoet, heller ikke i NuGet-cachen eller andre mapper under brugerprofilen. Mangler du oplysninger om et bibliotek, så spørg.
- Eksisterende filer redigeres. De slettes og genoprettes ikke, heller ikke ved store ændringer, så diffen viser, hvad der er bevaret.

## Teknologi

- .NET 10 og C# med nullable reference types slået til.
- Blazor WebAssembly, hostet af API-projektet på samme domæne (ADR-0007).
- Radzen Blazor Components til al UI (ADR-0005). Byg ikke egne komponenter, hvis Radzen har en.
- Ny datahentning i en Blazor-komponent lægges ikke ind i en eksisterende `try` i `OnInitializedAsync`. Blazor tegner kun ved det første `await`, så eksisterende indlæsningstekster ellers aldrig vises. Hentningen lægges, hvor prompten angiver (fx `OnParametersSetAsync`); angiver prompten det ikke, så spørg.
- Refit til kald fra klient til API.
- ASP.NET Core Web API med Swagger/OpenAPI.
- Entity Framework Core med SQL Server, code-first med migrations.
- ASP.NET Core Identity med cookie-login. `Bruger` arver fra Identity's brugerklasse; der er ingen separat brugertabel. Identity's standardkrav til adgangskoder bruges uændret.
- PdfPig til tekstudtræk fra PDF, side for side.
- xUnit til tests.
- Kun i testprojektet: `Microsoft.AspNetCore.Mvc.Testing` til integrationstests og `Microsoft.EntityFrameworkCore.Sqlite` med en database i hukommelsen. Tests må ikke kræve LocalDB eller SQL Server, fordi CI kører på Linux. EF Core's InMemory-provider bruges ikke, da den ikke understøtter transaktioner.
- Ollama som lokal sprogmodel, kaldt udelukkende fra API-projektet (ADR-0009).

## Projektstruktur

```
src/
├── Byggevaernet.Api/       Web API, EF Core, Identity, AI-integration, hoster klienten
├── Byggevaernet.Client/    Blazor WebAssembly, Radzen, Refit
└── Byggevaernet.Shared/    DTO'er
tests/
└── Byggevaernet.Tests/
prompts/                    Prompt og JSON-skema til dokumentanalysen
```

- Kode placeres i mapper pr. område med namespace svarende til mappen: `Brugerkonto`, `Dokumenter`, `Analyser` og `Overblik` (ADR-0007, tillæg 2026-12-03). Interface og implementering ligger i samme mappe. Entiteter placeres i det område, der ejer dem. `Data`, `Identity` og `Migrations` i Api samt `Pages`, `Layout` og `Components` i Client er undtaget.
- Interne resultattyper i Api navngives `…Resultat`, ikke `…Result`.
- DTO'er placeres kun i `Byggevaernet.Shared`.
- Enums, der bruges i DTO'er, ligger i `Byggevaernet.Shared` og deles af API'ets entiteter og DTO'erne.
- Enums, der gemmes som tal (fx `Fristtype` og `Enhed`), må ikke få ændret rækkefølge. Nye værdier tilføjes til sidst.
- Refit-interfaces ligger i `Byggevaernet.Client` og registreres med `AddRefitGeneratedClient`.
- Valideringsfejl i brugerens forespørgsel giver 400 med den fælles fejl-DTO `FejlResponse` med
  danske fejlbeskeder. Svar-DTO'er ved succes indeholder kun data og intet flag, der gentager
  statuskoden. De eksisterende `DokumentFejlResponse` og flagene i Brugerkontos svar-DTO'er
  omlægges i en senere change.
- Opslag på en ressource, der ikke findes eller tilhører en anden bruger, giver 404 med `NotFound()`
  uden fejl-DTO.
- Endpoints uden svarindhold (fx logout og sletning) svarer 204 No Content. Der laves ikke en
  svar-DTO med en `bool`, der altid er `true`.
- Svar med 201 eller 202 bruger `Created(…)` eller `Accepted(…)` med en eksplicit adresse, ikke
  `CreatedAtAction` eller `AcceptedAtAction` med `nameof(…Async)`. ASP.NET Core fjerner endelsen
  `Async` fra handlingsnavne, så adressen ikke kan bygges, og svaret fejler, efter at handlingen
  er udført.
- Refit-interfaces bruger `ApiResponse<T>` (eller `IApiResponse` uden indhold), og klienten læser
  fejlbeskeder fra `response.Error`.
- DTO'er, der bindes til formularer, er klasser med `get; set;`, så Radzen kan binde direkte til
  dem. Svar-DTO'er må være records.
- Klienten refererer aldrig til `Byggevaernet.Api`, og EF Core-entiteter sendes aldrig til klienten.

## Navngivning og sprog

- Domænebegreber, deres betydning og forretningsregler står i `docs/domaenemodel.md`. Brug præcis de navne, og opfind ikke nye begreber.
- Domænebegreber skrives på dansk: `Bruger`, `Byggeprojekt`, `Dokument`, `Fund`, `Frist`.
- Æ, ø og å skrives som ae, oe og aa i alle navne i koden, databasen, URL'er og JSON-felter: `Oekonomi`, `Haendelse`, `Maaneder`.
- Tekniske endelser og framework-begreber beholdes på engelsk: `DokumentService`, `DokumentController`, `DokumentDto`.
- DTO'er, der er hele request- eller response-body for et endpoint, navngives `…Request` og
  `…Response` efter handlingen (fx `LogIndRequest`, `BrugerSessionResponse`). Typer, der indgår
  i en request eller response, fx elementer i en liste, navngives `…Dto` (fx `DokumentDto` i
  `DokumentlisteResponse`).
- Databasetabeller får navn efter deres `DbSet` (flertal). Der bruges ikke `ToTable` med eksplicitte navne.
- Al tekst i brugerfladen skrives på korrekt dansk med æ, ø og å.
- Mapper og navnerum navngives efter funktionsområdet (fx `Dokumenter`, `Analyser`, `Brugerkonto`)
  og må ikke hedde det samme som en entitet. C# fortolker ellers entitetens navn som navnerummet
  i andre filer, fx `new Analyse` som navnerummet `Analyse`.
- Identifikatorer må ikke indeholde apostrof. Brug sammenskrevne former: `Pdfer`, `Ider`, ikke `Pdf'er`.
- Metoder må ikke hedde det samme som en type, der bruges i samme klasse (fx en metode `Fristtype(string)` i en klasse, der bruger enummet `Fristtype`).
- Kommentarer skrives på dansk.
- Øvrige navne følger Microsofts C#-konventioner.

## Bindende arkitekturbeslutninger

- Den gældende datamodel står i `docs/domaenemodel.md`. Diagrammer i ADR'er viser datamodellen, som den var, da ADR'en blev vedtaget. Ved uoverensstemmelse gælder domænemodellen.
Læs den relevante ADR i `docs/adr/`, før du implementerer noget, den berører. Filerne hedder
`NNNN-kort-titel.md`, fx `0008-lagring-af-pdf-i-sql-server.md`.

- **ADR-0001:** Hele dokumentets tekst sendes til sprogmodellen i ét kald med en `[SIDE n]`-markør før hver side.
- **ADR-0002:** Scannede PDF'er gemmes, men markeres som ikke analyserbare. Der startes ingen analyse på dem.
- **ADR-0003:** Sprogmodellen udtrækker og klassificerer. Al datoberegning, sortering og fremhævning sker i C#. AI-output må aldrig bruges til datoberegning.
- **ADR-0004:** Ethvert AI-fund skal have sidetal og ordret citat. Backend kontrollerer, at citatet står på den angivne side, og markerer fundet som verificeret eller ikke verificeret.
- **ADR-0006:** AI-funktionalitet og deterministisk kode implementeres i separate changes.
- **ADR-0007:** Klienten kalder aldrig sprogmodellen direkte.
- **ADR-0008:** PDF-filer gemmes i SQL Server. Filindhold ligger i `DokumentFil`, tekst pr. side i `Side`. Relationerne fra `Bruger` og ned er sat op med kaskadesletning.
- **ADR-0009:** Kontekstvinduet sættes eksplicit i hvert kald til Ollama. Er dokumentet for langt, afvises analysen; tekst må aldrig afkortes uden brugerens viden. Svaret valideres mod `prompts/dokumentanalyse.schema.json`.
- **ADR-0010:** Sprogmodellen er qwen3.5:4b med num_ctx 16384, temperature 0 og think false. Dokumenter over 15 sider markeres som for lange til analyse. Filer over 20 MB afvises ved upload.
- **ADR-0011:** Analyser lægges i en kø og afvikles én ad gangen af en baggrundstjeneste med eget scope. Statusforløbet er Afventer, I gang, Færdig eller Fejlet. Ved opstart sættes analyser med status I gang til Fejlet, og analyser med status Afventer lægges i køen igen.

## Tekst og formatering

- Tekst til sprogmodellen bruger `"\n"` som linjeskift, aldrig `Environment.NewLine`. Promptfiler normaliseres til `"\n"` ved indlæsning.
- Formatering med `da-DK` bruger eksplicitte formatstrenge (fx `"0.0"`) frem for standardformater som `P1`, hvis output afhænger af platformens kulturdata. Dato- og tidsformater, der ikke vises for brugeren, formateres med `InvariantCulture`.
- Tekst, som brugeren ser, skal stå ordret i changens spec, design eller prompten. Formulér den ikke selv; mangler den, så stop og spørg.

## Sikkerhed

- Alle endpoints kræver login, undtagen oprettelse af konto og login.
- Login håndhæves af et globalt `AuthorizeFilter`. Beskyttede endpoints markeres ikke med
  `[Authorize]`; kun undtagelserne markeres med `[AllowAnonymous]`.
- Alle databaseopslag filtreres på den indloggede brugers id. En bruger må aldrig kunne se eller ændre andres data, heller ikke ved at ændre et id i en URL.
- Ingen hemmeligheder eller forbindelsesstrenge i klientprojektet.
- Dokumentindhold og AI-svar må ikke skrives i logfiler.
- Beskeder til brugeren er faste danske konstanter, som vælges ud fra fejlens type. `exception.Message` må aldrig vises, gemmes eller logges, heller ikke når beskeden er dansk og fast.
- En `record`, der bærer følsomt indhold (dokumenttekst, råt modelsvar), overskriver `ToString()` og udelader indholdet, da den automatiske `ToString()` skriver alle offentlige egenskaber ud.

## Test

- Deterministisk kode skal have tests i `tests/Byggevaernet.Tests`. Unit tests tester en klasse
  isoleret. Tests, der går gennem `WebApplicationFactory` eller en database, er integrationstests
  og kaldes sådan i planer og resuméer.
- Hvert acceptkriterie i changen skal så vidt muligt dækkes af mindst én test. Testnavnet henviser
  til user story og kriterie, fx `US_2_1_Kriterie2_AfviserFilDerIkkeErPdf`.
- Hver test dækker ét acceptkriterie eller ét scenarie. Flere eksempler på samme regel samles i én `[Theory]` med `InlineData`.
- Tests af krav fra en ADR navngives `ADR_NNNN_…`, fx `ADR_0008_ByggeprojektHarObligatoriskEnTilEnRelationMedKaskadesletning`. Præfikset skal pege på den ADR, testen beviser.
- Tests, der hverken dækker et acceptkriterie eller en ADR, men et teknisk krav fra design.md
  eller en regel i denne fil, navngives `<Enhed>_<ForventetAdfaerd>` uden præfiks, hvor enheden
  er den handling eller metode, der testes (fx `LogUd_KraeverLogin`). Manglende `US_`- eller
  `ADR_`-præfiks betyder, at testen ikke indgår i sporbarheden til krav.
- Eksisterende tests fra tidligere changes må ikke ændres eller omdøbes; nye krav dækkes af nye
  tests. Testmetoder og kontroller ændres aldrig. Testdata og hjælpeklasser må kun ændres, når det er
  nødvendigt for en ny grænseflade, og testen stadig beviser det samme; ændringen begrundes i
  resuméet. En ændring af en hjælpeklasse, der ændrer, hvad testen beviser, svarer til at ændre testen.
- Typer, som eksisterende tests bruger, får ikke nye positionelle parametre. Ny data lægges i nye typer.
- Tests af en klasse lægges i den eksisterende testklasse for klassen (`<Klasse>Tests`). Der oprettes
  ikke en ny testklasse pr. change.
- Mappingtests bruger forskellige værdier i alle felter og kontrollerer hvert felt, så ombyttede felter
  opdages.
- Tests af sortering indsætter data i en anden rækkefølge end den forventede. Data vælges, så hvert sorteringskriterie afgør rækkefølgen mindst ét sted (fx to fund med samme dato og forskellige dokumentnavne).
- Tests af gruppering kontrollerer indholdet af alle grupper, også de tomme. `Assert.All` bruges ikke alene, da den består på en tom liste.
- Tests af en hashfunktion eller anden ren beregning kontrollerer mod en fast, uafhængigt beregnet
  værdi, ikke kun at to kald giver det samme.
- Tests af formatering med en bestemt kultur sætter `CurrentCulture` til en anden kultur (fx `en-US`),
  så de ikke består tilfældigt på en dansk maskine.
- SQLite i hukommelsen bruges med en eksplicit åbnet `SqliteConnection`. Tilgår en baggrundstjeneste
  og testen databasen samtidig, må de ikke dele én forbindelse; brug en navngiven in-memory-database
  med `Cache=Shared`. Det gælder også tests, der bygger baggrundstjenesten uden testfabrikken, og
  testtrådens egne opslag.
- Test-PDF'er til analyse har mindst 20 tegn pr. side, og testen kontrollerer `Analyserbar` efter
  upload. PDF'er bygget med PdfPigs Standard14-skrifttyper bruger kun ASCII (Helvetica kan ikke skrive "å").
- Kald til Ollama erstattes af en fake i unit tests. Sprogmodellens kvalitet evalueres separat mod
  testsættet, ikke i unit tests.
