# Spec Delta

## ADDED Requirements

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
- **THEN** viser systemet en bekræftelsesdialog, som oplyser at den eksisterende analyse erstattes; annullering bevarer den eksisterende analyse uændret, og bekræftelse fjerner den gamle analyse og starter en ny

### Requirement: Afvikle analyser i rækkefølge og gendanne køen
Systemet SHALL afvikle analyser én ad gangen i den rækkefølge, de blev oprettet. Nye analyser sættes i statusværdien `Afventer`, indtil de kan afvikles. Ved opstart efter genstart skal afventende analyser lægges tilbage i køen i oprettelsesrækkefølge, mens analyser, der var `IGang`, markeres `Fejlet` med beskeden `Analysen blev afbrudt. Start den igen.` (ADR-0011).

#### Scenario: US-2.5 kriterie 5 - Analyse venter på den igangværende analyse
- **WHEN** en analyse afvikles, og brugeren starter en analyse af et andet dokument
- **THEN** har den nye analyse statusværdien `Afventer`, som vises på dokumentdetaljesiden som "Afventer", indtil den foregående analyse er afsluttet

#### Scenario: US-2.5 kriterie 6 - Ventende analyser gendannes efter API-genstart
- **WHEN** API'et genstartes, mens en eller flere analyser har statusværdien `Afventer`
- **THEN** lægger systemet analyserne tilbage i køen i den rækkefølge, de blev startet, og afvikler dem uden at brugeren skal starte dem igen

#### Scenario: US-2.5 kriterie 4 - Igangværende analyse markeres fejlet efter API-genstart
- **WHEN** API'et genstartes, mens en analyse har statusværdien `IGang`
- **THEN** ændrer systemet analysens statusværdi til `Fejlet`, som vises på dokumentdetaljesiden som "Fejlet", og gemmer beskeden `Analysen blev afbrudt. Start den igen.`

### Requirement: Følge analysestatus og starte igen efter fejl
Systemet SHALL vise analysens status på dokumentdetaljesiden og hente status med få sekunders interval, indtil statusværdien er `Faerdig` eller `Fejlet`. Når en analyse fejler af en årsag, der ikke vedrører sprogmodellen, skal systemet gemme en forståelig fejlbesked, vise den til brugeren og lade brugeren starte analysen igen.

#### Scenario: US-2.5 kriterie 3 - Generel analysefejl kan forsøges igen
- **WHEN** en analyse fejler af en årsag, der ikke vedrører sprogmodellen
- **THEN** ændrer systemet statusværdien til `Fejlet`, som vises på dokumentdetaljesiden som "Fejlet", gemmer og viser en forståelig fejlbesked, og lader brugeren starte analysen igen, så en ny analyse erstatter den fejlede analyse uden bekræftelsesdialog
