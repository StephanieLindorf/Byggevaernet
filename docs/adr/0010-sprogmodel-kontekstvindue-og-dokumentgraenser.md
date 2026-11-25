# ADR-0010: Sprogmodel, kontekstvindue og dokumentgrænser

**Status:** Vedtaget
**Dato:** 2026-10-05
**Relaterede user stories:** US-2.1, US-2.5, US-4.1, US-5.1
**Tilblivelse:** Udarbejdet i sparring med AI (Claude) på baggrund af spiket i `docs/spikes/ollama-spike.md`; beslutning truffet af projektejer.
**Bygger på:** ADR-0009

## Kontekst
ADR-0009 besluttede at afvikle sprogmodellen lokalt via Ollama og udskød valget af konkret model, til modellerne var afprøvet. Valget af model afgør også, hvor stort kontekstvinduet kan være, og dermed hvor lange dokumenter systemet kan analysere.

Et spike afprøvede qwen3.5:2b, qwen3.5:4b og qwen3.5:9b på en fiktiv entreprisekontrakt på to sider med samme prompt og JSON-skema:

| Model | Svartid (num_ctx 8192) | CPU/GPU | Sidetal korrekte | Citater ordrette | Forkerte frister |
|---|---|---|---|---|---|
| qwen3.5:2b | 56 sek. | 39/61 % | Nej | Få | 7 |
| qwen3.5:4b | 87 sek. | 54/46 % | Ja | Alle | 0 |
| qwen3.5:9b | 242 sek. | 76/24 % | Ja | De fleste | 0 |

En side fyldte ca. 260 tokens i input. Med qwen3.5:4b fyldte svaret ca. 600 tokens pr. side, så hver side kræver ca. 860 tokens af kontekstvinduet. Med qwen3.5:4b var num_ctx 16384 kun ca. 2 % langsommere end 8192 og gav de samme fund.

## Beslutning

1. **Model:** qwen3.5:4b, angivet med fast tag. Den afprøvede version har ID `d8b0f5e9760c`.
2. **Kontekstvindue:** num_ctx 16384 i hvert kald.
3. **Kaldsindstillinger:** `temperature: 0` og `think: false`, som i spiket.
4. **Grænse for analyse:** Et dokument må højst have 15 sider for at blive analyseret. Sidetallet tælles med PdfPig ved upload. Længere dokumenter gemmes, men markeres som for lange til analyse, og der startes ingen analyse på dem. Det følger samme princip som scannede PDF'er i ADR-0002.
5. **Grænse for upload:** En fil må højst fylde 20 MB. Grænsen gælder alle dokumenttyper. Større filer afvises med en besked om grænsen.

Grænsen på 15 sider giver plads til ca. 12.900 tokens og efterlader en margen på ca. 3.500 tokens til sider, der fylder mere end testkontrakten.

## Alternativer
- **qwen3.5:2b:** fravalgt. Den placerede alle fund på side 1, og fundene kan derfor ikke verificeres efter ADR-0004.
- **qwen3.5:9b:** fravalgt. Den kørte overvejende på CPU, var ca. fire gange langsommere end 4b og belastede maskinen så hårdt, at den ikke kan bruges forsvarligt.
- **num_ctx 8192:** fravalgt. Den halverer kapaciteten til ca. 9 sider og sparer kun ca. 2 % i svartid.
- **Grænse målt i tokens i stedet for sider:** fravalgt. Den er mere præcis, men kræver et skøn, som er svært at forklare for brugeren og svært at teste entydigt. Et sideantal kan begge dele.

## Konsekvenser
**Positive**
- Modellens fund kan verificeres efter ADR-0004.
- Maskinen belastes på et normalt niveau under analyse.
- Begge grænser er enkle at forklare for brugeren og kan testes deterministisk.

**Negative / accepterede risici**
- En analyse af et dokument på 15 sider kan i værste tilfælde tage 10–13 minutter. Analysestatus (US-2.5) er derfor nødvendig.
- Dokumenter over 15 sider kan ikke analyseres. Lange kontrakter med bilag vil ofte overskride grænsen.
- Valget bygger på én kørsel pr. model med en testkontrakt og et facit af samme ophav. Modellens kvalitet er derfor ikke målt endnu og skal evalueres mod testsættet. Viser testsættet, at modellen ikke er god nok, træffes et nyt valg i en ny ADR.
- Spiket viste, at modellen ikke ser JSON-skemaets feltbeskrivelser. Systemprompten skal derfor beskrive felterne, når AI-changen implementeres.
- Svartider og kapacitet gælder for udviklingsmaskinen og kan ikke overføres direkte til anden hardware.

## Tillæg (2026-11-25): Tokenestimat i add-dokumentanalyse
Beslutningerne ovenfor er uændrede. Tillægget dokumenterer, hvordan grænsen håndhæves før kaldet til sprogmodellen, og en justering, der blev besluttet under implementeringen (#14, sektion 2).

Analysatoren estimerer kaldets størrelse som `ceil(antal tegn / 2,5)` for systemprompten og den sidemarkørmærkede tekst, plus et protokoloverhead, plus 600 outputtokens pr. side og 10 % sikkerhedsmargin. Overskrides 16384, afvises analysen uden kald (`KontekstOverskredet`), og teksten afkortes aldrig.

Grænsetesten med 15 sider à ca. 760 tegn gav 16.452 tokens med et protokoloverhead på 512 og blev derfor afvist, selvom dokumentet overholder sidegrænsen. Protokoloverheadet er sænket til 128 tokens, hvilket giver 16.030 tokens (ca. 350 tokens tilbage). Beslutningen bygger på spikets målte basislinje på ca. 80 tokens inklusive systemprompten; skemaet indgår ikke i det, modellen læser. Tegn pr. token (2,5), outputreserven og marginen blev bevidst ikke løsnet, da tegn pr. token er den største usikkerhed i estimatet.

Konsekvens: Sidegrænsen på 15 sider gælder for sider på ca. 760 tegn. Tættere dokumenter under 15 sider kan stadig afvises af estimatet, når analysen starter. At beregne estimatet allerede ved upload er foreslået i "Forbedringer af AI-analysen efter v1". Modellens kvalitet er evalueret mod testsættet i #59.
