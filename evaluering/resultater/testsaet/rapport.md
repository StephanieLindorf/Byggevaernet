# Evalueringsrapport

- Tidspunkt: 2026-11-23 13:44:19 +01:00
- Model: qwen3.5:4b
- Kontekstvindue: 16384
- Temperatur: 0
- Think: False
- Systemprompt SHA-256: 1a53efe078975e5ca929945c01160650003c0303dee54560c6e6bada4cd63aa8
- Skema SHA-256: 68370232b4aad2e4d0a2aee74e00d127b7cff08f54f79d55c00e9d3bc3d6e993

## Målinger pr. fundtype

| Fundtype | Fundne | Oversete | Falske | Præcision | Recall |
| --- | ---: | ---: | ---: | ---: | ---: |
| Frister | 7 | 3 | 0 | 7/7 (100,0 %) | 7/10 (70,0 %) |
| Økonomiske forhold | 3 | 11 | 1 | 3/4 (75,0 %) | 3/14 (21,4 %) |

## Øvrige målinger

- Korrekt side: 10/10 (100,0 %)
- Verificerede citater: 11/11 (100,0 %)
- Korrekt fristtype: 7/7 (100,0 %)
- Dokumenter med gyldigt svar: 2/3 (66,7 %)

| Udfald | Antal |
| --- | ---: |
| Gyldigt | 2 |
| UgyldigtSvar | 1 |
| Timeout | 0 |
| KontekstOverskredet | 0 |

## Pr. dokument

| Dokument | Udfald | Svartid (sek.) | Modelfund | Fundne | Oversete | Falske |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 01_entreprisekontrakt | Gyldigt | 126,8 | 10 | 10 | 2 | 0 |
| 02_tilbud | UgyldigtSvar | 107,7 | 0 | 0 | 12 | 0 |
| 03_byggebeskrivelse | Gyldigt | 21,2 | 1 | 0 | 0 | 1 |

## Oversete fund

| Dokument | Facit-id | Fundtype | Side |
| --- | --- | --- | ---: |
| 01_entreprisekontrakt | K1 | Økonomiske forhold | 1 |
| 01_entreprisekontrakt | K6 | Økonomiske forhold | 2 |
| 02_tilbud | T1 | Økonomiske forhold | 1 |
| 02_tilbud | T2 | Økonomiske forhold | 1 |
| 02_tilbud | T3 | Økonomiske forhold | 1 |
| 02_tilbud | T4 | Økonomiske forhold | 1 |
| 02_tilbud | T5 | Økonomiske forhold | 2 |
| 02_tilbud | T6 | Økonomiske forhold | 2 |
| 02_tilbud | T7 | Økonomiske forhold | 2 |
| 02_tilbud | T8 | Økonomiske forhold | 2 |
| 02_tilbud | T9 | Frister | 2 |
| 02_tilbud | T10 | Frister | 2 |
| 02_tilbud | T11 | Økonomiske forhold | 2 |
| 02_tilbud | T12 | Frister | 2 |

## Falske fund

| Dokument | Fundtype | Side | Citat | Verificeret | Begrundelse |
| --- | --- | ---: | --- | --- | --- |
| 03_byggebeskrivelse | Økonomiske forhold | 1 | Tagstenene har 30 års produktgaranti fra producenten. | Ja | En garanti fra producenten, ikke en frist eller en udgift for husbyggeren. |
