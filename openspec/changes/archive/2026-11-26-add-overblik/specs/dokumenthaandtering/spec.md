# Spec Delta

## MODIFIED Requirements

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
