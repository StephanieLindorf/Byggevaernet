# ADR-0009: Lokal sprogmodel via Ollama

**Status:** Vedtaget
**Dato:** 2026-10-01
**Relaterede user stories:** US-2.1, US-2.5, US-4.1, US-5.1
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.
**Ændrer:** ADR-0007, punkt 4 (API-nøgle)

## Kontekst
Systemet analyserer byggedokumenter, der indeholder personoplysninger og private økonomiske forhold. Projektbeskrivelsen angiver Hugging Face som platform for generativ AI, men lægger sig ikke fast på, om modellen afvikles hos en udbyder eller lokalt.

Udviklingsmaskinen har 32 GB RAM og et grafikkort med 4 GB hukommelse. Det begrænser, hvor store modeller der kan afvikles med acceptabel svartid.

## Beslutning
Sprogmodellen afvikles lokalt via Ollama og kaldes udelukkende fra API'et over Ollamas HTTP-API.

1. **Konfiguration:** Ollamas adresse, modelnavn og kontekstvinduets størrelse angives i konfigurationen. Der er ingen hemmeligheder, og punkt 4 i ADR-0007 om API-nøgle bortfalder. Princippet om, at klienten aldrig kalder sprogmodellen direkte, gælder fortsat.
2. **Kontekstvindue:** Kontekstvinduets størrelse sættes eksplicit i hvert kald. Før kaldet estimeres dokumentets længde, og overstiger den vinduet, afvises analysen med en besked til brugeren. Tekst må aldrig afkortes uden brugerens viden.
3. **Struktureret output:** Kaldet medsender JSON-skemaet i `prompts/`. Svaret valideres desuden i backend, fordi en lille model kan afvige fra skemaet.
4. **Modelversion:** Modellen angives med fast tag, så evalueringsresultater kan reproduceres.

Valget af konkret model træffes i en separat ADR efter evaluering. Kandidaterne er qwen3.5:2b og qwen3.5:9b.

## Alternativer
- **Hostet model via Hugging Face eller anden udbyder:** fravalgt, fordi brugerens dokumenter så sendes til en tredjepart, og fordi systemet bliver afhængigt af netværk, kvoter og udbyderens vilkår. Fordelen ville være adgang til større og bedre modeller.

## Konsekvenser
**Positive**
- Dokumenterne forlader aldrig maskinen.
- Ingen driftsomkostninger eller kvotebegrænsninger.
- Modelversionen kan låses, så resultater kan reproduceres.

**Negative / accepterede risici**
- Afviger fra projektbeskrivelsens teknologistak. Afvigelsen meddeles underviser.
- Med 4 GB grafikhukommelse må større modeller delvist afvikles på CPU. Analysen kan tage fra sekunder til minutter, hvilket understreger behovet for analysestatus (US-2.5).
- Små modellers kvalitet på dansk juridisk tekst er usikker og skal måles mod testsættets facit.
- Demoen og evalueringsresultaterne er knyttet til udviklingsmaskinens hardware.
