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
