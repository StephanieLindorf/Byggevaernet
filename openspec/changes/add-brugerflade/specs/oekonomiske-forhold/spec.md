# Spec Delta

## ADDED Requirements

### Requirement: Folde AI-forklaringen ud

Systemet SHALL vise et økonomisk forholds AI-forklaring foldet sammen, både på Dashboard og på dokumentdetaljesiden. Knappen "Vis AI-forklaring" SHALL folde forklaringen ud, så den vises med etiketten "AI-forklaring" adskilt fra citatet, og knappen "Skjul AI-forklaring" SHALL folde den sammen igen. Hvert fund SHALL foldes ud og sammen uafhængigt af de andre.

#### Scenario: US-5.2 kriterie 1 - Forklaringen vises ved klik

- **WHEN** et økonomisk forhold vises, og brugeren klikker på "Vis AI-forklaring"
- **THEN** vises forklaringen med etiketten "AI-forklaring", adskilt fra citatet

#### Scenario: Forklaringen foldes sammen igen

- **WHEN** forklaringen er foldet ud, og brugeren klikker på "Skjul AI-forklaring"
- **THEN** skjules forklaringen, og andre fund påvirkes ikke
