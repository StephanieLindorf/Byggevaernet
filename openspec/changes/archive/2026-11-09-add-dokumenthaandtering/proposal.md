# Proposal

## Why

Husbyggere mangler en sikker måde at samle, organisere og administrere deres byggedokumenter på. Changen leverer den deterministiske dokumenthåndtering, som er forudsætning for senere AI-analyse, uden selv at implementere AI-analyse.

## What Changes

- Gør det muligt at uploade PDF-dokumenter på højst 20 MB til brugerens byggeprojekt og afvise ugyldige filtyper og for store filer.
- Udtræk og gem sidetekst ved upload med PdfPig, fastlæg sidetal og analysegrundlag ved upload, og gem dokumenter over 15 sider og scannede dokumenter uden at starte analyse.
- Vis projektets dokumenter, herunder en tom liste, og lad brugeren slette et dokument efter bekræftelse.
- Vis uploaddato, filstørrelse og dokumentkategori i dokumentets detaljer.
- Lad brugeren vælge en kategori fra `DokumentKategori` ved upload; vælges ingen, gemmes `Andet`.

## Uden for scope

- US-3.1 kriterie 2 (ændring af kategori efter upload).
- US-3.2, US-3.3, US-2.5 og al AI-analyse, herunder oprettelse eller afvikling af analyser.
- US-1.6 (sletning af konto).
- OCR, PDF-download/-visning og ændring af andre dokumentmetadata.

## Capabilities

### New Capabilities

- `dokumenthaandtering`: Upload, liste, sletning, metadata og deterministisk behandling af dokument-PDF'er for US-2.1–US-2.4.
- `struktur-organisering`: Valg og lagring af `DokumentKategori` ved upload for US-3.1 kriterie 1 og 3.

### Modified Capabilities

Ingen.

## Impact

- API, EF Core-datamodel og migration, Shared DTO'er, Refit-klient og Blazor/Radzen-UI.
- PdfPig anvendes første gang til sidevis PDF-tekstudtræk. PDF-bytes og sidetekst gemmes i SQL Server efter ADR-0008.
- Integrationstests anvender SQLite i hukommelsen. Test-PDF'er genereres i testkode og læses ikke fra testsættet.
- Tærsklen for at klassificere et dokument som `Scannet` fastlægges i designet; analysens AI-del påvirkes ikke.
