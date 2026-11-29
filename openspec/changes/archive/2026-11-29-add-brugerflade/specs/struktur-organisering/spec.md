# Spec Delta

## MODIFIED Requirements

### Requirement: Filtrere dokumentliste efter dokumenttype

Systemet SHALL lade brugeren filtrere dokumentlisten på `DokumentKategori`
med valgene "Alle dokumenter", `Tilbud`, `Kontrakt`, `Tegninger`, `Tidsplan`,
`Byggetilladelse`, `Finansiering/Låneaftale` og `Andet`. Standardvalget SHALL
være "Alle dokumenter". Filteret SHALL kun vises, når brugeren har mindst ét
dokument, og filtreringen SHALL ske uden at ændre dokumentliste-endpointet.
Bliver dokumentlisten tom, SHALL filteret nulstilles til "Alle dokumenter".

#### Scenario: US-3.2 kriterie 1 - Viser kun valgt dokumenttype

- **WHEN** brugeren vælger en dokumenttype i filteret
- **THEN** viser systemet kun dokumenter med den valgte type

#### Scenario: US-3.2 kriterie 2 - Alle dokumenter nulstiller filteret

- **WHEN** brugeren vælger "Alle dokumenter"
- **THEN** nulstiller systemet filteret, og alle dokumenter vises igen

#### Scenario: US-3.2 kriterie 3 - Ingen dokumenter matcher filteret

- **WHEN** brugeren vælger en dokumenttype, som ingen af brugerens dokumenter
  har
- **THEN** viser systemet "Ingen dokumenter matcher den valgte dokumenttype."

#### Scenario: Filteret nulstilles, når dokumentlisten bliver tom

- **WHEN** brugeren sletter sit sidste dokument, mens en anden dokumenttype end
  "Alle dokumenter" er valgt
- **THEN** sættes filteret til "Alle dokumenter", så et nyt dokument vises i
  listen uanset dokumenttype
