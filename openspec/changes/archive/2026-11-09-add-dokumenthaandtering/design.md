# Design

## Context

Se `proposal.md` for motivation og specifikationerne for brugeradfærden. API'et har i dag Identity, global `AuthorizeFilter`, EF Core med SQL Server og ét `Byggeprojekt` pr. bruger. Der findes endnu ingen dokumententiteter, dokumentendpoints eller PDF-behandling. Klienten bruger Blazor WebAssembly, Radzen og Refit. Integrationstests bruger `WebApplicationFactory` og en SQLite-database i hukommelsen.

Domænemodellen kræver `Dokument`, `DokumentKategori`, `Analysegrundlag` og tekst pr. `Side`. ADR-0002 kræver detektion af scannede PDF'er; ADR-0008 kræver lagring af PDF-bytes og sidetekst i SQL Server; ADR-0010 fastlægger 20 MB og 15 sider. ADR-0006 betyder, at arbejdet her er deterministisk og ikke omfatter AI-analyse.

## Goals / Non-Goals

**Goals:**

- Behandle og klassificere PDF'en på serveren ved upload, så sidetal og analysegrundlag fastlægges én gang.
- Holde PDF-bytes ude af forespørgsler til dokumentlisten og sikre data mod adgang på tværs af brugere.
- Bruge eksisterende Shared-, Refit-, Radzen-, EF Core- og testmønstre.

**Non-Goals:**

- Starte, køe eller udføre AI-analyse, OCR eller tekstgenkendelse af billeder.
- Levere download, forhåndsvisning, redigering af dokumentmetadata eller ændring af kategori efter upload.

## Decisions

### PDF-behandling ved upload

Tilføj PdfPig i API-projektet til at åbne uploadindholdet, tælle sider og udtrække tekst side for side. Kontrollér filens indhold med parseren; filendelse og `Content-Type` alene kan ikke bevise, at filen er en gyldig PDF. En fil, som ikke kan åbnes som PDF, afvises med den eksisterende 400-fejlkontrakt. Kontrollér størrelsen på serversiden, før hele indholdet læses eller gemmes, og afvis indhold over 20 MB, defineret som 20 × 1.024 × 1.024 = 20.971.520 bytes, så grænsen svarer til den filstørrelse, brugeren ser i Windows. Klienten kontrollerer også størrelsen før upload. Det er nødvendigt for US-2.1 kriterie 3, fordi ASP.NET Core som standard afviser forespørgsler over ca. 28,6 MB, før API'et kan svare med den danske besked. Serverkontrollen er stadig den bindende.

Gem tekst for alle PDF-sider, også sider hvor PdfPig ikke finder tekst. Tæl og behold præcist PdfPigs sidenumre fra 1. En PDF med mere end 15 sider klassificeres som `ForLang`; ellers klassificeres den som `Scannet`, når gennemsnittet af antal udtrukne tegn uden blanktegn pr. side er under 20; alle øvrige gyldige PDF'er klassificeres som `Analyserbar`. `ForLang` prioriteres, hvis en PDF både overskrider sidegrænsen og har lidt tekst, så alle filer over 15 sider opfylder US-2.1's eksplicitte statuskrav.

ADR-0002 kræver en fast tærskel, men fastlægger ikke værdien. Anbefalingen er **20 udtrukne, ikke-blanke tegn pr. side i gennemsnit**. Tærsklen er lav nok til ikke at stemple almindelige korte tekstsider som scannede, samtidig med at PDF'er uden meningsfuld tekst fra PdfPig markeres som ikke analyserbare. Tærsklen er en konservativ, testbar startværdi, ikke en empirisk måling af alle byggedokumenter. Gennemsnittet gør klassifikationen mindre følsom over for enkelte blanke eller sparsomme sider; blandede PDF'er kan stadig blive klassificeret som analyserbare, hvilket er den begrænsning, ADR-0002 allerede accepterer.

**Alternativer:** Afvisning af scannede filer ville afvige fra ADR-0002. OCR er uden for scope. En tærskel på nul tegn ville overse scannede filer, hvor PdfPig udtrækker enkelte artefakter; en høj tærskel ville oftere fejlklassificere korte, tekstbaserede sider.

### Persistens og API

