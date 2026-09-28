# ADR-0005: Radzen som UI-komponentbibliotek

**Status:** Vedtaget
**Dato:** 2026-09-28
**Relaterede user stories:** US-2.2, US-3.2, US-4.2, US-11.2
**Tilblivelse:** Udarbejdet i sparring med AI (Claude); beslutning truffet af projektejer.

## Kontekst
Systemet kræver datatunge visninger: dokumentlister med filtrering (US-3.2), overblik over fund (US-11.2), tidslinje over frister (US-4.2) og bekræftelsesdialoger ved sletning. At bygge disse komponenter fra bunden i ren Blazor er tidskrævende og flytter fokus fra projektets kerne: AI-baseret dokumentanalyse.

Radzen indgår desuden som selvvalgt toningsområde (10 ECTS). På uddannelsen er der undervist i ren Blazor, men ikke i Radzen. Projektejer har erfaring med Radzen fra et studiejob med client-server-arkitektur.

## Beslutning
Radzen Blazor Components anvendes som UI-komponentbibliotek i frontend.

## Alternativer
- **Ren Blazor (uden komponentbibliotek):** fravalgt, fordi datagrid, filtrering og dialoger skal bygges manuelt, hvilket flytter tid fra projektets kerne.

Andre komponentbiblioteker er ikke undersøgt. Valget er truffet ud fra læringsmålet (Radzen som toningsområde) og eksisterende erfaring, ikke ud fra en sammenlignende vurdering af biblioteker.

## Konsekvenser
**Positive**
- Færdige komponenter (fx DataGrid, Dialog) reducerer implementeringstiden.
- Tidligere erfaring mindsker risikoen for, at UI blokerer projektet.

**Negative / accepterede risici**
- Afhængighed af et tredjepartsbibliotek og dets opdateringer.
- Eksisterende erfaring betyder, at læringsudbyttet skal dokumenteres konkret: hvilke komponenter og teknikker er nye i forhold til tidligere erfaring.
- Licensvilkår verificeres ved installation.
