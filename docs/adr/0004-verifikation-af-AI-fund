# ADR-0004: Verifikation af AI-fund via ordret citat

**Status:** Vedtaget
**Dato:** 2026-09-28
**Relaterede user stories:** US-4.1, US-5.1, US-5.2, US-11.1
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Sprogmodeller kan hallucinere: angive forkerte sidetal eller fremstille indhold, der ikke står i dokumentet. Systemet giver beslutningsstøtte om juridiske og økonomiske forhold til lægfolk, og spørgeskemaundersøgelsen viser, at brugerne efterspørger kildehenvisning og mulighed for at kontrollere resultatet for at have tillid til værktøjet.

## Beslutning
Ethvert AI-fund skal indeholde sidetal og et ordret citat fra dokumentet. Backend validerer hvert fund ved at kontrollere, at citatet findes i den udtrukne tekst på den angivne side.

- Findes citatet på den angivne side, markeres fundet som **verificeret**.
- Findes citatet ikke, vises fundet som **ikke verificeret**, og brugeren informeres om, at kildehenvisningen ikke kunne bekræftes.

Sammenligningen normaliserer whitespace, linjeskift og orddeling, så forskelle i tekstudtræk ikke giver falske afvisninger.

## Alternativer
- **Stole på modellens kildehenvisning:** fravalgt, fordi hallucinerede henvisninger ikke kan opdages.
- **Skjule ikke-verificerede fund:** fravalgt, fordi et korrekt fund med forkert sidetal så går tabt. Brugeren får i stedet information til selv at vurdere fundet.

## Konsekvenser
**Positive**
- AI-påstande gøres verificerbare – en central forudsætning for tillid.
- Valideringen er deterministisk og kan testes automatisk.
- Andelen af ikke-verificerede fund er et målbart kvalitetsmål i evalueringen.

**Negative / accepterede risici**
- Modellen kan parafrasere i stedet for at citere ordret, hvilket giver ikke-verificerede fund. Prompten skal eksplicit kræve ordrette citater.
- Verifikation bekræfter kun, at citatet findes – ikke at fortolkningen af det er korrekt.
