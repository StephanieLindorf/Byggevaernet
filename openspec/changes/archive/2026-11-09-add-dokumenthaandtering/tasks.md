# Tasks

## 1. Datamodel og PDF-behandling

- [x] 1.1 Tilføj `Dokument`, `DokumentFil`, `Side`, `DokumentKategori` og `Analysegrundlag` med relationer og kaskadesletning i API'ets EF Core-model; opret migration og verificér relationerne med SQLite-integrationstest for ADR-0008.
- [x] 1.2 Tilføj PdfPig i API'et og implementér serverbaseret PDF-validering, sidetal og sidetekstudtræk samt klassifikation (`ForLang` over 15 sider, ellers `Scannet` ved gennemsnit under 20 ikke-blanke tegn pr. side, ellers `Analyserbar`); verificér med unit tests, der genererer PDF'er i testkoden, inkl. grænserne 15/16 sider og 19/20 tegn pr. side (US-2.1 kriterie 4, ADR-0002 og ADR-0010).

## 2. API og persistens

- [x] 2.1 Implementér upload til brugerens byggeprojekt med servergrænse på 20.971.520 bytes (20 MB), gyldig PDF-kontrol, lagring af bytes og sidetekst samt den valgte kategori eller `Andet`, når ingen vælges; verificér med integrationstests succes for gyldig fil, kategori med og uden valg og tydelige fejl for ugyldig fil og fil over grænsen (US-2.1 kriterie 1–3, US-3.1 kriterie 1 og 3).
- [x] 2.2 Implementér dokumentliste og metadataforespørgsel, så listen kun henter dokumentmetadata og returnerer brugerens egne dokumenter eller en tom liste; verificér begge resultater med integrationstests (US-2.2 kriterie 1–2).
- [x] 2.3 Implementér dokumentdetaljer med uploaddato, filstørrelse og `DokumentKategori`; verificér response-data for et uploadet dokument med en integrationstest (US-2.4 kriterie 1).
- [x] 2.4 Implementér permanent sletning af dokument, PDF-bytes og sidetekst gennem databasens kaskader; verificér med integrationstests sletningen, og at en anden brugers dokument ikke kan slettes eller hentes ved at indsætte dets id. Tests af brugeradskillelse navngives `<Enhed>_<ForventetAdfaerd>` (US-2.3 kriterie 1, ADR-0008 og sikkerhedskrav).

## 3. Klient og brugerflow

- [x] 3.1 Genbrug DTO'erne i Shared fra sektion 2; upload er multipart og har ingen request-DTO. Flyt uploadgrænsen på 20.971.520 bytes til en navngiven konstant i Shared, som både API og klient bruger. Tilføj Refit-dokument-API og klientregistrering efter eksisterende mønstre; verificér at løsningen bygger, og at eksisterende tests består uændret (US-2.1 kriterie 1–4, US-2.2 kriterie 1–2, US-2.3 kriterie 1 og US-2.4 kriterie 1).
- [x] 3.2 Implementér uploadformular med PDF-fil og valgfrit valg fra de syv `DokumentKategori`-værdier. Klienten afviser filer over 20 MB før upload med en dansk besked om grænsen. Afviste uploads (ikke PDF, over 20 MB) vises som fejl. Gemte dokumenter med `ForLang` eller `Scannet` vises som en besked om, at dokumentet er gemt, men ikke kan analyseres, og hvorfor. Verificeres manuelt af projektejer (US-2.1 kriterie 1–4, US-3.1 kriterie 1 og 3).
- [x] 3.3 Implementér Radzen-dokumentliste på `/dokumenter` med tom tilstand og en detaljeside `/dokumenter/{id}`, der viser uploaddato, filstørrelse og kategori under etiketten "Dokumenttype". Formateringen af filstørrelse og kategoriernes danske visningsnavne verificeres med unit tests; siderne verificeres manuelt af projektejer (US-2.2 kriterie 1–2 og US-2.4 kriterie 1).
- [x] 3.4 Implementér sletning fra en knap på hver række i dokumentlisten med Radzen-bekræftelsesdialog, hvor bekræftelse sletter dokumentet og opdaterer listen, mens annullering, også ved lukning af dialogen, ikke kalder sletteoperationen. Verificeres manuelt af projektejer (US-2.3 kriterie 1–2).
- [x] 3.5 Tilføj en sidemenu med Radzen i `MainLayout` med punkterne "Dashboard" og "Dokumenter" og en "Log ud"-knap nederst. Log ud flyttes fra Dashboard til menuen. Login og Opret konto bruger et separat layout uden menu. Menuen viser ikke "Konto", før der findes en kontoside. Verificeres manuelt af projektejer.

## 4. Samlet verifikation

- [x] 4.1 Kør `dotnet build Byggevaernet.slnx --configuration Release -warnaserror` og `dotnet test`; verificér at løsningen bygger uden advarsler, og at alle tests består uden SQL Server/LocalDB.
- [x] 4.2 Gennemfør de manuelle UI-flows mod alle inkluderede acceptkriterier: upload (gyldig, ikke-PDF, over 20 MB, over 15 sider, scannet, med og uden kategori), liste med og uden dokumenter, detaljevisning samt sletning med bekræftelse og annullering. Kontrollér desuden navigation via sidemenuen, at Login og Opret konto vises uden menu, og at log ud fra menuen virker. Krydses af af projektejer.