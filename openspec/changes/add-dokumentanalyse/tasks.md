# Tasks

## 1. Fundmodel og analysekontrakt

- [x] 1.1 Opret API-entiteterne for `Fund`, `Frist` og `OekonomiskForhold`, relationerne til `Analyse` og `Side` samt migrationen; hold AI-fristen til fristtype, hændelse, antal og enhed uden datofelter, og verificér migrationen mod udviklingsdatabasen (US-4.1 kriterie 1–4, US-5.1 kriterie 1–2, ADR-0004).
- [x] 1.2 Ændr `IDokumentAnalysator`, så den modtager den samlede dokumenttekst og returnerer et typet analyseresultat; byg én fælles komponent til `[SIDE n]`-markører, som både baggrundstjenesten og evalueringsprogrammet bruger, og verificér med unit tests at begge bruger samme tekst og at ét komplet dokument sendes i ét kald (ADR-0001, US-4.1 kriterie 3–4).
- [x] 1.3 Implementér citatverifikation med ADR-0004-normalisering og mapping af analyseresultat til fund; verificér unit tests for korrekt side, verificeret/ikke-verificeret status og begge fundtyper (US-4.1 kriterie 5, US-5.1 kriterie 4, ADR-0004).

## 2. Ollama, skema og prompt

- [x] 2.1 Opdatér `prompts/dokumentanalyse.schema.json` uden `dato`, og tilføj systemprompt med feltbeskrivelser, ordrette citater, sidemarkører og forklaringer af økonomiske konsekvenser; verificér at absolutte frister ikke kræver relative felter (US-4.1 kriterie 4, US-5.1 kriterie 1–2, ADR-0003, ADR-0010).
- [x] 2.2 Implementér API'ets Ollama-kald med adresse, model og kontekstvindue fra konfigurationen samt ADR-0010's modelparametre og skemaformat; estimér hele inputlængden før kald, afvis over grænsen uden afkortning med beskeden "Dokumentet indeholder for meget tekst til at kunne analyseres.", og verificér at Ollama ikke kaldes ved overskridelse. Tilføj en test af estimatet for et dokument på 15 sider med ca. 760 tegn pr. side inklusive den faktiske systemprompt, og dokumentér om det accepteres; hvis det afvises, skal margin og reserve afklares med projektejeren før prompten låses og må ikke justeres stiltiende (US-2.5 kriterie 3, ADR-0009, ADR-0010).
- [x] 2.3 Validér JSON-struktur, obligatoriske felter, typer og enumværdier i backend, og oversæt timeout, utilgængelig model og ugyldigt svar til den faste danske analysefejl; afvis også en relativ frist med kun `antal` eller kun `enhed`. Lad både analyseresultatet og ugyldig-svar-undtagelsen bære råsvaret til evaluering, og verificér med unit tests et gyldigt svar, ugyldigt JSON, skemabrud, enkeltstående `antal`/`enhed` samt at appen ikke logger eller gemmer råsvaret (US-2.5 kriterie 3, ADR-0009).
- [x] 2.4 Gør Ollama-timeout konfigurerbar med en standard på 15 minutter begrundet i ADR-0010's forventede svartid på 10–13 minutter; verificér med fake `HttpMessageHandler`, at timeout giver `Fejlet`, mens API-nedlukning efterlader analysen `IGang` (US-2.5 kriterie 3–4, ADR-0011).

## 3. Kø, lagring og visning

- [x] 3.1 Fjern `SimuleretDokumentAnalysator`, og registrér Ollama-analysatoren i alle miljøer; lad baggrundstjenesten hente sidetekster, analysere dem og gemme alle fund samt `Faerdig` i én transaktion, og verificér succesforløbet med en fake-analysator (US-2.5 kriterie 2, US-4.1 kriterie 1–4, US-5.1 kriterie 1–3, ADR-0001, ADR-0011).
- [x] 3.2 Sikr rollback af fund ved fejl eller annullering, gem `Fejlet` særskilt for modelrelaterede fejl, og log kun analysens id og fejltypen; verificér integrationstests for timeout, utilgængelig model, ugyldigt svar, afbrydelse og fravær af delvise fund uden Ollama. Verificér også, at overskridelse af kontekstvinduet giver `Fejlet` med beskeden "Dokumentet indeholder for meget tekst til at kunne analyseres." uden Ollama-kald (US-2.5 kriterie 3, ADR-0004).
- [ ] 3.3 Udvid API-svar og dokumentdetaljesiden med separate frist- og økonomifund, side, citat og verificeringsstatus; vis en tom-besked pr. fundtype og opdatér fundene via eksisterende statuspolling uden genindlæsning. Verificér scenarier for fund, tomt resultat og ikke-verificeret kilde (US-2.5 kriterie 2, US-4.1 kriterie 1–3 og 5, US-5.1 kriterie 1–4).
- [ ] 3.4 Ændr genanalysens bekræftelsestekst til "De eksisterende fund og de datoer, du har angivet for dem, slettes.", og slet efter bekræftelse kun den gamle analyse og dens fund; slet ikke datoer, som først indføres med US-4.3. Verificér integrationstest for annullering uden ændringer, bekræftelse med sletning og præcis ny dialogtekst (US-2.5 kriterie 9).

