# oekonomiske-forhold Specification

## Purpose
Gør det muligt for husbyggere at finde og kontrollere økonomiske forhold og potentielle ekstraudgifter i deres byggedokumenter.

## Requirements

### Requirement: Identificere og vise økonomiske forhold fra dokumentanalyse
Systemet SHALL vise hvert økonomisk forhold, sprogmodellen returnerer for et analyseret dokument, som et separat fund med beskrivelse, AI-forklaring og kildehenvisning. Systemprompten SHALL bede om en forklaring af konsekvensen for husbyggeren frem for en gentagelse af beløbet. Forklaringen gemmes og vises med etiketten "AI-forklaring", adskilt fra citatet. Et fund SHALL indeholde sidetal og ordret citat.

#### Scenario: US-5.1 kriterie 1 - Returnerede økonomiske forhold vises med kildehenvisning
- **WHEN** sprogmodellen returnerer et økonomisk forhold, og analysen gennemføres
- **THEN** viser systemet forholdet som et fund med sidetal, ordret citat og en separat forklaring med etiketten "AI-forklaring"

#### Scenario: US-5.1 kriterie 2 - Flere returnerede økonomiske forhold vises hver for sig
- **WHEN** sprogmodellen returnerer flere økonomiske forhold, og analysen gennemføres
- **THEN** viser systemet hvert forhold som et separat fund og samler dem ikke i én tekstblok

#### Scenario: US-5.1 kriterie 3 - Sprogmodellen returnerer ingen økonomiske forhold
- **WHEN** sprogmodellen returnerer ingen økonomiske forhold, og analysen gennemføres
- **THEN** viser systemet en tydelig besked om, at ingen økonomiske forhold blev fundet

#### Scenario: US-5.1 kriterie 4 - Citatet for et økonomisk fund kan ikke verificeres
- **WHEN** et økonomisk funds citat ikke findes på den angivne side
- **THEN** viser systemet fundet som ikke verificeret og gør brugeren opmærksom på, at kildehenvisningen ikke kunne bekræftes

### Requirement: Folde AI-forklaringen ud

Systemet SHALL vise et økonomisk forholds AI-forklaring foldet sammen, både på Dashboard og på dokumentdetaljesiden. Knappen "Vis AI-forklaring" SHALL folde forklaringen ud, så den vises med etiketten "AI-forklaring" adskilt fra citatet, og knappen "Skjul AI-forklaring" SHALL folde den sammen igen. Hvert fund SHALL foldes ud og sammen uafhængigt af de andre.

#### Scenario: US-5.2 kriterie 1 - Forklaringen vises ved klik

- **WHEN** et økonomisk forhold vises, og brugeren klikker på "Vis AI-forklaring"
- **THEN** vises forklaringen med etiketten "AI-forklaring", adskilt fra citatet

#### Scenario: Forklaringen foldes sammen igen

- **WHEN** forklaringen er foldet ud, og brugeren klikker på "Skjul AI-forklaring"
- **THEN** skjules forklaringen, og andre fund påvirkes ikke
