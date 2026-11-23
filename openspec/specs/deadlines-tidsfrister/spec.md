# deadlines-tidsfrister Specification

## Purpose
Gør det muligt for husbyggere at finde og kontrollere absolutte og relative frister i deres byggedokumenter uden at lade sprogmodellen beregne datoer.

## Requirements

### Requirement: Identificere og vise frister fra dokumentanalyse
Systemet SHALL vise de frister, sprogmodellen returnerer for et analyseret dokument, som separate fund med beskrivelse og kildehenvisning. Et fund SHALL indeholde fristtype, side og ordret citat. Et relativt fund SHALL altid indeholde den udløsende hændelse. Antal og enhed er valgfrie, men angives enten begge eller ingen af dem. Fristen SHALL ikke have et datofelt i AI-resultatet.

#### Scenario: US-4.1 kriterie 1 - Returnerede frister vises som en liste
- **WHEN** sprogmodellen returnerer en eller flere frister, og analysen gennemføres
- **THEN** viser systemet de returnerede frister som separate fund

#### Scenario: US-4.1 kriterie 2 - Sprogmodellen returnerer ingen frister
- **WHEN** sprogmodellen returnerer ingen frister, og analysen gennemføres
- **THEN** viser systemet en tydelig besked om, at ingen frister blev fundet

#### Scenario: US-4.1 kriterie 3 - Returneret frist viser kildehenvisning
- **WHEN** sprogmodellen returnerer en frist, og analysen gennemføres
- **THEN** viser systemet fristens sidetal og ordrette citat fra dokumentet

#### Scenario: US-4.1 kriterie 4 - Returneret relativ frist vises uden gættet dato
- **WHEN** sprogmodellen returnerer en relativ frist med en udløsende hændelse, og analysen gennemføres
- **THEN** viser systemet fristen som relativ med hændelsen og eventuelt returneret antal og enhed, og viser ingen gættet dato

#### Scenario: US-4.1 kriterie 5 - Citatet kan ikke verificeres
- **WHEN** et fristfunds citat ikke findes på den angivne side
- **THEN** viser systemet fundet som ikke verificeret og gør brugeren opmærksom på, at kildehenvisningen ikke kunne bekræftes