## 4. Evaluering og matchtest

- [ ] 4.1 Opret konsolprogrammet i `evaluering/`, der indlæser et angivet dokumentsæt med appens PDF-tekstudtræk, analysator og citatverifikation, håndterer manglende og `null`-felter ens og gemmer rå svar uden at logge dem; verificér med en unit test af et konstrueret ugyldigt svar, at råsvaret også gemmes, når JSON'en er ugyldig, og kør udviklingssættet for at verificere det almindelige forløb (ADR-0004, ADR-0006, ADR-0009).
- [ ] 4.2 Implementér deterministisk én-til-én-matchning efter længste fælles sammenhængende ordsekvens, 50 %-grænse, størst overlap og facit-id som tie-break; unit-test lige under og præcis 50 %, modelcitat der indeholder hele facitcitatet, to modelfund mod ét facitfund, grådig tildeling og tie-breaks. Navngiv testene efter den tekniske enhed og adfærd uden `US_`- eller `ADR_`-præfiks, fx `Matchning_AcceptererHalvtOverlap` og `Matchning_AfviserOverlapUnderHalvdelen`.
- [ ] 4.3 Generér rapport med fundne, oversete og falske fund pr. type, præcision, recall, korrekt side, andelen af verificerede citater af alle model-fund, korrekt fristtype, gyldige JSON-svar og svartid pr. dokument; medtag begrundelsen for overlappende `ikkeFund`. Verificér med en unit test af et konstrueret ugyldigt svar, at dokumentet tæller med i nævneren for gyldige svar, alle dokumentets facitfund tælles som oversete, og dokumentet ikke springes over; kør udviklingssættet for at verificere den almindelige rapport. Navngiv testen uden `US_`- eller `ADR_`-præfiks, fx `Evalueringsrapport_TaellerAlleFacitfundSomOverseteVedUgyldigtSvar`.

## 5. Promptudvikling

- [ ] 5.1 Agenten skriver første promptversion; projektejeren kører evalueringsprogrammet udelukkende på `evaluering/udviklingssaet/` og giver rapporten til agenten, som justerer prompten. Commit hver iteration, og verificér at alle promptændringer kan følges i commit-historikken uden at bruge testdata.

## 6. Samlet verifikation

- [ ] 6.1 Kør Release-build med `-warnaserror`, alle automatiske tests og sårbarhedstjek af pakker; verificér at alle kommandoer består, og at tests ikke kræver Ollama.
- [ ] 6.2 Kør manuel app-test mod udviklingssættet med Ollama startet, og gentag med Ollama stoppet; verificér fund, tomt resultat, citater, status og fast fejlbesked uden delvise fund. Projektejer gennemgår og afkrydser den manuelle test (US-2.5 kriterie 2–3, US-4.1 kriterie 1–5, US-5.1 kriterie 1–4).

## 7. Projektejerens promptlåsning og evaluering

- [ ] 7.1 Projektejeren låser committen med systemprompt, JSON-skema, modelparametre og opbygningen af teksten med sidemarkører med tagget `prompt-laast-v1`; verificér at alle fire dele findes i committen, og push tagget med `git push origin prompt-laast-v1`, før testsættet flettes ind.
- [ ] 7.2 Efter at tagget er pushet, fletter projektejeren testsættet ind og kører evalueringen præcis én gang; verificér at rapporten og de rå svar committes, og at evalueringen ikke ændrer promptversionen `prompt-laast-v1`.
