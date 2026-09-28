# ADR-0002: Kun tekstbaserede PDF'er med detektion af scannede dokumenter

**Status:** Vedtaget
**Dato:** 2026-09-28
**Relaterede user stories:** US-2.1, US-4.1
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Byggedokumenter findes både som tekstbaserede PDF'er og som scannede dokumenter (fx underskrevne kontrakter). Scannede PDF'er indeholder billeder af tekst og kræver OCR, før de kan analyseres. OCR er en selvstændig teknisk disciplin med egne fejlkilder.

Uden særlig håndtering vil et scannet dokument give tomt tekstudtræk, og analysen vil melde "ingen deadlines fundet" (US-4.1, kriterie 2). Det er et falsk negativt resultat, som kan give brugeren en falsk tryghed – præcis det, systemet skal beskytte imod.

## Beslutning
Systemet analyserer udelukkende tekstbaserede PDF'er. Ved upload undersøges, om dokumentet indeholder udtrækbar tekst. Ligger mængden af udtrukket tekst under en fastsat tærskel pr. side, markeres dokumentet som *kan ikke analyseres*. Dokumentet gemmes fortsat, men der startes ingen AI-analyse, og brugeren informeres om årsagen.

Tærsklen fastlægges og begrundes ved implementering og testes med mindst ét scannet dokument i testsættet.

## Alternativer
- **OCR-understøttelse:** fravalgt i denne version pga. kompleksitet og scope. Udskudt til en senere version.
- **Afvise scannede dokumenter ved upload:** fravalgt, fordi brugeren stadig har værdi af at samle dokumentet i sit projekt.
- **Ingen detektion:** fravalgt, fordi det giver falske "ingen fund"-resultater.

## Konsekvenser
**Positive**
- Pålideligt tekstudtræk med kendte sidenumre (forudsætning for ADR-0001 og ADR-0004).
- Systemet melder ærligt fra i stedet for at give et misvisende resultat.

**Negative / accepterede risici**
- Scannede dokumenter – som er almindelige i praksis – kan ikke analyseres.
- Dokumenter med blandet indhold (nogle sider tekst, nogle scannet) kan give ufuldstændig analyse. Håndteres ikke i denne version og nævnes som begrænsning.
