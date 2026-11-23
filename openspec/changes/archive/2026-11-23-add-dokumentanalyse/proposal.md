# Proposal

## Why

Husbyggere har brug for at finde frister og økonomiske forhold i byggedokumenter med kildehenvisninger, der kan kontrolleres. Den eksisterende analyse køres endnu af en simuleret analysator; AI-funktionaliteten skal derfor implementeres og evalueres isoleret fra deterministisk dato- og UI-funktionalitet efter ADR-0006.

## What Changes

- Implementér dokumentanalysen, så den modtager hele dokumentets tekst side for side med `[SIDE n]`-markører i ét kald og returnerer frister og økonomiske forhold.
- Verificér hvert fund mod sideteksten efter ADR-0004, og gem alle fund sammen med status `Faerdig` atomisk, så fejl eller annullering aldrig efterlader delvise fund.
- Erstat den simulerede analysator med Ollama-analysatoren i alle miljøer. Følg ADR-0009 og ADR-0010 med konfiguration af adresse, model og kontekstvindue, eksplicitte modelparametre, JSON-skema, backend-validering og afvisning af dokumenter, der estimeres til at overskride kontekstvinduet.
- Fjern `dato` fra analyseskemaet, beskriv felterne i systemprompten, og bed om økonomiske forklaringer, der beskriver konsekvensen for husbyggeren.
- Vis frister og økonomiske forhold som separate fund med citat, side og verificeringsstatus; vis en tydelig besked for hver fundtype, når ingen fund er fundet.
- Ved timeout, utilgængelig sprogmodel eller ugyldigt svarformat sættes analysen til `Fejlet` med en fast dansk besked. Log fejltypen uden dokumentindhold.
- Ændr bekræftelsesdialogens tekst til "De eksisterende fund og de datoer, du har angivet for dem, slettes.", men slet i denne change kun den gamle analyse og dens fund. Datoer findes først efter US-4.3.
- - Tilføj et konsolprogram i `evaluering/`, der bruger appens tekstudtræk, analysator og citatverifikation og sammenligner analyser med `.facit.json`-facit. Rapportér pr. fundtype fundne, oversete og falske fund, præcision og recall samt korrekt side, verificerede citater, korrekt fristtype, gyldige JSON-svar og svartid pr. dokument, og gem modellens rå svar.
- Udvikl prompten udelukkende mod `evaluering/udviklingssaet/`. Afprøv evalueringsprogrammet på dette sæt før låsning. Projektejeren låser systemprompt, skema, modelparametre og sidemarkøropbygning med tagget `prompt-laast-v1` og udfører den senere evaluering mod testsættet.
- Ændr den interne `IDokumentAnalysator`, så den modtager den samlede dokumenttekst med sidemarkører og returnerer fund i stedet for at modtage et analyse-id og selv at fuldføre analysen.

## Capabilities

### New Capabilities

- `deadlines-tidsfrister`: AI-identificerede absolutte og relative frister med fristtype, hændelse, antal, enhed, side og citat, uden datofelter.
- `oekonomiske-forhold`: AI-identificerede økonomiske forhold med forklaring, side og citat.

### Modified Capabilities

- `dokumenthaandtering`: Fuldførelse af analyse med atomisk lagring af fund, modelspecifik fejlhåndtering samt sletning af fund med den ændrede bekræftelsestekst ved genanalyse.

## Impact

- Berører `Byggevaernet.Api` (analysator, køens baggrundstjeneste, datamodel, Ollama-integration og API), `Byggevaernet.Client` (visning af fund og bekræftelsesdialog), `Byggevaernet.Shared` (fund-DTO'er), `prompts/` og `evaluering/`.
- Automatiske tests bruger en fake-analysator og kræver ikke Ollama. Matchlogikken til evaluering unit-testes.
- Testsættet må ikke påvirke prompten. Efter låsningen fletter projektejeren testsættet ind og kører evalueringen én gang; promptlåsning og evalueringerne udføres af projektejeren.
- Dækker US-4.1 kriterie 1–5, US-5.1 kriterie 1–4 og US-2.5 kriterie 2, sprogmodelrelaterede fejl i kriterie 3 samt kriterie 9 for sletning af fund. Følger ADR-0001, ADR-0003, ADR-0004, ADR-0006, ADR-0009, ADR-0010 og ADR-0011.

## Uden for scope

- Aflæsning, beregning eller manuel indtastning af fristdatoer (US-4.2 og US-4.3), samt oversigt og tidslinje over frister. Datoer findes først efter US-4.3.
- US-5.2 er kun forberedt: den AI-genererede forklaring gemmes og vises med etiketten "AI-forklaring". US-5.2 kriterie 1 hører til en senere change.
