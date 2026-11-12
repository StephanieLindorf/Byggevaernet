# Design

## Kontekst

Se proposal.md for motivation og specs/dokumenthaandtering/spec.md for adfærdskravene. API'et gemmer i dag dokumenter og deres sider via `ByggevaernetDbContext`, eksponerer dokumenthandlinger gennem `DokumenterController` og `DokumentService` og afgrænser opslag til den indloggede brugers byggeprojekt. Detaljesiden indlæser dokumentmetadata én gang; der findes endnu ingen Analyse-model, status-endpoint eller polling. Integrationstests bruger `WebApplicationFactory` med en SQLite-forbindelse i hukommelsen og kører i miljøet `Testing`.

Designet følger ADR-0011 for køafvikling, gemte statusser, genoprettelse og polling. Det følger også ADR-0006: analysatoren kaldes gennem en grænseflade, og denne change indeholder hverken modelkald eller behandling af AI-output.

## Mål / Ikke-mål

**Mål:**

- Tilpasse analyseforløbet til projektets eksisterende API-, Shared DTO-, Blazor-, EF Core- og teststruktur.
- Bevare analysetilstanden, selvom køen ligger i hukommelsen, og gøre genoprettelsen deterministisk efter genstart.
- Gøre udviklings- og testimplementeringer af analysatoren udskiftelige uden at koble køen eller brugerfladen til analysens indre funktion.

**Ikke-mål:**

- Fastlægge modelprompt, modelsvar, fund eller behandling af fundenes datoer.
- Tilføje push-notifikationer, en ekstern køpakke eller en brugerfunktion til at fremprovokere fejl.

## Beslutninger

### Gem én analyse pr. dokument

Tilføj entiteten `Analyse` med en én-til-én-relation til `Dokument`, en unik dokumentfremmednøgle, oprettelsestidspunkt, statusværdi og en valgfri fejlbesked. Status repræsenteres af en delt enum, så API og klient bruger de samme domæneværdier; brugerfladen viser de danske tekster "Afventer", "I gang", "Færdig" og "Fejlet". Konfigurér kaskadesletning fra dokument til analyse, og tilføj en migration for den nye tabel og relation. En unik constraint håndhæver reglen om én analyse pr. dokument, også hvis to startrequests konkurrerer.

Når en analyse med statusværdien `Fejlet` eller `Faerdig` erstattes, slettes den gamle `Analyse`-record, og erstatningen oprettes i samme databasetransaktion. En annulleret bekræftelsesdialog kalder ikke startoperationen. Sletning af fund og deres datoer udskydes til `add-dokumentanalyse` som beskrevet i proposal.

### Adskil start/status-API fra baggrundsafvikling

Tilføj brugerbeskyttede start- og statusoperationer under den eksisterende dokument-API. Alle opslag skal filtreres på den indloggede brugers byggeprojekt, i overensstemmelse med `DokumentService`; et manglende dokument eller et dokument, der tilhører en anden bruger, findes ikke for kaldende bruger. Startoperationen kontrollerer analysegrundlag `Analyserbar` og aktive analyser, gemmer den nye analyse med statusværdien `Afventer`, lægger dens id i køen og returnerer straks `202 Accepted`. Statusoperationen returnerer kun den status og fejlbesked, som detaljesiden har brug for.

Klienten udvider den eksisterende detalje-API og bruger den nuværende rute `/dokumenter/{id}` til status, start og Radzen-bekræftelsesdialogen. Den henter status med få sekunders interval, kun mens statusværdien er `Afventer` eller `IGang`, og stopper ved `Faerdig` eller `Fejlet`. Svaret indeholder ingen funddata.

### Afvikl den indlæste kø og genopret den før trafik

Brug .NETs `Channel` som kø med én læser og en `BackgroundService` til sekventiel afvikling af id'er. Opret et nyt dependency-injection-scope for hver analyse, så EF Core-contexten ikke lever længere end den enkelte opgave eller deles mellem opgaver. Gem statusværdien `IGang`, før analysatoren kaldes, og gem derefter `Faerdig` ved succes eller `Fejlet` med en forståelig fejlbesked, hvis analysatoren fejler. Log aldrig dokumentindhold eller analyseoutput.

Ved API-opstart skal genoprettelsen gennemføres, før API'et begynder at modtage requests: opdatér først alle gemte analyser med statusværdien `IGang` til `Fejlet` med ADR-0011's præcise afbrudsbesked, og læg derefter alle analyser med statusværdien `Afventer` tilbage i køen sorteret efter oprettelsestidspunkt og med et stabilt id som tie-breaker. Først når dette er færdigt, må API'et acceptere nye startrequests. Dermed kan nye analyser ikke komme foran genoprettede ventende analyser. Databasen er sandhedskilden; kanalen planlægger kun arbejde for den aktuelle proces.

### Hold analysatoren udskiftelig og miljøafgrænset

Definér en analysatorgrænseflade, som baggrundstjenesten bruger. Registrér den simulerede implementering kun i `Development`; den venter kortvarigt og returnerer succes uden fund. `WebApplicationFactory` kører i `Testing`, så den simulerede analysator er ikke registreret dér; testopsætningen registrerer i stedet en fake, der kan gennemføre eller kaste en fejl. Det gør fejl- og livscyklustests uafhængige af ventetid og sprogmodel. Registrér hverken simuleringen i andre miljøer eller en brugerfladekontrol, der fremkalder fejl; `add-dokumentanalyse` leverer senere den rigtige implementering.

Der kræves ingen nye NuGet-pakker: `Channel`, `BackgroundService`, EF Core, Refit og Radzen indgår allerede i projektets teknologistak.

## Risici / afvejninger

- [Køen i hukommelsen går tabt ved procesgenstart] → Gem status før kølægning, og rekonstruér køen fra databaseposter med statusværdien `Afventer` ved opstart som krævet af ADR-0011.
- [To samtidige startrequests kan ellers oprette dublerede analyser] → Håndhæv unik dokumentfremmednøgle, og afvis en konflikt uden at erstatte en aktiv analyse.
- [Polling medfører gentagne API-kald, mens en analyse kører] → Poll kun det aktuelle dokument, og stop straks ved en terminal status.
- [Den simulerede analysator er ikke egnet uden for udvikling] → Begræns dens registrering til `Development`, og registrér en fake direkte i testopsætningen; næste AI-change skal levere en implementering til øvrige miljøer, før analyse aktiveres dér.

## Migrationsplan

1. Anvend den additive EF Core-migration, der opretter tabellen `Analyser` og den unikke én-til-én-relation; eksisterende dokumenter kræver ingen tilbagefyldning.
2. Udrul API og klient samlet, så detaljesiden kan bruge de nye operationer.
3. Ved rollback rulles først applikationen tilbage og derefter migrationen. Fjernelse af tabellen fjerner analysetilstande, men ændrer ikke dokumenter eller PDF-data.

## Åbne spørgsmål

Ingen.
