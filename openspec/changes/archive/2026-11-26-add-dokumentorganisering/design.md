# Design

## Context

Den eksisterende dokumentliste hentes samlet fra API'et, og
`DokumentDto` indeholder allerede navn og `DokumentKategori`. Upload,
dokumentdetaljer og overblik læser dokumentnavnet fra databasen. Den
eksisterende `DokumentService` håndhæver brugerafgrænsning for dokumentopslag,
og `DokumentApiTests` er den etablerede integrationstestklasse.

## Goals / Non-Goals

**Goals:**

- Holde kategorifilteret lokalt i klienten, så det eksisterende
  dokumentliste-endpoint og dets DTO'er forbliver uændrede.
- Genbruge den eksisterende dokumentservice, Refit-struktur,
  `DokumentFejlResponse` og integrationstest-infrastruktur.
- Opdatere eksisterende dokumentmetadata uden ændringer af EF-modellen,
  migrationer, PDF-indhold eller analyseflow.
- Gøre filterlogikken ren og statisk, så alle dens regler kan testes isoleret.
- Opdele tasks, så filteret kan bygges og testes uafhængigt af endpoint og
  dialog.

**Non-Goals:**

- Ingen redigering på dokumentdetaljesiden.
- Ingen download af PDF-filer.
- Ingen ændringer af `Dashboard.razor`, upload-flowet eller
  dokumentliste-endpointet.
- Ingen bUnit-tests; dialogens og filterets visning valideres manuelt.

## Decisions

- **Klientfilter med ren statisk klasse:** Dokumentlisten bevares som den
  komplette liste, mens en statisk filterklasse beregner den viste liste ud
  fra det valgte `DokumentKategori` eller "Alle dokumenter". Det undgår et
  ekstra API-kald og gør US-3.2's regler unit-testbare. Et API-filter blev
  fravalgt, fordi det ville ændre endpointet uden at være nødvendigt.

- **RadzenDropDown over dokumentlisten:** Filteret placeres på
  `Dokumenter.razor` med labelen "Dokumenttype" og valgene "Alle dokumenter"
  samt de syv kategorier. Filterkontrollen gengives kun, når den hentede
  dokumentliste ikke er tom. Den valgte værdi ligger i komponentens state og
  ændres ikke, når listen opdateres efter upload eller sletning, så valget
  bevares.

- **Ét PUT-endpoint for navn og kategori:** API'et får en samlet opdatering
  med `OpdaterDokumentRequest(string Navn, DokumentKategori Kategori)` og
  returnerer den opdaterede `DokumentDto`. Det holder navn og kategori
  atomiske i klientens redigering og undgår to delvist gennemførte kald.
  Separate endpoints blev fravalgt, fordi brugerfladen redigerer felterne i
  samme dialog.

- **Validering i service-laget:** Servicen trimmer navnet, afviser tomme
  resultater og afviser længder over 255 tegn med de fastlagte konstanter.
  Databasen ændres ikke, fordi grænsen er en forretningsregel og ikke en ny
  lagringsmodel. Kontrollen udføres efter trimning, og ens navne accepteres.
  En kategori, der ikke findes i `DokumentKategori`, afvises med "Den valgte
  dokumentkategori er ugyldig." som ved upload.

- **Eksisterende DTO'er bevares:** Den nye request-type placeres i
  `Byggevaernet.Shared`, mens `DokumentDto` og øvrige eksisterende response-
  og endpointtyper ikke ændres. Refit får én ny PUT-metode med
  `ApiResponse<DokumentDto>`.

- **Rækkeopdatering uden genindlæsning:** Ved succes erstattes den redigerede
  dokumentpost i klientens lokale liste med `DokumentDto` fra svaret. Ved 400
  bruges API'ets fejlbesked i dialogen; øvrige fejl bruger den fastlagte
  standardbesked og lader dialogen være åben.

- **Tests i eksisterende mønstre:** Filterklassen får unit tests med hvert
  filtervalg, nulstilling og tomt resultat. Endpointet dækkes i den
  eksisterende `DokumentApiTests` med integrationstests for omdøbning,
  kategori, trimning, ugyldige navne, grænselængder, brugerafgrænsning og
  navnets visning i detaljer og overblik. Manuel test dækker Radzen-dialogen
  og filterets synlige tilstande, fordi klienten ikke bruger bUnit.

## Risks / Trade-offs

- **[Risiko]** Filtervalget kan pege på en kategori, der ikke længere har
  dokumenter efter upload eller sletning. → Filtervalget bevares som krævet,
  og tom-tilstanden vises, indtil brugeren vælger "Alle dokumenter" eller en
  anden kategori.
- **[Risiko]** En succesfuld opdatering kan give en lokal liste, der ikke
  længere matcher det aktive filter. → Den lokale liste og den afledte viste
  liste beregnes igen fra endpointets svar uden at nulstille filtervalget.
- **[Risiko]** Klientens formular kan sende whitespace eller ugyldige
  længder. → API'et er den autoritative validering, og dialogen viser 400-
  beskeden uden at lukke.
- **[Trade-off]** Uden bUnit testes ikke dialogens markup automatisk. →
  Manuel test er en eksplicit fjerde task og dækker både filtervisning,
  redigering, valideringsfejl og fejltilstande.

## Migration Plan

Ingen database- eller EF-migration er nødvendig. Udrulningen består af
backend-endpointet og den kompatible klientændring; rollback er at rulle
klient og API tilbage til den tidligere version, uden dataomlægning.