Tilføj `Dokument` med Guid-id, byggeprojekt, uploadfilens navn, `DokumentKategori`, filstørrelse, uploaddato, sidetal og `Analysegrundlag`. Gem bytes separat i én-til-én-entiteten `DokumentFil` (`varbinary(max)`) og udtrukket tekst i `Side`, én række pr. PDF-side, som krævet af ADR-0008. Både entiteten og tabellen følger domænemodellens navn `Side`/`Sider`; ADR-0008's navn `DokumentSide` bruges ikke, da domænemodellen er den gældende datamodel. Konfigurér relationerne fra `Byggeprojekt` til `Dokument` og videre til fil og sider med kaskadesletning. Opret en EF Core-migration.

Implementér dokumentoperationer i API-projektet og request-/response-kontrakter i Shared; læg Refit-interfacet i Client og registrér det med `AddRefitGeneratedClient`. Dokumentforespørgsler tager udgangspunkt i den indloggede bruger og dennes byggeprojekt. Alle hentninger, uploads og sletninger filtreres efter ejerskab på serveren, også når et dokument-id kommer fra klienten. Global `AuthorizeFilter` beskytter endpoints; der tilføjes ingen `[Authorize]`-attributter eller anonyme undtagelser. Listeforespørgsler returnerer kun metadata og indlæser aldrig `DokumentFil`.

API-fejl følger projektets 400-response-kontrakt, og Refit-klienten læser fejl fra `response.Error`. Kategori vælges ved upload fra de syv værdier i domænemodellen og gemmes som `DokumentKategori`. Vælges ingen kategori, gemmes `Andet` (US-3.1 kriterie 3). Der indføres ikke en ny kategori eller en filtype som dokumentkategori.

**Alternativer:** Lagring af PDF-filer i filsystem eller bloblager ville kræve særskilt oprydning og fravige ADR-0008. At hente PDF-bytes sammen med listen ville være unødvendigt og gøre metadataforespørgsler dyrere.

### Brugerflade

Tilføj dokumentlisten, uploadformularen, detaljevisningen og sletningsbekræftelsen i den eksisterende Blazor-klient med Radzen-komponenter. Vis en tom liste, når byggeprojektet ingen dokumenter har. Detaljevisningens “Dokumenttype” viser `DokumentKategori`; den viser ikke filendelsen som dokumenttype. Vis årsagen, når et gemt dokument ikke kan analyseres, særligt grænsen på 15 sider eller den scannede klassifikation.

**Alternativer:** Egen UI-komponent eller API-kald direkte fra klienten ville bryde henholdsvis ADR-0005 og ADR-0007.

#### Filvælger

Upload bruger Blazors indbyggede `InputFile` i stedet for en Radzen-komponent, så filen sendes gennem Refit som alle andre API-kald. `RadzenUpload` sender filen uden om Refit, og `RadzenFileInput` indlæser hele filen som base64 i browseren, hvilket for en fil på 20 MB er ca. 27 MB i hukommelsen. Valget er en bevidst og afgrænset undtagelse fra ADR-0005; `InputFile` er en framework-komponent, ikke en egenudviklet komponent. Klienten kontrollerer filens størrelse, før filen åbnes, og streamer den til API'et med uploadgrænsen som øvre grænse.

#### Sider

Dokumentlisten og uploadformularen ligger på `/dokumenter`, og detaljevisningen er en selvstændig side `/dokumenter/{id}`. Detaljesiden skal senere rumme start af analyse, analysestatus og fund (US-2.5 og Epic 4) og bygges derfor som side fra start frem for som dialog. Sletning sker fra en knap på hver række i listen. Analysegrundlaget vises i denne change kun som besked ved upload; visning i liste og detaljer hører til US-2.5.

**Alternativer:** En dialog til detaljer ville være enklere nu, men skulle ombygges til en side, når analysen kommer.

#### Formatering

Klienten sættes fast til dansk (`da-DK`) ved opstart, og alle sprogdata indlæses, så formateringen ikke afhænger af browserens sprog. Datoer vises som `dd-MM-yyyy` uden klokkeslæt og omregnes fra UTC til lokal tid før visning. Filstørrelse vises med 1.024 som grundtal, svarende til uploadgrænsens definition. Kategoriernes danske visningsnavne, fx "Finansiering/Låneaftale", defineres ét sted i klienten, da visningstekst er brugerfladens ansvar.

