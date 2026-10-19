# Architecture Decision Records (ADR)

Denne mappe indeholder Byggeværnets arkitekturbeslutninger. En ADR dokumenterer *hvorfor* systemet er bygget, som det er – på tværs af capabilities. *Hvad* systemet skal gøre, beskrives i OpenSpec-specifikationerne under `openspec/`.

## Regler

1. Vedtagne ADR'er redigeres ikke. Ændres en beslutning, oprettes en ny ADR, og den gamle får status *Erstattet af ADR-NNNN*.
2. Hver ADR tilføjes via en pull request med reference til et issue.
3. Vedtagne ADR'er er bindende for implementering – også for AI-agenter (se `.github/copilot-instructions.md`).

## Indeks

| Nr. | Titel | Status | Dato |
|---|---|---|---|
| [0001](0001-dokumentanalyse-i-et-kald.md) | Dokumentanalyse i ét kald med sidemarkører | Vedtaget | 2026-09-28 |
| [0002](0002-kun-tekstbaserede-pdf.md) | Kun tekstbaserede PDF'er med detektion af scannede dokumenter | Vedtaget | 2026-09-28 |
| [0003](0003-ai-udtraekker-kode-beregner.md) | AI udtrækker, kode beregner | Vedtaget | 2026-09-28 |
| [0004](0004-verifikation-af-ai-fund-via-citat.md) | Verifikation af AI-fund via ordret citat | Vedtaget | 2026-09-28 |
| [0005](0005-radzen-som-ui-komponentbibliotek.md) | Radzen som UI-komponentbibliotek | Vedtaget | 2026-09-28 |
| [0006](0006-opdeling-af-openspec-changes.md) | Opdeling af OpenSpec-changes efter grænsen mellem AI og deterministisk kode | Vedtaget | 2026-09-28 |
| [0007](0007-blazor-webassembly-med-web-api.md) | Blazor WebAssembly med ASP.NET Core Web API på samme domæne | Vedtaget | 2026-09-28 |
| [0008](0008-lagring-af-pdf-i-sql-server.md) | Lagring af PDF-filer i SQL Server | Vedtaget | 2026-09-28 |
| [0009](0009-lokal-sprogmodel-via-ollama.md) | Lokal sprogmodel via Ollama | Vedtaget | 2026-10-01 |
| [0010](0010-sprogmodel-kontekstvindue-og-dokumentgraenser.md) | Sprogmodel, kontekstvindue og dokumentgrænser | Vedtaget | 2026-10-05 |
| [0011](0011-analyser-afvikles-i-koe.md) | Analyser afvikles i en kø af en baggrundstjeneste | Vedtaget | 2026-10-05 |
