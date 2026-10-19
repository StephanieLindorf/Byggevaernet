# ADR-0008: Lagring af PDF-filer i SQL Server

**Status:** Vedtaget. ER-diagrammet er forældet; den gældende datamodel står i docs/domaenemodel.md.
**Dato:** 2026-09-28
**Relaterede user stories:** US-1.6, US-2.1, US-2.2, US-2.3, US-2.5
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Uploadede PDF-dokumenter skal opbevares, så de kan vises, analyseres og slettes. Systemet lover brugeren, at sletning af et dokument (US-2.3) eller en konto (US-1.6) fjerner alle tilknyttede data permanent. Den udtrukne tekst pr. side skal desuden være tilgængelig for AI-analysen (ADR-0001) og for verifikation af citater (ADR-0004).

Systemet er et proof of concept med få brugere og dokumenter på typisk under få MB.

## Beslutning
PDF-filer gemmes i SQL Server som `varbinary(max)` og tilgås via EF Core. For at undgå unødvendig indlæsning af filindhold gælder:

1. **Separat tabel til filindhold:** Filens bytes placeres i en selvstændig tabel (`DokumentFil`) med en én-til-én-relation til `Dokument`. Metadata kan dermed hentes, fx til dokumentlisten (US-2.2), uden at filindholdet indlæses.
2. **Udtrukket tekst pr. side:** Teksten udtrækkes ved upload og gemmes i en tabel (`DokumentSide`) med én række pr. side.
3. **Kaskadesletning:** Relationerne Bruger → Byggeprojekt → Dokument → (DokumentFil, DokumentSide, Fund) konfigureres med kaskadesletning, så permanent sletning håndhæves af databasen i én transaktion.

```mermaid
erDiagram
    Bruger ||--|| Byggeprojekt : ejer
    Byggeprojekt ||--o{ Dokument : indeholder
    Dokument ||--|| DokumentFil : "har indhold"
    Dokument ||--o{ DokumentSide : "udtrukket tekst"
    Dokument ||--o{ Fund : "analyseres til"
```

## Alternativer
- **Filsystem eller blob-storage med sti i databasen:** fravalgt, fordi database og filer kan komme ud af sync, så filer kan blive liggende efter sletning. Det kræver desuden ekstra kode til filhåndtering og oprydning. Fordelen – bedre skalerbarhed ved mange store filer – er ikke relevant for et proof of concept.

## Konsekvenser
**Positive**
- Permanent sletning er garanteret i én transaktion.
- Én datakilde: al data håndteres via EF Core og sikres med én backup.
- Udtrukket tekst skal kun beregnes én gang pr. dokument.

**Negative / accepterede risici**
- Databasen vokser med filernes størrelse. Accepteres ved det forventede antal og størrelse af dokumenter.
- Ved videreudvikling til et produktionssystem med mange brugere bør beslutningen genovervejes.
- Filstørrelsesgrænsen i US-2.1 skal fastsættes både ud fra lagring og ud fra modellens kontekstvindue (ADR-0001).
