# Arkitektur

Dette dokument giver et overblik over systemets opbygning. Begrundelserne for valgene findes i [ADR'erne](adr/README.md).

## Komponentoversigt

```mermaid
flowchart LR
    subgraph Browser
        C["Byggevaernet.Client<br/>Blazor WebAssembly · Radzen · Refit"]
    end

    subgraph Server["Server (samme domæne, ADR-0007)"]
        API["Byggevaernet.Api<br/>ASP.NET Core Web API · Identity-cookie"]
        subgraph Services
            PDF["PDF-tekstudtræk<br/>pr. side (ADR-0002)"]
            AN["Analyseservice<br/>prompt + JSON-skema (ADR-0001)"]
            VER["Citatverifikation<br/>(ADR-0004)"]
            FB["Fristberegner<br/>(ADR-0003)"]
        end
        SH["Byggevaernet.Shared<br/>DTO'er"]
    end

    DB[("SQL Server<br/>EF Core (ADR-0008)")]
    OL["Ollama<br/>lokal sprogmodel (ADR-0009)"]

    C -- "HTTPS / JSON (Refit)" --> API
    C -. refererer .-> SH
    API -. refererer .-> SH
    API --> PDF & AN & VER & FB
    AN -- "HTTP, struktureret output" --> OL
    API -- "EF Core" --> DB
```

## Ansvarsfordeling mellem AI og deterministisk kode

| Opgave | Ansvarlig | Testes med |
|---|---|---|
| Finde frister og økonomiske forhold | Sprogmodel | Testsæt med facit |
| Klassificere frist som absolut eller relativ | Sprogmodel | Testsæt med facit |
| Kontrollere at output overholder skemaet | C# | Unit tests |
| Verificere citat på angivet side | C# | Unit tests |
| Beregne dato for relative frister | C# | Unit tests |
| Sortere og fremhæve frister | C# | Unit tests |

## Analyseflow

```mermaid
sequenceDiagram
    actor B as Husbygger
    participant C as Blazor-klient
    participant A as Web API
    participant D as SQL Server
    participant O as Ollama

    B->>C: Start analyse
    C->>A: POST /api/dokumenter/{id}/analyse
    A->>D: Opret Analyse (status: Afventer)
    A-->>C: 202 Accepted (analyseId)

    Note over A: Afviklingsmekanisme: åben beslutning
    A->>D: Hent tekst pr. side
    A->>A: Sammensæt prompt med [SIDE n]-markører
    A->>A: Kontrollér længde mod kontekstvindue
    A->>D: Status: I gang
    A->>O: Prompt + JSON-skema
    O-->>A: JSON med fund

    alt Gyldigt JSON
        A->>A: Verificér citater pr. side
        A->>D: Gem fund (verificeret / ikke verificeret)
        A->>D: Status: Færdig
    else Ugyldigt JSON eller fejl
        A->>D: Status: Fejlet
    end

    loop Indtil Færdig eller Fejlet
        C->>A: GET /api/analyser/{id}
        A-->>C: Status
    end
    C->>B: Vis fund
```

## Åbne beslutninger

- **Afvikling af analysen efter HTTP-svaret.** Hvordan kører analysen videre, når API'et har svaret 202? Skal afklares før US-2.5 implementeres.
- **Valg af sprogmodel.** Afventer evaluering; dokumenteres i en kommende ADR.
- **Størrelsesgrænse for upload (US-2.1).** Afhænger af modellens kontekstvindue.
