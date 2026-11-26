# ai-tillid-overblik Specification

## Purpose
Giver husbyggere et samlet, forståeligt overblik over fund fra færdige
dokumentanalyser og minder dem om, at AI-resultater er et supplement til
professionel rådgivning.

## Requirements

### Requirement: Samlet dashboard-overblik over færdige analyser

Systemet SHALL tilbyde et beskyttet endpoint, som returnerer et objekt med
antallet af brugerens dokumenter med en færdig analyse samt lister over
frister og økonomiske forhold fra disse analyser. Endpointet SHALL kun medtage
den indloggede brugers dokumenter og analyser med status `Faerdig`, og hvert
fund SHALL indeholde dokumentnavn, sidetal, citat og verificeringsstatus.
Eksisterende endpoints og DTO'er SHALL ikke ændres.

#### Scenario: US-11.2 kriterie 1 - Alle fund vises samlet

- **WHEN** brugeren åbner Dashboard, og et eller flere af brugerens dokumenter
  har en færdig analyse
- **THEN** viser systemet frister og økonomiske forhold fra alle disse
  dokumenter på samme side

#### Scenario: US-11.2 kriterie 2 - Fund viser dokument og verificering

- **WHEN** et fund vises på Dashboard
- **THEN** fremgår dokumentets navn, fundets sidetal og citat samt om citatet
  er verificeret

#### Scenario: US-11.2 - Endpointet isolerer brugerens færdige analyser

- **WHEN** endpointet kaldes af en indlogget bruger
- **THEN** returnerer det kun fund fra brugerens egne dokumenter med status
  `Faerdig`, og returnerer ikke fund fra andre brugere eller analyser med en
  anden status

#### Scenario: US-11.2 - Ingen færdige analyser giver nul og tomme lister

- **WHEN** brugeren ikke har et dokument med en færdig analyse
- **THEN** returnerer endpointet antal `0` samt tomme lister for frister og
  økonomiske forhold

### Requirement: Filtrere og vise tomme dashboard-sektioner

Dashboardet SHALL have et fundtypefilter med valgene "Alle", "Frister" og
"Økonomi", hvor "Alle" er valgt som standard. Filtreringen SHALL ske i
klienten uden filterparameter på endpointet, og "Frister" SHALL omfatte både
frister med dato og frister i sektionen "Uden dato". Dashboardet SHALL vise
en samlet tom-tilstand kun når antallet af dokumenter med færdig analyse er
nul. Når der findes færdige analyser, SHALL hver tom sektion vise sin egen
besked: "Der er ingen frister i de analyserede dokumenter." eller "Der er
ingen økonomiske forhold i de analyserede dokumenter."

#### Scenario: US-11.2 kriterie 3 - Filter viser kun valgt fundtype

- **WHEN** brugeren vælger "Frister" eller "Økonomi" i filteret
- **THEN** viser Dashboardet kun fund af den valgte type

#### Scenario: US-11.2 kriterie 1 og 3 - Alle er valgt som standard

- **WHEN** brugeren åbner Dashboard
- **THEN** er filtervalget "Alle" valgt, og både frister og økonomiske forhold
  vises

#### Scenario: US-11.2 kriterie 4 - Ingen analyser viser tom-tilstand

- **WHEN** brugeren ikke har dokumenter med en færdig analyse
- **THEN** viser Dashboardet en tom-tilstand med besked om at uploade og
  analysere et dokument

#### Scenario: US-11.2 kriterie 4 (præcisering) - Analyserede dokumenter uden frister viser sektionsbesked

- **WHEN** brugeren har mindst ét dokument med en færdig analyse, men ingen
  frister
- **THEN** viser Dashboardet "Der er ingen frister i de analyserede
  dokumenter." og ikke den samlede tom-tilstand

#### Scenario: US-11.2 kriterie 4 (præcisering) - Analyserede dokumenter uden økonomiske forhold viser sektionsbesked

- **WHEN** brugeren har mindst ét dokument med en færdig analyse, men ingen
  økonomiske forhold
- **THEN** viser Dashboardet "Der er ingen økonomiske forhold i de analyserede
  dokumenter." og ikke den samlede tom-tilstand

### Requirement: Vise disclaimer om AI som supplement

Når brugeren åbner et dokument, hvis analyse er færdig, SHALL systemet vise en
tydelig disclaimer om, at værktøjet er et supplement til, ikke en erstatning
for, professionel rådgivning. Disclaimeren SHALL kunne lukkes, men en lukket
disclaimer SHALL ikke gemmes som permanent accept; den skal vises igen efter
genindlæsning eller i en ny fane/session. Disclaimeren SHALL ikke vises på
Dashboard.

#### Scenario: US-11.1 kriterie 1 - Disclaimer vises på analyseret dokument

- **WHEN** brugeren tilgår et dokument med en færdig analyse for første gang
- **THEN** vises disclaimeren tydeligt på dokumentdetaljesiden

#### Scenario: US-11.1 kriterie 2 - Lukket disclaimer vises igen

- **WHEN** brugeren har lukket disclaimeren og genindlæser siden eller åbner en
  ny session
- **THEN** vises disclaimeren igen
