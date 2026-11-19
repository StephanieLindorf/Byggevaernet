# Design

## Kontekst

Se `proposal.md` for motivation og afgrænsning. Den nuværende baggrundstjeneste sender et analyse-id til `IDokumentAnalysator` og markerer derefter analysen som færdig. Den eneste registrerede implementering er `SimuleretDokumentAnalysator`. Dokumentets sider er gemt som `Side`-poster, og JSON-skemaet indeholder et felt `dato`. Udviklingssættet har PDF'er og `.facit.json`-filer, men der findes endnu ikke et evalueringsprogram.

Ændringen berører kø, lagring, klientvisning, promptfiler og et nyt evalueringsprogram. Designet følger ADR-0001, ADR-0003, ADR-0004, ADR-0006, ADR-0009, ADR-0010 og ADR-0011.

## Mål / Ikke-mål

**Mål:**

- Beholde dokument- og Ollama-adgang i API'et; klienten kalder fortsat kun API'et.
- Lade modellen klassificere og udtrække tekst, mens C# verificerer citater og styrer lagring og status.
- Gemme et vellykket analyseresultat samlet og bevare en genstartbar fejlstatus ved model-fejl.
- Genbruge appens tekstudtræk, analyse og citatverifikation i evalueringsprogrammet.
- Holde promptudviklingen adskilt fra den låste evaluering.

**Ikke-mål:**

- Tilføje, aflæse, beregne eller tillade manuel indtastning af fristdatoer. En AI-frist har kun `fristtype`, `haendelse`, `antal` og `enhed` samt de fælles `Fund`-felter.
- Tilføje sortering, oversigt eller tidslinje over frister.
- Kalde Ollama fra klienten eller kræve Ollama i automatiske tests.
- Bruge testdata til promptudvikling før promptlåsningen.

## Beslutninger

### Input, resultat og lagringsgrænse

Ændr `IDokumentAnalysator`, så den modtager den samlede dokumenttekst med sidemarkører og en `CancellationToken` og returnerer et typet resultat med alle fundne `Frist`- og `OekonomiskForhold`-data. En enkelt fælles komponent bygger teksten med `[SIDE n]` før hver sides tekst. Baggrundstjenesten og evalueringsprogrammet bruger begge denne komponent; dermed evalueres samme inputopbygning som appen bruger. Analysatoren foretager ét kald med hele teksten og har ingen databaseadgang.

Baggrundstjenesten indlæser sideteksterne og kalder den fælles tekstkomponent og derefter analysatoren. Efter at hele svaret er valideret, verificerer tjenesten alle citater mod den angivne side med ADR-0004-normalisering og gemmer alle fund samt status `Faerdig` i én databasetransaktion. En fejl eller afbrydelse før commit efterlader ingen delvise fund. Ved API-nedlukning genkendes annulleringen på selve nedlukningens token; analysen forbliver `IGang`, så ADR-0011 kan håndtere den ved næste opstart. En Ollama-timeout er derimod en `TaskCanceledException`, hvor nedlukningens token ikke er annulleret, og den sættes til `Fejlet`.

Analysatorens resultat bærer både de validerede fund og det rå modelsvar. Hvis svaret er ugyldigt, bærer undtagelsen fra analysatoren også det rå svar, så evalueringsprogrammet kan gemme det, selv når JSON'en ikke kan parses. Appen logger eller gemmer aldrig råsvaret.

### Fundmodel og citatverifikation

Gem `Fund`, `Frist` og `OekonomiskForhold` med EF Cores TPH-mapping i én `Fund`-tabel med discriminator. Gem modellens sidetal direkte på `Fund`. Relation til `Side` er valgfri; når sidetallet ikke findes i dokumentet, gemmes fundet uden `Side`-relation og markeres som ikke verificeret. Det ugyldige sidetal gør ikke i sig selv analysen fejlet.

En relativ frist kræver altid en hændelse. `antal` og `enhed` er valgfrie og returneres kun, når teksten angiver dem. `Enhed` bevarer værdierne `dage`, `uger`, `maaneder`, `hverdage` og `arbejdsdage`. Fristen har ingen datofelter. Citatverifikationen normaliserer whitespace, linjeskift og orddeling som angivet i ADR-0004. Fund, der kun afviger på disse måder, verificeres; et citat, der ikke kan verificeres, gemmes synligt som ikke verificeret.

### Ollama, konfiguration og validering

