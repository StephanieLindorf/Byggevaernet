# Tasks

## 1. Analysemodel og lagring

- [x] 1.1 Tilføj `Analyse` og den delte statusenum samt relationen med højst én analyse pr. `Dokument` (US-2.5 kriterie 1, 4, 5, 6, 7 og 9); verificér relation, statusværdier og kaskadesletning med databasetests.
- [x] 1.2 Opret EF Core-migrationen for Analyse (US-2.5 kriterie 1); verificér med Release-build og `dotnet ef database update --project src\Byggevaernet.Api --startup-project src\Byggevaernet.Api` mod den lokale SQL Server, ikke SQLite-testdatabasen.

## 2. Kø, analysator og genoprettelse

- [x] 2.1 Definér analysatorgrænsefladen, registrér simuleringen kun i `Development`, og placér fake'en i testprojektet, hvor testopsætningen registrerer den (US-2.5 kriterie 1 og 3); verificér, at den simulerede analysator ikke registreres i `Testing`.
- [x] 2.2 Implementér oprettelse og sekventiel afvikling af analyser fra køen i separat scope pr. analyse (US-2.5 kriterie 1 og 5); brug en fake, der holdes tilbage, indtil testen slipper den, og verificér uden faste ventetider, at den første analyse er `IGang`, mens den næste står som `Afventer`, hvorefter begge afvikles i rækkefølge.
- [x] 2.3 Implementér statusopdatering til `IGang`, `Faerdig` eller `Fejlet` samt gemning af en forståelig fejlbesked ved generel fejl (US-2.5 kriterie 3); verificér med unit tests, at fejl kan startes igen uden bekræftelseskrav.
- [x] 2.4 Implementér opstartsgenoprettelse, der før API'et modtager requests sætter `IGang` til `Fejlet` med ADR-0011's præcise besked og lægger `Afventer` tilbage i køen i oprettelsesrækkefølge (US-2.5 kriterie 4 og 6); verificér med integrationstest af genstart, status og rækkefølge.

## 3. API og dokumentdetaljeside

- [ ] 3.1 Tilføj brugerbeskyttede API-operationer til at starte en analyse og hente dens status (US-2.5 kriterie 1, 7 og 8); verificér med integrationstests, at egne dokumenter kan analyseres, aktive analyser afvises, ikke-analyserbare dokumenter afvises, og andre brugeres dokumenter ikke kan tilgås.
- [ ] 3.2 Udvid Shared DTO'er, Refit-interface og `/dokumenter/{id}`, så status vises som "Afventer", "I gang", "Færdig" eller "Fejlet", fejlbesked vises, og status hentes periodisk indtil terminal status (US-2.5 kriterie 1, 3, 4 og 5); verificér klientens build og statusforløbet manuelt.
- [ ] 3.3 Vis årsagen og deaktivér start for `Scannet` og `ForLang` på detaljesiden (US-2.5 kriterie 8); verificér begge analysegrundlag manuelt med dokumenter, der er uploadet via testmiljøet.
- [ ] 3.4 Tilføj Radzen-bekræftelsesdialog ved erstatning af en `Faerdig` analyse (US-2.5 kriterie 9); verificér med integrationstest, at en bekræftet start erstatter den færdige analyse, og verificér manuelt i klienten, at annullering ikke starter en ny analyse og bevarer den eksisterende uændret.
- [ ] 3.5 Gør genstart af en `Fejlet` analyse direkte mulig uden bekræftelsesdialog, og erstat den fejlede analyse ved genstart (US-2.5 kriterie 3); verificér med integrationstest, at en ny analyse oprettes uden bekræftelseskrav.

## 4. Samlet verifikation

- [ ] 4.1 Kør `dotnet build Byggevaernet.slnx --configuration Release -warnaserror`, `dotnet test` og `dotnet list Byggevaernet.slnx package --vulnerable --include-transitive`; verificér at Release-buildet er uden advarsler, alle tests består, og sårbarhedstjekket er gennemgået.
- [ ] 4.2 Kør `dotnet ef database update --project src\Byggevaernet.Api --startup-project src\Byggevaernet.Api` mod den lokale SQL Server, og gennemfør de manuelle flows mod alle inkluderede acceptkriterier, herunder genstart af API'et under en analyse; krydses af af projektejer.
