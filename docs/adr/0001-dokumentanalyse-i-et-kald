# ADR-0001: Dokumentanalyse i ét kald med sidemarkører

**Status:** Vedtaget
**Dato:** 2026-09-28
**Relaterede user stories:** US-4.1, US-5.1, US-2.1
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Fund fra AI-analysen skal have kildehenvisning til side (US-4.1, US-5.1). PDF-tekst udtrækkes side for side, hvilket gør sidenummeret kendt ved udtræk. Byggedokumenter indeholder dog ofte sammenhænge på tværs af sider: en frist kan fortsætte over et sideskift, og et vilkår kan henvise til en paragraf eller et bilag andetsteds i dokumentet. Analyseres hver side isoleret, mister modellen denne kontekst.

## Beslutning
Hele dokumentets tekst sendes til sprogmodellen i ét kald. Ved udtræk indsættes en sidemarkør (`[SIDE n]`) før hver sides tekst. Modellen instrueres i at returnere sidetal og et ordret citat for hvert fund i et struktureret format (JSON).

## Alternativer
- **Én side pr. kald:** fravalgt, fordi sammenhænge på tværs af sideskift og henvisninger mellem paragraffer går tabt.
- **Overlappende sidevinduer (fx side 2–4, 3–5):** fravalgt, fordi det kræver dubletfjernelse og øger kompleksiteten uden at være nødvendigt ved de dokumentlængder, projektet forventer (typisk 5–30 sider).

## Konsekvenser
**Positive**
- Modellen har hele dokumentets kontekst ved analysen.
- Én forespørgsel pr. dokument giver enkel implementering og færre kald.

**Negative / accepterede risici**
- Dokumentstørrelsen begrænses af den valgte models kontekstvindue. Størrelsesgrænsen i US-2.1 fastsættes ud fra dette, når modellen er valgt (ADR-0007).
- Modellen kan angive et forkert sidetal. Dette håndteres af ADR-0004.
- Meget lange kontekster kan svække modellens opmærksomhed på enkeltdele af dokumentet. Effekten undersøges i evalueringen mod testsættets facit.
