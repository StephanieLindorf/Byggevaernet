# brugerstyring-adgang Specification

## Purpose
Giver husbyggere en privat konto, sikker adgang til egne data og ét automatisk oprettet byggeprojekt.

## Requirements

### Requirement: Oprette konto
Systemet SHALL lade en ny bruger oprette en konto med e-mail og adgangskode, validere indtastningen og automatisk logge brugeren ind efter en vellykket oprettelse.

#### Scenario: US-1.1 kriterie 1 - Ny konto oprettes og logger ind
- **WHEN** en ny bruger på forsiden indtaster e-mail, adgangskode og samme gentagne adgangskode og bekræfter
- **THEN** opretter systemet kontoen og logger brugeren automatisk ind

#### Scenario: US-1.1 kriterie 2 - Eksisterende e-mail afvises
- **WHEN** en bruger bekræfter oprettelse med en e-mail, der allerede findes
- **THEN** viser systemet en fejlbesked og opretter ingen ny konto

#### Scenario: US-1.1 kriterie 3 - Adgangskodekrav vises
- **WHEN** siden til oprettelse af konto vises
- **THEN** viser systemet ved adgangskodefeltet kravene om mindst 6 tegn, ét stort bogstav, ét lille bogstav, ét tal og ét specialtegn

#### Scenario: US-1.1 kriterie 4 - Ugyldig adgangskode afvises
- **WHEN** en bruger bekræfter oprettelse med en adgangskode, der ikke opfylder kravene
- **THEN** afviser systemet oprettelsen med en besked om de krav, der ikke er opfyldt

#### Scenario: US-1.1 kriterie 5 - Uens adgangskoder afvises
- **WHEN** en bruger bekræfter oprettelse med to adgangskoder, der ikke er ens
- **THEN** afviser systemet oprettelsen med en besked om, at adgangskoderne ikke er ens

#### Scenario: US-1.1 kriterie 6 - Adgangskode vises og skjules ved oprettelse
- **WHEN** en bruger klikker på vis/skjul efter at have indtastet en adgangskode ved oprettelse
- **THEN** viser systemet adgangskoden i klartekst, og et nyt klik skjuler den igen

### Requirement: Logge ind
Systemet SHALL lade en eksisterende bruger logge ind med e-mail og adgangskode, beskytte mod afsløring af om en konto findes og sende brugeren til dashboardet efter et vellykket login.

#### Scenario: US-1.2 kriterie 1 - Korrekt login åbner dashboardet
- **WHEN** en bruger med en eksisterende konto indtaster korrekt e-mail og adgangskode
- **THEN** logger systemet brugeren ind og sender brugeren til dashboardet

#### Scenario: US-1.2 kriterie 2 - Forkert adgangskode afvises
- **WHEN** en bruger forsøger at logge ind med forkert adgangskode
- **THEN** viser systemet en fejlbesked og logger ikke brugeren ind

#### Scenario: US-1.2 kriterie 3 - Ukendt e-mail giver generisk fejl
- **WHEN** en bruger forsøger at logge ind med en e-mail, der ikke findes
- **THEN** viser systemet den samme generiske fejlbesked som ved forkert adgangskode

#### Scenario: US-1.2 kriterie 4 - Adgangskode vises og skjules ved login
- **WHEN** en bruger klikker på vis/skjul efter at have indtastet en adgangskode ved login
- **THEN** viser systemet adgangskoden i klartekst, og et nyt klik skjuler den igen

### Requirement: Oprette byggeprojekt ved konto-oprettelse
Systemet SHALL ved vellykket oprettelse af en konto oprette præcis ét byggeprojekt, der er tilknyttet den nye bruger.

#### Scenario: US-1.3 kriterie 1 - Byggeprojekt oprettes med kontoen
- **WHEN** oprettelsen af en ny konto gennemføres
- **THEN** opretter systemet automatisk ét byggeprojekt tilknyttet brugerens konto

### Requirement: Logge ud og udløbe inaktive sessioner
Systemet SHALL afslutte en brugers session ved logout og kræve et nyt login, når brugeren har været inaktiv i 14 dage.

#### Scenario: US-1.4 kriterie 1 - Logout afslutter sessionen
- **WHEN** en logget ind bruger klikker på "Log ud"
- **THEN** afslutter systemet sessionen, så brugeren ikke længere kan tilgå sine data

#### Scenario: US-1.4 kriterie 2 - Inaktiv session kræver login
- **WHEN** en bruger, der ikke har anvendt systemet i 14 dage, forsøger at udføre en handling
- **THEN** sender systemet brugeren til login-siden og beder brugeren logge ind igen
