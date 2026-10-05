# Spike: lokale sprogmodeller i Ollama

**Formål:** Afklare, hvilke lokale sprogmodeller der kan afvikles på udviklingsmaskinen, hvor hurtigt de svarer, hvor mange tokens en side fylder, og om de overholder JSON-skemaet og kravene i ADR-0004.
**Dato:** 2026-10-05
**Maskine:** 32 GB RAM, grafikkort med 4 GB hukommelse
**Requests:** `docs/spikes/ollama.http`

Spiket er en afprøvning, ikke en evaluering. Testkontrakten og facit har samme ophav, og hver kombination er kun kørt én gang. Resultaterne er derfor en indikation, ikke en måling. Kvaliteten måles senere med testsættet.

## Fremgangsmåde

- Samme systemprompt og samme fiktive entreprisekontrakt på to sider til alle modeller.
- `temperature: 0` og `think: false` i alle kørsler.
- JSON-skemaet fra `prompts/dokumentanalyse.schema.json` sendt som `format`.
- Modellen varmet op før måling. Request 2 kørt to gange, og kun anden kørsel noteret.
- `ollama ps` kørt umiddelbart efter hver måling.
- Visual Studios timeout for `.http`-requests hævet fra 20 til 600 sekunder, da første kørsel overskred 20 sekunder.

## Modeller

| Model | Størrelse på disk (`ollama list`) | Kontekstlængde (`ollama show`) | ID |
|---|---|---|---|
| qwen3.5:2b | 2,7 GB | 262144 | 0689d44085e0 |
| qwen3.5:4b | 3,3 GB | 262144 | d8b0f5e9760c |
| qwen3.5:9b | 6,6 GB | 262144 | 56671c2ab938 |

qwen3.5:9b er slettet fra maskinen efter spiket.

## Resultater

| Model | num_ctx | PROCESSOR | Hukommelse (`ollama ps`) | total_duration (sek.) | prompt_eval_count | eval_count | Tokens/sek. | Gyldig JSON |
|---|---|---|---|---|---|---|---|---|
| qwen3.5:2b | 8192 | 39%/61% CPU/GPU | 3,0 GB | 56,1 | 601 | 1734 | ca. 31 | Ja |
| qwen3.5:2b | 16384 | 41%/59% CPU/GPU | 3,1 GB | 61,2 | 601 | 1730 | ca. 28 | Ja |
| qwen3.5:4b | 8192 | 54%/46% CPU/GPU | 3,9 GB | 87,3 | 601 | 1204 | ca. 14 | Ja |
| qwen3.5:4b | 16384 | 56%/44% CPU/GPU | 4,2 GB | 90,5 | 601 | 1224 | ca. 14 | Ja |
| qwen3.5:9b | 8192 | 76%/24% CPU/GPU | 6,4 GB | 242,2 | 601 | 1465 | ca. 6 | Ja |
| qwen3.5:9b | 16384 | Ikke kørt | | | | | | |

**Tokens pr. side:** ca. 260. Basislinjen (systemprompt og minimal tekst) fyldte ca. 80 tokens. Tallet er det samme ved begge kontekstvinduer.

## Fund i testkontrakten (num_ctx 8192)

| Model | Frister fundet (af 6) | Fristtype korrekt | Forkerte frister | Økonomi fundet (af 6) | Sidetal korrekte | Citater ordrette |
|---|---|---|---|---|---|---|
| qwen3.5:2b | 4 | 1 af 4 | 7 | 5 | Nej, alle fund på side 1 | Få, flere forkortet med "..." |
| qwen3.5:4b | 5 | 5 af 5 | 0 | 6 | Ja | Alle |
| qwen3.5:9b | 4 | 3 af 4 | 0 | 6 | Ja | De fleste, enkelte forkortet |

Kørslerne med num_ctx 16384 gav de samme fund som med 8192 for både 2b og 4b.

**Facit, frister**

1. Prisen er fast til og med 31. december 2026 (absolut, side 1)
2. Rate forfalder 8 dage efter modtagelse af faktura (relativ, side 1)
3. Arbejdet påbegyndes senest 3 uger efter byggetilladelse (relativ, side 2)
4. Huset afleveres senest 1. september 2027 (absolut, side 2)
5. Fortrydelse senest 14 dage efter underskrift (relativ, side 2)
6. Mangler afhjælpes senest 30 dage efter aflevering (relativ, side 2)

**Facit, økonomi**

