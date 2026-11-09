# ADR-0006: Opdeling af OpenSpec-changes efter grænsen mellem AI og deterministisk kode

**Status:** Vedtaget
**Dato:** 2026-09-28
**Relaterede user stories:** US-4.1, US-4.2, US-4.3 (princippet gælder alle epics)
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Udviklingen følger AI Specification Driven Development med OpenSpec. Arbejdet organiseres i *changes*, som en AI-agent implementerer ud fra specifikationen. Størrelsen og afgrænsningen af en change påvirker både agentens præcision og muligheden for at verificere resultatet.

Store changes giver lange specifikationer, hvilket øger risikoen for, at agenten overser acceptkriterier. Changes, der blander AI-funktionalitet og deterministisk logik, gør det uklart, om en fejl skyldes modellen eller koden.

## Beslutning
Changes afgrænses efter grænsen mellem ikke-deterministisk AI-funktionalitet og deterministisk kode:

- AI-funktionalitet (prompt, output-skema, klassificering, validering af fund) placeres i én change, som verificeres mod testsættets facit.
- Deterministisk funktionalitet (beregning, visning, UI), som bygger på AI-outputtet, placeres i en efterfølgende change.
- User stories, der definerer samme adfærd, samles i samme change for at undgå ombygning.

Relationen mellem issues og changes er mange-til-én. Afhængigheder markeres eksplicit i issuet (*Blocked by*).

Eksempel for EPIC 4:
- `add-deadline-detection`: US-4.1
- `add-deadline-overview`: US-4.2 og US-4.3 (blocked by `add-deadline-detection`)

## Alternativer
- **Én change pr. epic:** fravalgt, fordi specifikationen bliver lang, og fejlkilder ikke kan isoleres.
- **Én change pr. user story:** fravalgt, fordi tæt forbundne historier (fx US-4.2 og US-4.3) ellers skal ombygges i på hinanden følgende changes.

## Konsekvenser
**Positive**
- Projektets største tekniske risiko – AI'ens pålidelighed – verificeres isoleret og tidligt.
- Kortere specifikationer giver agenten et skarpere fokus.
- Forskellige teststrategier (golden dataset vs. unit tests) kan anvendes pr. change.

**Negative / accepterede risici**
- Flere changes og afhængigheder skal holdes ajour.
- Opdelingen kræver skøn, når en user story indeholder både AI- og deterministisk funktionalitet.

## Note (2026-11-09)
Eksemplet for EPIC 4 er justeret i praksis: Da ét kald finder både frister og økonomiske forhold (ADR-0001), og prompten skal låses én gang før evalueringen mod testsættet, samles US-4.1, US-5.1 og AI-delen af US-2.5 i `add-dokumentanalyse`. Den deterministiske del af US-2.5 (kø og status, ADR-0011) placeres forud i `add-analysekoe`. Princippet i beslutningen er uændret.
