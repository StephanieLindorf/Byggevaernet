# struktur-organisering Specification

## Purpose
Gør det muligt at organisere byggedokumenter med de faste kategorier, som domænemodellen definerer, allerede når dokumentet uploades.

## Requirements

### Requirement: Vælge dokumentkategori ved upload
Systemet SHALL lade brugeren vælge en `DokumentKategori` ved upload og gemme den valgte kategori sammen med dokumentet. Kategorierne SHALL være `Tilbud`, `Kontrakt`, `Tegninger`, `Tidsplan`, `Byggetilladelse`, `Finansiering/Låneaftale` og `Andet`.

#### Scenario: US-3.1 kriterie 1 - Valgt kategori gemmes ved upload
- **WHEN** brugeren uploader et nyt dokument og vælger en kategori fra den faste liste
- **THEN** gemmer systemet den valgte kategori sammen med dokumentet

#### Scenario: US-3.1 kriterie 3 - Andet gemmes, når ingen kategori vælges
- **WHEN** brugeren uploader et nyt dokument uden at vælge en kategori
- **THEN** gemmer systemet dokumentet med kategorien `Andet`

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

### Requirement: Opdatere dokumentnavn og kategori

Systemet SHALL lade en logget ind bruger opdatere navn og
`DokumentKategori` for et dokument i brugerens eget byggeprojekt via én
opdatering. Navnet SHALL være et frit visningsnavn uden krav om ".pdf", og
mellemrum før og efter navnet SHALL fjernes, før navnet gemmes. Et tomt navn
eller et navn med kun mellemrum SHALL afvises med "Navnet må ikke være tomt.",
og et navn over 255 tegn SHALL afvises med "Navnet må højst være 255 tegn.".
Ens navne SHALL være tilladt. En kategori, der ikke findes i `DokumentKategori`,
SHALL afvises med "Den valgte dokumentkategori er ugyldig.". En opdatering af et
dokument, der ikke findes eller tilhører en anden bruger, SHALL svare med 404.

#### Scenario: US-3.1 kriterie 2 - Kategori kan ændres

- **WHEN** brugeren ændrer kategorien på et dokument til en anden kategori og
  gemmer
- **THEN** opdaterer systemet kategorien og overskriver den gamle værdi

#### Scenario: Navn og kategori gemmes samlet

- **WHEN** brugeren gemmer et gyldigt navn og en kategori for et dokument i
  eget byggeprojekt
- **THEN** gemmer systemet begge værdier og returnerer det opdaterede dokument

#### Scenario: Mellemrum omkring navnet fjernes

- **WHEN** brugeren gemmer et navn med mellemrum før eller efter navnet
- **THEN** gemmer systemet navnet uden de indledende og afsluttende mellemrum

#### Scenario: US-3.3 kriterie 2 - Tomt navn afvises

- **WHEN** brugeren forsøger at gemme et tomt navn eller et navn med kun
  mellemrum
- **THEN** afviser systemet ændringen og viser "Navnet må ikke være tomt."

#### Scenario: Navn over 255 tegn afvises

- **WHEN** brugeren forsøger at gemme et navn på mere end 255 tegn
- **THEN** afviser systemet ændringen og viser "Navnet må højst være 255 tegn."

#### Scenario: Ugyldig kategori afvises

- **WHEN** brugeren forsøger at gemme en kategori, der ikke findes i
  `DokumentKategori`
- **THEN** afviser systemet ændringen og viser "Den valgte dokumentkategori er
  ugyldig."

#### Scenario: Andre brugeres dokumenter kan ikke opdateres

- **WHEN** en bruger forsøger at opdatere et dokument, der ikke findes eller
  tilhører en anden bruger
- **THEN** svarer systemet med 404, og dokumentet ændres ikke

### Requirement: Vise opdateret dokumentnavn

Systemet SHALL vise det gemte dokumentnavn overalt, hvor dokumentets navn
vises, herunder dokumentlisten, dokumentdetaljesiden og overblikket.
Redigering SHALL startes med knappen "Redigér" i dokumentlisten og ske i en
dialog med overskriften
"Redigér dokument", felterne "Navn" og "Dokumenttype" samt knapperne "Gem" og
"Annuller". Felterne SHALL være udfyldt med dokumentets nuværende værdier.
Ved succes SHALL dialogen lukkes, rækken opdateres med svaret uden at hente
dokumentlisten igen, og systemet SHALL ikke vise en succesbesked. Ved en
valideringsfejl SHALL dialogen blive stående og vise API'ets besked. Ved andre
fejl SHALL systemet vise "Dokumentet kunne ikke gemmes. Prøv igen.".

#### Scenario: US-3.3 kriterie 1 - Nyt navn vises overalt

- **WHEN** brugeren omdøber et dokument til et beskrivende navn
- **THEN** viser systemet det nye navn i dokumentlisten, på
  dokumentdetaljesiden og i overblikket

#### Scenario: Redigeringsdialog viser og gemmer dokumentmetadata

- **WHEN** brugeren åbner redigering af et dokument fra dokumentlisten og
  bekræfter et gyldigt navn og en kategori
- **THEN** viser systemet de aktuelle værdier i dialogen, gemmer ændringen,
  lukker dialogen og opdaterer rækken med det gemte dokument uden at hente
  listen igen
