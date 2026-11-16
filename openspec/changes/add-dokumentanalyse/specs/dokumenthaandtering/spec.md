# Spec Delta

## MODIFIED Requirements

### Requirement: Starte analyse af dokument
Systemet SHALL lade en logget ind bruger starte en analyse af et dokument i eget byggeprojekt, når dokumentets analysegrundlag er `Analyserbar`. Der må højst være én analyse pr. dokument, og en analyse med statusværdien `Afventer` eller `IGang` kan ikke erstattes. Start af analyse skal returnere med det samme, så brugeren kan fortsætte med at bruge systemet.

#### Scenario: US-2.5 kriterie 1 - Start viser status uden at blokere brugeren
- **WHEN** brugeren starter en analyse af et dokument, og analysen er sat i gang
- **THEN** viser dokumentdetaljesiden status "Afventer" eller "I gang", og brugeren kan fortsætte med at bruge systemet, mens analysen afvikles

#### Scenario: US-2.5 kriterie 7 - Aktiv analyse kan ikke startes igen
- **WHEN** dokumentets analyse har statusværdien `Afventer` eller `IGang`, og brugeren forsøger at starte en ny analyse
- **THEN** afviser systemet opstarten og bevarer den eksisterende analyse

#### Scenario: US-2.5 kriterie 8 - Ikke-analyserbart dokument kan ikke analyseres
- **WHEN** brugeren åbner et dokument med analysegrundlag `Scannet` eller `ForLang`
- **THEN** kan brugeren ikke starte en analyse, og dokumentdetaljesiden viser årsagen

#### Scenario: US-2.5 kriterie 9 - Bekræftelse før erstatning af færdig analyse
- **WHEN** dokumentet har en analyse med statusværdien `Faerdig`, og brugeren vælger at starte en ny analyse
- **THEN** viser systemet en bekræftelsesdialog med teksten "De eksisterende fund og de datoer, du har angivet for dem, slettes."; annullering bevarer analysen og fundene uændrede, og bekræftelse sletter den gamle analyse og dens fund og starter en ny analyse

### Requirement: Følge analysestatus og starte igen efter fejl
Systemet SHALL vise analysens status på dokumentdetaljesiden og hente status med få sekunders interval, indtil statusværdien er `Faerdig` eller `Fejlet`. Når en analyse fejler af en årsag, der ikke vedrører sprogmodellen, skal systemet gemme en forståelig fejlbesked, vise den til brugeren og lade brugeren starte analysen igen. Fejl fra sprogmodellen SHALL vises med den faste besked "Analysen kunne ikke gennemføres. Start den igen." uden delvise fund. Et dokument, der estimeres til at overskride kontekstvinduet, SHALL vises med beskeden "Dokumentet indeholder for meget tekst til at kunne analyseres."

#### Scenario: US-2.5 kriterie 3 - Generel analysefejl kan forsøges igen
- **WHEN** en analyse fejler af en årsag, der ikke vedrører sprogmodellen
- **THEN** ændrer systemet statusværdien til `Fejlet`, som vises på dokumentdetaljesiden som "Fejlet", gemmer og viser en forståelig fejlbesked, og lader brugeren starte analysen igen, så en ny analyse erstatter den fejlede analyse uden bekræftelsesdialog

#### Scenario: US-2.5 kriterie 3 - Fejl fra sprogmodellen kan forsøges igen
- **WHEN** sprogmodelkaldet får timeout, sprogmodellen er utilgængelig, eller svaret har et ugyldigt format
- **THEN** ændrer systemet statusværdien til `Fejlet`, viser den faste besked "Analysen kunne ikke gennemføres. Start den igen.", viser ingen delvise fund og lader brugeren starte analysen igen uden bekræftelsesdialog

#### Scenario: US-2.5 kriterie 3 - Dokumentet overskrider kontekstvinduet
- **WHEN** dokumentets estimerede længde overskrider det konfigurerede kontekstvindue
- **THEN** ændrer systemet statusværdien til `Fejlet`, viser beskeden "Dokumentet indeholder for meget tekst til at kunne analyseres." og kalder ikke Ollama

#### Scenario: US-2.5 kriterie 3 - Ét ugyldigt fund gør hele svaret ugyldigt
- **WHEN** sprogmodellens svar ikke overholder skemaet, herunder når blot ét fund er ugyldigt, en relativ frist mangler en hændelse, eller en relativ frist kun har `antal` eller kun `enhed`
- **THEN** fejler hele analysen med status `Fejlet` og den faste besked "Analysen kunne ikke gennemføres. Start den igen.", og systemet gemmer ingen delvise fund

#### Scenario: US-2.5 kriterie 4 - Nedlukning under analyse bevarer status
- **WHEN** API'et lukkes ned, mens analysatoren arbejder, og nedlukningens cancellation token annulleres
- **THEN** efterlader systemet analysen med status `IGang`, så genoprettelsen ved næste opstart kan markere den som afbrudt

## ADDED Requirements

### Requirement: Fuldføre og vise dokumentanalyse
Systemet SHALL ændre analysens status til `Faerdig` og gøre fundene tilgængelige samlet, når analysen er gennemført. Brugeren SHALL se de fundne frister og økonomiske forhold uden at genindlæse siden. En fejl eller annullering SHALL ikke efterlade delvise fund.

#### Scenario: US-2.5 kriterie 2 - Færdig analyse viser fund uden genindlæsning
- **WHEN** en analyse er gennemført
- **THEN** skifter status til "Færdig", og fundene vises uden at brugeren skal genindlæse siden

#### Scenario: US-2.5 kriterie 3 - Analysen gemmes samlet
- **WHEN** analysatoren har returneret alle fund, og alle citater har fået en verifikationsstatus
- **THEN** gemmer systemet fundene og status `Faerdig` samlet, så brugeren aldrig kan se delvise fund

#### Scenario: US-2.5 kriterie 3 - Fejl eller annullering gemmer ingen delvise fund
- **WHEN** analysen fejler eller annulleres af en anden årsag end API-nedlukning, før alle fund kan gemmes
- **THEN** gemmer systemet ingen delvise fund, sætter analysen til `Fejlet` og markerer den ikke `Faerdig`

### Requirement: Kildehenvisninger verificeres på dokumentsider
Systemet SHALL kontrollere hvert AI-funds ordrette citat mod teksten på den angivne side og markere fundet som verificeret eller ikke verificeret. En ikke-verificeret kildehenvisning SHALL fortsat være synlig for brugeren med en advarsel.

#### Scenario: ADR-0004 - Citat findes på angiven side
- **WHEN** et funds ordrette citat findes på den angivne dokumentside
- **THEN** markerer systemet fundet som verificeret

#### Scenario: ADR-0004 - Citat findes ikke på angiven side
- **WHEN** et funds ordrette citat ikke findes på den angivne dokumentside
- **THEN** markerer systemet fundet som ikke verificeret og informerer brugeren om, at kildehenvisningen ikke kunne bekræftes

#### Scenario: ADR-0004 - Citat med forskelle i tekstudtræk verificeres
- **WHEN** et funds citat kun afviger fra teksten på den angivne side i whitespace, linjeskift eller orddeling
- **THEN** verificerer systemet citatet efter normalisering

#### Scenario: ADR-0004 - Fund henviser til en side, der ikke findes
- **WHEN** et fund angiver et sidetal, der ikke findes i dokumentet
- **THEN** gemmer systemet fundet som ikke verificeret uden at fejle analysen
