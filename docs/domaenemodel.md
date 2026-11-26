# Domænemodel

Domænemodellen beskriver de begreber, Byggeværnet skal huske, og hvordan de hænger sammen. Den er grundlaget for specifikationer, kode og rapport, og de samme navne bruges alle steder. I koden skrives æ, ø og å som ae, oe og aa (fx `OekonomiskForhold`).

## Diagram

```mermaid
classDiagram
    direction LR

    class Bruger {
        e-mail
    }
    class Byggeprojekt {
        oprettet
    }
    class Dokument {
        navn
        kategori
        filstørrelse
        uploadet
        antalSider
        analysegrundlag
    }
    class Side {
        sidenummer
        tekst
    }
    class Analyse {
        status
        oprettet
        fejlbesked
    }
    class Fund {
        <<abstract>>
        beskrivelse
        citat
        verificeret
    }
    class Frist {
        datokilde
        fristtype
        dato
        hændelse
        antal
        enhed
        hændelsesdato
    }
    class OekonomiskForhold["Økonomisk forhold"] {
        forklaring
    }

    class DokumentKategori {
        <<enumeration>>
        Tilbud
        Kontrakt
        Tegninger
        Tidsplan
        Byggetilladelse
        Finansiering/Låneaftale
        Andet
    }
    class Analysegrundlag {
        <<enumeration>>
        Analyserbar
        Scannet
        ForLang
    }
    class AnalyseStatus {
        <<enumeration>>
        Afventer
        IGang
        Færdig
        Fejlet
    }
    class Fristtype {
        <<enumeration>>
        Absolut
        Relativ
    }
    class Datokilde {
        <<enumeration>>
        Aflaest
        Beregnet
        Manuel
    }

    Bruger "1" -- "1" Byggeprojekt : har
    Byggeprojekt "1" -- "0..*" Dokument : indeholder
    Dokument "1" *-- "1..*" Side : består af
    Dokument "1" -- "0..1" Analyse : har
    Analyse "1" *-- "0..*" Fund : finder
    Fund <|-- Frist
    Fund <|-- OekonomiskForhold
    Fund "0..*" --> "1" Side : henviser til
```


## Begreber

| Begreb | Betydning |
|---|---|
| **Bruger** | En privat husbygger med login. Er samme entitet som login-brugeren i ASP.NET Core Identity. |
| **Brugerkonto** | Ikke en entitet, men navnet på funktionsområdet omkring brugeren: oprettelse, login, logout og session. Bruges i API (`BrugerkontoController`, `/api/brugerkonto`), service og namespace i Shared. |
| **Byggeprojekt** | Samler brugerens dokumenter. Oprettes automatisk ved oprettelse af konto (US-1.3). Hver bruger har præcis ét. |
| **Dokument** | En uploadet PDF med navn, kategori og metadata. |
| **Side** | Teksten fra én side i et dokument, udtrukket ved upload (ADR-0008). |
| **Analysegrundlag** | Om et dokument kan analyseres: *Analyserbar*, *Scannet* (ADR-0002) eller *ForLang*, dvs. over 15 sider (ADR-0010). Fastlægges ved upload. |
| **Analyse** | Én kørsel af sprogmodellen på et dokument, med status (ADR-0011). |
| **Fund** | Noget, analysen har fundet i dokumentet. Har altid en beskrivelse, et ordret citat og en henvisning til en side. |
| **Verificeret** | Om citatet faktisk står på den angivne side (ADR-0004). Sættes af koden, ikke af modellen. |
| **Frist** | Et fund, der angiver en tidsfrist. Er enten absolut (en bestemt dato) eller relativ (regnes fra en hændelse). |
| **Hændelse** | Det, en relativ frist regnes fra, fx "byggetilladelse foreligger". Udtrækkes af modellen. |
| **Hændelsesdato** | Datoen for hændelsen. Indtastes af brugeren pr. frist. |
| **Økonomisk forhold** | Et fund, der kan få økonomisk betydning for husbyggeren, med en forklaring på almindeligt dansk. |
| **Datokilde** | Hvor en frists dato kommer fra: aflæst af koden fra citatet, beregnet ud fra hændelsesdato eller angivet manuelt af brugeren. En dato med datokilden *Aflaest* afledes af citatet, når overblikket hentes, og gemmes ikke. |

## Regler

- Domæneentiteter bruger `Guid` som id. Undtagelsen er `Bruger`, som har Identitys `string`-id; fremmednøgler til `Bruger` er derfor også `string`.
- Et dokument har højst én analyse. Startes en ny analyse, slettes den gamle analyse og dens fund med det samme. Hændelsesdatoer og manuelt angivne datoer slettes sammen med fundene.
- Der kan ikke startes en analyse på et dokument, der allerede har en analyse med status *Afventer* eller *IGang*.
- Kun dokumenter med analysegrundlag *Analyserbar* kan analyseres.
- En frists dato aflæses eller beregnes af koden eller angives manuelt af brugeren, når koden ikke kan finde den. Den kommer aldrig fra sprogmodellen (ADR-0003). En dato, som koden har aflæst eller beregnet, kan ikke rettes manuelt.
- Frister i hverdage eller arbejdsdage beregnes ikke (ADR-0003).
- Sletning af en bruger sletter byggeprojekt, dokumenter, sider, analyser og fund (US-1.6, ADR-0008).

## Afgrænsning

- **Fælles hændelser på tværs af frister** er ikke med i MVP'en. Det ville kræve, at systemet kan genkende forskellige formuleringer af samme hændelse. Mulig videreudvikling.
- **Flere byggeprojekter pr. bruger** er Won't have (US-1.5).
- **Spørgsmål til byggefirmaet, manglende information og risici** er ikke med i MVP'en og indgår derfor ikke i modellen.
