# ADR-0011: Analyser afvikles i en kø af en baggrundstjeneste

**Status:** Vedtaget
**Dato:** 2026-10-05
**Relaterede user stories:** US-2.5, US-4.1, US-5.1
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.
**Bygger på:** ADR-0001, ADR-0009, ADR-0010

## Kontekst
En analyse af et dokument på op til 15 sider kan tage fra et minut til over ti minutter (ADR-0010). En almindelig HTTP-request er ikke egnet til så lange opgaver: browsere og servere afbryder lange requests, og analysen går tabt, hvis brugeren lukker fanen.

Spiket viste desuden, at én analyse med qwen3.5:4b fylder grafikkortet, og at over halvdelen af modellen kører på CPU'en. Flere analyser samtidig ville belaste udviklingsmaskinen markant mere.

## Beslutning

1. **Start af analyse:** API'et opretter en `Analyse` med status *Afventer*, lægger dens id i en kø i hukommelsen (`Channel`) og svarer med det samme med `202 Accepted` og analysens id.
2. **Afvikling:** En baggrundstjeneste (`BackgroundService`) læser køen og behandler én analyse ad gangen. Den opretter sit eget scope pr. analyse, så databaseforbindelsen ikke afhænger af den request, der startede analysen.
3. **Statusforløb:** *Afventer* → *I gang* → *Færdig* eller *Fejlet*. Ved *Fejlet* gemmes en besked, der kan vises til brugeren.
4. **Status til klienten:** Klienten henter analysens status med et fast interval på få sekunder, indtil status er *Færdig* eller *Fejlet*.
5. **Genstart af API'et:** Ved opstart sættes analyser med status *I gang* til *Fejlet* med beskeden "Analysen blev afbrudt. Start den igen." Analyser med status *Afventer* lægges i køen igen i den rækkefølge, de blev oprettet.

## Alternativer
- **Synkron analyse, hvor requesten holdes åben:** fravalgt. Lange requests afbrydes af browser og server, og analysen går tabt, hvis brugeren lukker fanen.
- **Start analysen i en separat tråd uden kø:** fravalgt. Databaseforbindelsen lukkes, når requesten afsluttes, og der er ingen kontrol med, hvor mange analyser der kører samtidig.
- **Hangfire eller tilsvarende bibliotek med vedvarende kø:** fravalgt. Det overlever genstart uden ekstra kode, men kræver en ekstra pakke og egne databasetabeller. Det er mere, end et proof of concept har brug for.
- **SignalR, så serveren skubber status til klienten:** fravalgt. Det giver øjeblikkelig opdatering, men kræver mere kode og opsætning end at hente status med et interval.

## Konsekvenser
**Positive**
- Brugeren kan lukke fanen, mens analysen kører, og finde resultatet bagefter.
- Kun én analyse belaster maskinen ad gangen.
- Kræver ingen ekstra pakker; både kø og baggrundstjeneste er indbygget i .NET.
- Statusforløbet giver direkte grundlaget for US-2.5.

**Negative / accepterede risici**
- Køen ligger kun i hukommelsen og går tabt ved genstart. Det håndteres af punkt 5, men en analyse, der var i gang, skal startes igen af brugeren.
- Analyser venter på hinanden. Starter brugeren flere analyser, kan ventetiden for den sidste blive lang.
- Løsningen virker kun med én server. Det er tilstrækkeligt for et proof of concept.
- Klienten sender en statusrequest med få sekunders mellemrum, så længe analysen kører. Belastningen er ubetydelig ved én bruger.
