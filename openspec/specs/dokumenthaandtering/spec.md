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

Systemet SHALL lade brugeren permanent slette et dokument fra sit eget byggeprojekt efter bekræftelse. Efter en gennemført sletning SHALL systemet vise beskeden "Dokumentet "{navn}" er slettet." ved dokumentlisten og fjerne en tidligere upload-besked.

#### Scenario: US-2.3 kriterie 1 - Bekræftet sletning fjerner dokumentet

- **WHEN** brugeren vælger at slette et dokument og bekræfter handlingen
- **THEN** fjerner systemet dokumentet permanent fra dokumentlisten og lagringen, inklusive dets PDF-fil og sidetekst

#### Scenario: US-2.3 kriterie 2 - Annulleret sletning bevarer dokumentet

- **WHEN** brugeren vælger at slette et dokument, men annullerer i bekræftelsesdialogen
- **THEN** forbliver dokumentet uændret i dokumentlisten og lagringen

#### Scenario: Gennemført sletning bekræftes med besked

- **WHEN** brugeren bekræfter sletningen, og dokumentet slettes
- **THEN** viser systemet "Dokumentet "{navn}" er slettet." ved dokumentlisten,
  og en tidligere upload-besked fjernes

### Requirement: Se dokumentmetadata
Systemet SHALL vise dokumentets uploaddato, filstørrelse og dokumentkategori i detaljevisningen. Dokumenttype betyder her dokumentets `DokumentKategori`, ikke PDF'ens filtype.

#### Scenario: US-2.4 kriterie 1 - Detaljevisning viser metadata
- **WHEN** brugeren åbner et dokument fra dokumentlisten
- **THEN** viser systemet uploaddato, filstørrelse og dokumentkategori

### Requirement: Starte analyse af dokument

Systemet SHALL lade en logget ind bruger starte en analyse af et dokument i
eget byggeprojekt, når dokumentets analysegrundlag er `Analyserbar`. Der må
højst være én analyse pr. dokument, og en analyse med statusværdien `Afventer`
eller `IGang` kan ikke erstattes. Start af analyse skal returnere med det
samme, så brugeren kan fortsætte med at bruge systemet.

#### Scenario: US-2.5 kriterie 1 - Start viser status uden at blokere brugeren

- **WHEN** brugeren starter en analyse af et dokument, og analysen er sat i
  gang
- **THEN** viser dokumentdetaljesiden status "Afventer" eller "I gang", og
  brugeren kan fortsætte med at bruge systemet, mens analysen afvikles

#### Scenario: US-2.5 kriterie 7 - Aktiv analyse kan ikke startes igen

- **WHEN** dokumentets analyse har statusværdien `Afventer` eller `IGang`, og
  brugeren forsøger at starte en ny analyse
- **THEN** afviser systemet opstarten og bevarer den eksisterende analyse

#### Scenario: US-2.5 kriterie 8 - Ikke-analyserbart dokument kan ikke analyseres

- **WHEN** brugeren åbner et dokument med analysegrundlag `Scannet` eller
  `ForLang`
- **THEN** kan brugeren ikke starte en analyse, og dokumentdetaljesiden viser
  årsagen

#### Scenario: US-2.5 kriterie 9 - Bekræftelse før erstatning af færdig analyse

- **WHEN** dokumentet har en analyse med statusværdien `Faerdig`, og brugeren
  vælger at starte en ny analyse
- **THEN** viser systemet en bekræftelsesdialog med teksten "De eksisterende
  fund slettes."; annullering bevarer analysen og fundene uændrede, og
  bekræftelse sletter den gamle analyse og dens fund og starter en ny analyse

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
