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