Registrér den rigtige API-analysator i alle miljøer, og fjern `SimuleretDokumentAnalysator`. Brug eksisterende `HttpClient` og `System.Text.Json`; tilføj ingen NuGet-pakke. Ollamas adresse, model, kontekstvindue og timeout ligger i API'ets konfiguration. Evalueringsprogrammet indlæser den samme API-konfiguration, så det evaluerede kald bruger appens egen opsætning. Modelindstillinger følger ADR-0010: `qwen3.5:4b`, `num_ctx` 16384, `temperature` 0 og `think` false. Send JSON-skemaet med hvert kald.

Grænsen på 15 sider fra ADR-0010 er fortsat den regel, brugeren møder ved upload. Tokenestimatet er en intern kontrol før kaldet og kan afvise et dokument under 15 sider, når siderne indeholder mere tekst end spikets; det erstatter ikke sidetalsgrænsen. Når estimatet overskrider kontekstvinduet, sættes analysen til `Fejlet` med beskeden "Dokumentet indeholder for meget tekst til at kunne analyseres.", og Ollama kaldes ikke.

ADR-0010's spike målte ca. 260 inputtokens pr. side. De to sider i spike-eksemplet havde henholdsvis 723 og 799 tegn, svarende til ca. 2,78 og 3,07 tegn pr. token. Brug derfor et konservativt estimat på `ceil(antal tegn / 2,5)` for systemprompten og den sidemarkørmærkede dokumenttekst, læg 128 tokens til schema-/protokoloverhead, og reservér 600 outputtokens pr. dokumentside som i ADR-0010. Spikets basislinje var ca. 80 tokens inklusive systemprompten, og skemaet indgår ikke i det, modellen læser; 128 tokens ligger derfor over den målte basislinje. Læg 10 % sikkerhedsmargin til den samlede sum. Teksten afkortes aldrig.

Sæt en konfigurerbar timeout med standardværdi 900 sekunder (15 minutter). ADR-0010 angiver en forventet svartid på op til 10–13 minutter for et dokument på 15 sider på udviklingsmaskinen; 15 minutter giver en begrænset buffer. En timeout fra `HttpClient` er en `TaskCanceledException`, hvor nedlukningens token ikke er annulleret, og giver status `Fejlet` med den generelle faste besked. En forbindelsesfejl giver samme status og besked. Log kun analyse-id og fejltype; log aldrig dokumenttekst, prompt, råt modelsvar eller exception-besked.

Fjern `dato` fra JSON-skemaet. Gør `haendelse` påkrævet for relative frister og `antal` samt `enhed` valgfrie. Skemaet bevarer alle fem enhedsværdier. Systemprompten beskriver felterne, kræver ordrette citater og sidetal og beder om en økonomisk forklaring af konsekvensen for husbyggeren. Forklaringen gemmes og vises under etiketten "AI-forklaring", adskilt fra citatet; US-5.2 kriterie 1 ligger i en senere change.

Validér hele svaret i backend mod JSON-struktur, obligatoriske felter, typer og enumværdier, før fund oprettes. Ét ugyldigt fund gør hele svaret ugyldigt; dette gælder også en relativ frist uden hændelse eller med kun `antal` eller kun `enhed`. De to felter er valgfrie, men skal enten begge være til stede eller begge mangle. Gem ikke delvise fund. Modellen får ikke lov at sætte verifikationsstatus.

### Klientens visning

Vis frister og økonomiske forhold separat på dokumentets detaljeside med side, ordret citat og verificeringsstatus. Vis ikke-verificerede fund med ADR-0004-advarsel, og vis en tom besked for hver fundtype uden fund. Vis økonomisk forklaring under "AI-forklaring" adskilt fra citatet. Den eksisterende statuspolling viser færdige fund uden genindlæsning. Ved genanalyse ændres dialogteksten til "De eksisterende fund og de datoer, du har angivet for dem, slettes."; bekræftelse sletter i denne change den gamle analyse og dens fund, mens annullering bevarer dem.

### Evalueringsprogram og matchning

Tilføj et konsolprogram under `evaluering/`, der tager en mappe med dokumenter og en outputmappe. Det bruger appens PDF-tekstudtræk, fælles sidemarkørkomponent, analysator og citatverifikation. `.facit.json`-felter, der ikke er relevante for et fund, behandles ens, hvad enten de mangler eller er `null`. Programmet har ikke en separat prompt eller en separat citatverifikation. Før promptlåsning køres det kun mod `evaluering/udviklingssaet/`.

