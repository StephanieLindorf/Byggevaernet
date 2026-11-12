# dokumenthaandtering Specification

## Purpose
Giver husbyggere sikker og pålidelig håndtering af byggedokumenter i deres byggeprojekt, fra upload til visning og permanent sletning.

## Requirements

### Requirement: Uploade og gemme PDF-dokument
Systemet SHALL lade en logget ind bruger uploade en PDF til sit byggeprojekt, udtrække sidetekst og gemme dokumentets fil, metadata og sider. Uploads må højst være 20 MB. PDF'er med mere end 15 sider og PDF'er, der klassificeres som scannede, gemmes, men er ikke analyserbare. Denne capability udfører ikke AI-analyse.

#### Scenario: US-2.1 kriterie 1 - Gyldig PDF uploades
- **WHEN** brugeren uploader en gyldig PDF-fil på højst 20 MB til sit byggeprojekt
- **THEN** gemmer systemet PDF-filen og viser dokumentet i projektets dokumentliste

#### Scenario: US-2.1 kriterie 2 - Fil der ikke er PDF afvises
- **WHEN** brugeren forsøger at uploade en fil, der ikke er en gyldig PDF
- **THEN** afviser systemet filen og viser en tydelig fejlbesked

#### Scenario: US-2.1 kriterie 3 - Fil over uploadgrænsen afvises
- **WHEN** brugeren forsøger at uploade en fil, der er større end 20 MB
- **THEN** afviser systemet uploadet og oplyser, at grænsen er 20 MB

#### Scenario: US-2.1 kriterie 4 - PDF over sidegrænsen gemmes som ForLang
- **WHEN** brugeren uploader en PDF med mere end 15 sider
- **THEN** gemmer systemet og viser dokumentet, sætter analysegrundlaget til `ForLang` og oplyser, at grænsen er 15 sider

#### Scenario: ADR-0002 - Scannet PDF gemmes som ikke analyserbar
- **WHEN** brugeren uploader en PDF på højst 15 sider, hvis gennemsnitlige antal udtrukne tegn uden blanktegn er under 20 pr. side
- **THEN** gemmer systemet dokumentet med analysegrundlaget `Scannet`, informerer brugeren om årsagen og starter ingen AI-analyse

### Requirement: Se dokumentliste
Systemet SHALL vise brugeren dokumenterne, der er knyttet til brugerens eget byggeprojekt, uden at indlæse PDF-filernes indhold.

#### Scenario: US-2.2 kriterie 1 - Liste viser uploadede dokumenter
- **WHEN** brugeren åbner sit byggeprojekt, som har et eller flere dokumenter
- **THEN** viser systemet alle dokumenter, der er knyttet til brugerens byggeprojekt

#### Scenario: US-2.2 kriterie 2 - Liste er tom uden dokumenter
- **WHEN** brugeren åbner sit byggeprojekt, som endnu ikke har dokumenter
- **THEN** viser systemet en tom dokumentliste

### Requirement: Slette dokument
Systemet SHALL lade brugeren permanent slette et dokument fra sit eget byggeprojekt efter bekræftelse.

#### Scenario: US-2.3 kriterie 1 - Bekræftet sletning fjerner dokumentet
- **WHEN** brugeren vælger at slette et dokument og bekræfter handlingen
- **THEN** fjerner systemet dokumentet permanent fra dokumentlisten og lagringen, inklusive dets PDF-fil og sidetekst

#### Scenario: US-2.3 kriterie 2 - Annulleret sletning bevarer dokumentet
- **WHEN** brugeren vælger at slette et dokument, men annullerer i bekræftelsesdialogen
- **THEN** forbliver dokumentet uændret i dokumentlisten og lagringen

### Requirement: Se dokumentmetadata
Systemet SHALL vise dokumentets uploaddato, filstørrelse og dokumentkategori i detaljevisningen. Dokumenttype betyder her dokumentets `DokumentKategori`, ikke PDF'ens filtype.

#### Scenario: US-2.4 kriterie 1 - Detaljevisning viser metadata
- **WHEN** brugeren åbner et dokument fra dokumentlisten
- **THEN** viser systemet uploaddato, filstørrelse og dokumentkategori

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
