# Tasks

## 1. Filter på dokumenttype (US-3.2) i klienten

- [x] 1.1 Opret den rene statiske filterklasse i klienten, og integrér den på `Dokumenter.razor` med RadzenDropDown-labelen "Dokumenttype", valgene "Alle dokumenter" og de syv dokumentkategorier, kun når dokumentlisten ikke er tom; visningen og bevarelsen af filtervalget efter upload og sletning verificeres manuelt i 4.1 (US-3.2 kriterie 1-3).
- [x] 1.2 Tilføj unit tests for filterklassens standardvalg, hver dokumentkategori, "Alle dokumenter" og tomt resultat; kør den fulde testkørsel og registrér antal bestået, fejlet og sprunget over, før tasken afkrydses.

## 2. Endpoint til opdatering af navn og kategori (US-3.3, US-3.1 kriterie 2) med integrationstests

- [x] 2.1 Tilføj `OpdaterDokumentRequest(string Navn, DokumentKategori Kategori)` i Shared, en PUT-metode i `IDokumentApi` og endpoint/service-logik for `PUT /api/dokumenter/{id}`, som returnerer den opdaterede `DokumentDto`, bevarer eksisterende endpoints og håndhæver brugerafgrænsning; verificér 200, 400 med `DokumentFejlResponse` og 404-adfærd.
- [x] 2.2 Implementér servicevalidering med trimning, "Navnet må ikke være tomt.", "Navnet må højst være 255 tegn.", "Den valgte dokumentkategori er ugyldig." for en kategori uden for `DokumentKategori`, maksimal længde på 255 tegn og tilladte ens navne uden EF-model- eller migrationsændringer; verificér at kun det trimmede navn og den nye kategori gemmes.
- [x] 2.3 Udvid den eksisterende `DokumentApiTests` med integrationstests for omdøbning, kategoriskift, trimning, tomt navn, navn med kun mellemrum, 255 og 256 tegn, ugyldig kategori, andre brugeres dokumenter samt det nye navn i dokumentdetaljer og overblik (US-3.1 kriterie 2 og US-3.3 kriterie 1-2); kør den fulde testkørsel og registrér antal bestået, fejlet og sprunget over, før tasks afkrydses.

## 3. Dialogen "Redigér dokument" på Dokumenter.razor

- [x] 3.1 Tilføj knappen "Redigér" i kolonnen "Handlinger" og Radzen-dialogen "Redigér dokument" med felterne "Navn" og "Dokumenttype", de aktuelle dokumentværdier samt knapperne "Gem" og "Annuller"; verificér at redigering kun kan startes fra dokumentlisten.
- [x] 3.2 Kald PUT-endpointet fra dialogen, luk ved succes, erstat den redigerede række med svaret uden at hente listen igen, vis ingen succesbesked, behold dialogen åben med API-beskeden ved 400 og vis "Dokumentet kunne ikke gemmes. Prøv igen." ved andre fejl; kør den fulde testkørsel og registrér antal bestået, fejlet og sprunget over.
- [x] 3.3 Ret klientens JSON-serialisering, fundet under manuel test 4.2 (række 4: PUT fra dialogen gav 400, fordi Refit som standard sender `DokumentKategori` som tekst, mens API'et forventer tal): tilføj først en integrationstest i `DokumentApiTests`, der kalder `OpdaterAsync` gennem den Refit-genererede `IDokumentApi` med den indloggede testklient, et navn med "æ" og kategorien Kontrakt, og kør den rød med Refit's standardindstillinger; saml derefter Refit-indstillingerne med `JsonSerializerDefaults.Web` i én metode i klienten, brug den for begge Refit-klienter i `Program.cs` og i testen, uden ændringer i API'et; kør den fulde testkørsel og registrér antal bestået, fejlet og sprunget over.

## 4. Manuel test, som projektejeren udfører og krydser af

- [ ] 4.1 Gennemfør og afkryds manuel test af filterets label, alle valgmuligheder, standardvisning, tom-tilstand og bevarelse efter upload og sletning (US-3.2 kriterie 1-3), og kontrollér at tom dokumentliste fortsat viser den eksisterende besked uændret.
- [ ] 4.2 Gennemfør og afkryds manuel test af dialogens felter, aktuelle værdier, kategoriskift, navneomdøbning, trimning, valideringsfejl, fejlbeskeder, "Annuller", rækkeopdatering uden genindlæsning og at et dokument, der får en anden kategori under et aktivt filter, forsvinder fra visningen, mens filtervalget bevares (US-3.1 kriterie 2 og US-3.3 kriterie 1-2), herunder kontrol af det nye navn på dokumentdetaljesiden og i overblikket.
