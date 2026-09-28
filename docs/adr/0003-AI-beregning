# ADR-0003: AI udtrækker, kode beregner

**Status:** Vedtaget
**Dato:** 2026-09-28
**Relaterede user stories:** US-4.1, US-4.2, US-4.3
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Frister i danske byggedokumenter formuleres enten som absolutte datoer ("senest 15. november 2026") eller relativt til en hændelse ("senest 14 dage efter afleveringsforretningen"). Relative frister kan ikke sorteres eller fremhæves, før den udløsende hændelse har en dato.

Sprogmodeller er velegnede til at forstå og klassificere naturligt sprog, men er upålidelige til datoberegning og aritmetik. Resultatet er ikke-deterministisk og kan ikke testes på samme måde som almindelig kode.

## Beslutning
Ansvaret deles skarpt:

- **Sprogmodellen** identificerer frister og klassificerer dem som *absolut* eller *relativ*. For relative frister udtrækkes den udløsende hændelse, antal og enhed.
- **Deterministisk C#-kode** foretager al datoberegning, sortering og fremhævning.

Sprogmodellen må aldrig returnere en beregnet dato for en relativ frist. Brugeren angiver datoen for den udløsende hændelse (US-4.3), hvorefter koden beregner fristerne.

Understøttede enheder er dage, uger og måneder. Frister angivet i hverdage eller arbejdsdage beregnes ikke, men vises som relative med en note om manuel beregning.

## Alternativer
- **Lade modellen beregne datoer:** fravalgt, fordi resultatet er ikke-deterministisk og ikke kan testes pålideligt.
- **Beregne hverdage med helligdagskalender:** fravalgt i denne version pga. kompleksitet. Det er bedre at vise en frist uden dato end en forkert beregnet dato.

## Konsekvenser
**Positive**
- Datoberegning kan unit-testes deterministisk.
- AI-output og beregningslogik kan evalueres hver for sig (jf. ADR-0006).
- Princippet kan genbruges for økonomiske beløb (US-5.1): modellen udtrækker, koden summerer.

**Negative / accepterede risici**
- Brugeren skal selv angive datoer for udløsende hændelser.
- Fejlklassificering (absolut vs. relativ) fra modellen kan ikke opdages af beregningslogikken og skal måles i evalueringen.
