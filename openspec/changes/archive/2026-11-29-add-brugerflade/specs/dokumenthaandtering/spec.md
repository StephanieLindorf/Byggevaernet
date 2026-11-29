# Spec Delta

## MODIFIED Requirements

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
