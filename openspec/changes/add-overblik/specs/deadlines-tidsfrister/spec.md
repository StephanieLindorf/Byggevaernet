# Spec Delta

## ADDED Requirements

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