1. Entreprisesum 2.850.000 kr. inkl. moms (side 1)
2. Prisregulering efter byggeomkostningsindeks efter 31. december 2026 (side 1)
3. Betalingsplan i rater (side 1)
4. Dagbod 1.500 kr. pr. arbejdsdag (side 2)
5. Ekstraarbejder à 595 kr./time ekskl. moms plus 15 % tillæg på materialer (side 2)
6. Tilslutningsafgifter til el, vand og kloak er ikke inkluderet (side 2)

## Observationer

**Modellerne**

- qwen3.5:2b satte alle fund på side 1, klassificerede næsten alle frister som absolutte og forkortede citater med "...". Den listede også betalingsrater, dagbod og ekstraarbejder som frister. Fundene ville derfor ikke kunne verificeres efter ADR-0004.
- qwen3.5:9b ramte sidetal og de fleste citater, men kørte 76 % på CPU, tog 242 sekunder for to sider og belastede maskinen så hårdt, at der opstod en brændt lugt. Kørslen med num_ctx 16384 blev afbrudt af hensyn til hardwaren, og modellen blev slettet.
- qwen3.5:4b fandt 5 af 6 frister og 6 af 6 økonomiske forhold, med korrekte sidetal, korrekte fristtyper og ordrette citater i alle fund. Den var den eneste, der fandt fristen for fast pris. Maskinen opførte sig normalt under kørslen, på niveau med 2b.
- Alle tre modeller overså betalingsfristen på 8 dage som frist. 4b og 9b placerede den under økonomi i stedet.

**Hastighed og kontekstvindue**

- Svartiden afhænger mest af antallet af fund, ikke af dokumentets længde. Modellerne læste de 601 input-tokens på under et halvt sekund; resten af tiden gik med at skrive svaret.
- For 2b gav num_ctx 16384 ca. 10 % lavere hastighed end 8192. For 4b var forskellen kun ca. 2 %, og hukommelsesforbruget steg 0,3 GB.
- Selv 2b passede ikke helt på grafikkortet. En del af grafikkortets hukommelse bruges af Windows og skærmen, og kontekstvinduet kræver hukommelse ud over selve modellen.

**Forudsigelighed**

- Med temperature 0 gav samme model og prompt alligevel forskellige formuleringer i forklaringerne, når kontekstvinduet blev ændret. For 2b kom der desuden en ny fejl til. Modellen er ikke fuldstændig deterministisk, hvilket understøtter, at AI-funktionalitet evalueres mod et testsæt og ikke med unit tests, der forventer et bestemt svar.

**Prompt og skema**

- Ingen af modellerne udfyldte felterne hændelse, antal, enhed og dato.
- Forklaringerne gentog beløbet i stedet for at forklare konsekvensen for husbyggeren, som US-5.2 kræver, og indeholdt sprogfejl.
- Basislinjen på ca. 80 tokens tyder på, at JSON-skemaets beskrivelser ikke indgår i det, modellen læser. Ollama bruger skemaet til at styre svarets form, men modellen ser ikke, hvad felterne skal bruges til. Felterne skal derfor beskrives i systemprompten, når AI-changen laves.

## Konklusion

- **Kan 9b bruges på maskinen?** Nej. Den er for langsom og belaster hardwaren for hårdt.
- **Kan 2b bruges?** Nej. Den placerer ikke fund på de rigtige sider og kan derfor ikke opfylde ADR-0004.
- **Bedste kandidat:** qwen3.5:4b. Eneste model, der opfyldte kravene i ADR-0004 i denne afprøvning, med acceptabel svartid og normal belastning af maskinen.
- **Tokens pr. side:** ca. 260.
- **Kapacitet for 4b:** Svaret fyldte ca. 600 tokens pr. side, så hver side kræver ca. 860 tokens i alt. Det giver plads til ca. 9 sider ved num_ctx 8192 og ca. 18 sider ved 16384 i værste tilfælde, med ventetider på ca. 7 og 13 minutter. Med 4b koster 16384 kun ca. 2 % i hastighed og 0,3 GB ekstra hukommelse.
- **Forbehold:** Én kørsel pr. kombination, og testkontrakt og facit har samme ophav.
- **Næste skridt:** Modelvalg og kontekstvindue afgøres i en ADR. Testsættet bruges derefter til at måle den valgte models kvalitet. Feltbeskrivelserne flyttes ind i systemprompten i AI-changen.