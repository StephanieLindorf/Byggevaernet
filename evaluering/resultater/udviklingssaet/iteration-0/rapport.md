# Evalueringsrapport

- Tidspunkt: 2026-11-23 08:39:18 +01:00
- Model: qwen3.5:4b
- Kontekstvindue: 16384
- Temperatur: 0
- Think: False
- Systemprompt SHA-256: 1a53efe078975e5ca929945c01160650003c0303dee54560c6e6bada4cd63aa8
- Skema SHA-256: 68370232b4aad2e4d0a2aee74e00d127b7cff08f54f79d55c00e9d3bc3d6e993

## Målinger pr. fundtype

| Fundtype | Fundne | Oversete | Falske | Præcision | Recall |
| --- | ---: | ---: | ---: | ---: | ---: |
| Frister | 5 | 1 | 1 | 5/6 (83,3 %) | 5/6 (83,3 %) |
| Økonomiske forhold | 7 | 3 | 2 | 7/9 (77,8 %) | 7/10 (70,0 %) |

## Øvrige målinger

- Korrekt side: 12/12 (100,0 %)
- Verificerede citater: 15/15 (100,0 %)
- Korrekt fristtype: 5/5 (100,0 %)
- Dokumenter med gyldigt svar: 2/2 (100,0 %)

| Udfald | Antal |
| --- | ---: |
| Gyldigt | 2 |
| UgyldigtSvar | 0 |
| Timeout | 0 |
| KontekstOverskredet | 0 |

## Pr. dokument

| Dokument | Udfald | Svartid (sek.) | Modelfund | Fundne | Oversete | Falske |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 01_aftale_badevaerelse | Gyldigt | 88,7 | 8 | 6 | 2 | 2 |
| 02_laanetilbud | Gyldigt | 75,7 | 7 | 6 | 2 | 1 |

## Oversete fund

| Dokument | Facit-id | Fundtype | Side |
| --- | --- | --- | ---: |
| 01_aftale_badevaerelse | B1 | Frister | 1 |
| 01_aftale_badevaerelse | B6 | Økonomiske forhold | 2 |
| 02_laanetilbud | L1 | Økonomiske forhold | 1 |
| 02_laanetilbud | L2 | Økonomiske forhold | 1 |

## Falske fund

| Dokument | Fundtype | Side | Citat | Verificeret | Begrundelse |
| --- | --- | ---: | --- | --- | --- |
| 01_aftale_badevaerelse | Frister | 2 | Fejl og mangler skal meddeles firmaet inden rimelig tid, efter at de er opdaget. | Ja | Intet tidsrum, så fristen kan ikke angives med antal og enhed. |
| 01_aftale_badevaerelse | Økonomiske forhold | 2 | Restbeløbet betales ved arbejdets afslutning. | Ja |  |
| 02_laanetilbud | Økonomiske forhold | 2 | I skal løbende sende os en opgørelse over afholdte og forventede byggeudgifter, så vi kan følge med i byggeriets økonomi. | Ja |  |