Til matchning normaliseres citater med samme normalisering som citatverifikationen og opdeles i ord. Overlap er antallet af ord i den længste fælles sammenhængende ordsekvens. Et par er muligt, hvis overlap er mindst 50 % af det korteste citats ordtal. Sortér alle mulige par efter størst overlap og derefter facit-id; tildel grådigt, når hverken modelfund eller facitfund allerede er brugt. Modelfundenes oprindelige rækkefølge er sidste stabile tie-break. Tomme citater matcher ikke.

Rapportér pr. fundtype matchede/fundne, oversete og falske fund samt præcision og recall. Rapportér også korrekt side blandt matchede fund, andel verificerede citater af **alle modellens fund**, korrekt fristtype blandt matchede frister, gyldige JSON-svar og svartid pr. dokument. Knyt begrundelsen til falske fund, der overlapper et `ikkeFund` i facit. Vis `N/A`, når en nævner er nul. Et dokument med ugyldigt svar tæller med i nævneren for gyldige JSON-svar, og alle dets facitfund tælles som oversete; dokumentet springes aldrig over. Gem hvert råt modelsvar og rapporten som evalueringsoutput; skriv dem ikke i loggen.

### Promptudvikling og låsning

Agenten skriver første promptversion. Projektejeren kører evalueringsprogrammet på udviklingssættet og giver rapporten til agenten, som justerer prompten. Hver iteration committes, så forløbet kan følges. Der bruges kun `evaluering/udviklingssaet/` indtil prompten er låst.

Projektejeren sætter tagget `prompt-laast-v1` på committen med systemprompt, JSON-skema, modelparametre og sidemarkøropbygningen og pusher tagget med `git push origin prompt-laast-v1`. Ændringer efter tagget udgives som v2. Først efter låsningen flettes testsættet ind; projektejeren kører derefter evalueringen én gang og committer rapporten og de rå svar fra testsættet.

### Automatiske tests

Brug en fake `IDokumentAnalysator` til baggrundstjeneste- og API-tests. Brug også en fake `HttpMessageHandler` omkring den rigtige Ollama-analysator til ugyldig JSON, skemabrud, timeout, forbindelsesfejl og overskredet kontekstvindue. Verificér, at overskridelse ikke sender et HTTP-kald, timeout sætter analysen til `Fejlet`, og nedlukning efterlader den `IGang`.

Unit-test matchningen for lige under og præcis 50 %, modelcitat der indeholder hele facitcitatet, konkurrerende modelfund, grådig tildeling, én-til-én-grænsen og deterministiske tie-breaks. Test også at manglende og `null`-felter i facit behandles ens, og at et ugyldigt JSON-svar tælles med som ugyldigt, mens alle dokumentets facitfund tælles som oversete. Brug SQLite i hukommelsen til integrationstests af transaktioner og rollback; CI kræver hverken Ollama eller SQL Server.

## Risici og afvejninger

- **[15 sider er ikke garanti for, at alle dokumenter kan analyseres]** → Spike-eksemplets sider havde 723–799 tegn. En tæt A4-side har typisk flere tegn, så tokenestimatet kan afvise dokumenter under 15 sider. Grænsen på 15 sider fra ADR-0010 bygger på spikets korte sider og er derfor ikke en garanti for, at et dokument kan analyseres.
- **[Tokenestimatet er omtrentligt]** → Kalibrér det konservativt mod spike-målingen, brug prompt- og outputreserve samt sikkerhedsmargin, kontrollér grænsen før Ollama-kaldet, og afvis i stedet for at afkorte.
- **[Et gyldigt JSON-svar kan bryde skemaet]** → Validér hele svaret før mapping og lagring; test ugyldige, manglende og ugyldigt typede felter.
- **[Modellen kan angive en forkert kilde]** → Gem sidetal, verificér citatet i C#, og vis ikke-verificerede fund med advarsel.
- **[Prompten kan overtilpasses]** → Brug alene udviklingssættet før låsning, gem hver iteration i et commit, og kør testsættet først efter tagget og kun én gang.
- **[Rå svar kan indeholde dokumenttekst]** → Gem dem kun som eksplicitte evalueringsartefakter; skriv dem ikke i applikationslogge eller produktionsdata.

## Migration

Opret EF Core-migrationen for fundmodellen, og anvend den mod lokal SQL Server med `dotnet ef database update`. SQLite-testene bruger ikke migrationer; de opretter deres testdatabase uden migrationskørsel.

## Åbne spørgsmål

Ingen.
