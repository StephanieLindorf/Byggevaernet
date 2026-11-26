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

### Requirement: Aflæse og beregne status for frister deterministisk

Systemet SHALL aflæse en absolut frists dato ved visning fra dens citat uden
at gemme datoen. En dato SHALL kun aflæses, når citatet indeholder præcis én
gyldig dato i et af formaterne "d. måned åååå", "d/m-åååå",
"dd-mm-åååå" eller "dd.mm.åååå". Danske månedsnavne skal være fuldt
udskrevet; stort eller lille begyndelsesbogstav, ordet "den" og en ugedag
foran må ignoreres. Ugenumre, datoer uden år, ugyldige datoer, forkortede
månedsnavne og nul eller flere end én genkendt dato SHALL give årsagen
"Datoen kunne ikke aflæses".

Relative frister SHALL aldrig aflæses som datoer. For enheden `Arbejdsdage`
skal årsagen være "Regnes i arbejdsdage", for `Hverdage` "Regnes i hverdage"
(præcisering af US-4.2 kriterie 4) og ellers "Afhænger af en hændelse". En
frist med en aflæst dato SHALL have status "Overskredet", når datoen er før
dags dato, "Fremhævet", når datoen er fra dags dato til og med 14 dage
senere, og ellers "Kommende". Dags dato SHALL bestemmes i tidszonen
Europe/Copenhagen. Frister uden dato SHALL sorteres efter dokumentnavn og
side. Ikke-verificerede frister SHALL vises med advarsel både i tidslinjen og
i sektionen "Uden dato" (ADR-0004).

#### Scenario: US-4.2 kriterie 1 - Frister med dato vises kronologisk

- **WHEN** en eller flere frister har en aflæst dato
- **THEN** vises de samlet i en tidslinje sorteret efter dato, derefter
  dokumentnavn og side

#### Scenario: US-4.2 kriterie 2 - Frist inden for 14 dage fremhæves

- **WHEN** en frists dato er fra dags dato til og med 14 dage senere
- **THEN** fremhæves fristen visuelt

#### Scenario: US-4.2 kriterie 3 - Overskredne frister adskilles

- **WHEN** en frists dato er før dags dato
- **THEN** vises fristen som overskredet og adskilt fra kommende frister

#### Scenario: US-4.2 kriterie 4 - Frist uden dato vises med årsag

- **WHEN** en frist ikke har en aflæselig dato
- **THEN** vises den i sektionen "Uden dato" med citat og den relevante årsag
  og ikke i tidslinjen