#### Navigation

Klienten får en sidemenu i `MainLayout` med "Dashboard" og "Dokumenter", bygget med Radzens layout- og menukomponenter (ADR-0005). Menuen er nødvendig for at nå dokumentsiderne og hører derfor til denne change; en midlertidig løsning med links mellem siderne ville skulle fjernes igen, når menuen alligevel kom. Log ud flyttes fra Dashboard til bunden af menuen. Login og Opret konto bruger et separat layout uden menu, da brugeren ikke er logget ind. "Konto" fra den tidlige skitse udelades, indtil der findes en kontoside.

**Alternativer:** Links mellem siderne ville holde changen mindre, men give midlertidig kode. En separat change til navigation ville give en renere opdeling, men kræve en ekstra propose/apply-runde for en ændring, der er en forudsætning for denne changes brugerflade.

### Teststrategi

Brug unit tests til PdfPig-baseret sidetekstudtræk, sideantal og klassifikation ved grænserne 15/16 sider og 19/20 tegn pr. side. Brug integrationstests gennem `WebApplicationFactory` med SQLite i hukommelsen til upload, valideringsfejl, liste, sletning, kaskader og ejerskab. Generér hver test-PDF i selve testkoden med en lille testhjælper, både med udtrækbar tekst og uden udtrækbar tekst; tilføj ingen PDF-fixtures fra testsættet eller testfiler i projektet. Testprojektet får en reference til klienten, så formateringen af filstørrelse og kategoriernes visningsnavne kan dækkes af unit tests. Sider, dialoger og upload-flow verificeres manuelt i task 4.2, da der ikke er et komponenttestprojekt, og bUnit ikke indføres i denne change. Tidszoneomregning dækkes af den manuelle test, da resultatet afhænger af maskinens tidszone.

Testene må ikke kræve SQL Server eller LocalDB. Følg navngivningsreglerne med `US_…` for issue-kriterier og `ADR_0002_…`/`ADR_0008_…` for ADR-krav.

## Risks / Trade-offs

- [Grænsen på 20 tegn pr. side er ikke valideret mod et repræsentativt sæt virkelige scanninger] → Test med runtime-genererede tekstbaserede og billedbaserede PDF'er, og behandl tærsklen som en eksplicit startværdi, der kun ændres gennem en senere beslutning.
- [Gennemsnittet kan klassificere en PDF med både scannede og tekstbaserede sider som `Analyserbar`] → Registrér den kendte begrænsning fra ADR-0002; OCR eller blandet-side-detektion er ikke del af denne change.
- [PDF'er op til 20 MB bruger mærkbar hukommelse under upload og parsing] → Håndhæv serverens størrelsesgrænse før fuld indlæsning, og undgå at hente bytes i lister.
- [Klientstyrede dokument-id'er kan forsøges brugt mod en anden brugers data] → Filtrér alle databaseoperationer gennem byggeprojektets ejer og dæk afvisning med integrationstest.
- [Testene bruger genererede PDF'er uden tekst, ikke rigtige scanninger] → En PDF uden udtrækbar tekst er ikke det samme som et scannet billede. ADR-0002 kræver, at tærsklen også afprøves mod mindst ét rigtigt scannet dokument i testsættet; det sker i evalueringen af testsættet og under den manuelle test i task 4.2.
- [Integrationstests kører mod SQLite, produktionen mod SQL Server] → De to databaser understøtter ikke de samme forespørgsler; fx kan SQLite ikke sortere på `DateTimeOffset`. En forespørgsel, der består i testene, er derfor ikke garanteret at virke mod SQL Server, og omvendt. Afhjælpes delvist af den manuelle test mod SQL Server i task 4.2.

## Migration Plan

Tilføj og anvend EF Core-migrationen, før den nye dokumentfunktion tages i brug. Den eksisterende database indeholder ingen dokumentdata, så migreringen opretter tabeller og relationer uden datakonvertering. Ved rollback rulles applikationsversionen tilbage og migrationen fjernes; efter at dokumenter er gemt, skal rollback betragtes som destruktiv for disse nye data.
