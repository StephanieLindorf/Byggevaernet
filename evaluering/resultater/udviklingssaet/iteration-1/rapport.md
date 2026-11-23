# Evalueringsrapport

- Tidspunkt: 2026-11-23 10:07:37 +01:00
- Model: qwen3.5:4b
- Kontekstvindue: 16384
- Temperatur: 0
- Think: False
- Systemprompt SHA-256: 2ce359eb230db3d902688cbfdd5617105ee10860f5355b3868a786ac92eb5c0b
- Skema SHA-256: 68370232b4aad2e4d0a2aee74e00d127b7cff08f54f79d55c00e9d3bc3d6e993

## Målinger pr. fundtype

| Fundtype | Fundne | Oversete | Falske | Præcision | Recall |
| --- | ---: | ---: | ---: | ---: | ---: |
| Frister | 2 | 4 | 0 | 2/2 (100,0 %) | 2/6 (33,3 %) |
| Økonomiske forhold | 6 | 4 | 0 | 6/6 (100,0 %) | 6/10 (60,0 %) |

## Øvrige målinger

- Korrekt side: 8/8 (100,0 %)
- Verificerede citater: 8/8 (100,0 %)
- Korrekt fristtype: 2/2 (100,0 %)
- Dokumenter med gyldigt svar: 1/2 (50,0 %)

| Udfald | Antal |
| --- | ---: |
| Gyldigt | 1 |
| UgyldigtSvar | 1 |
| Timeout | 0 |
| KontekstOverskredet | 0 |

## Pr. dokument

| Dokument | Udfald | Svartid (sek.) | Modelfund | Fundne | Oversete | Falske |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 01_aftale_badevaerelse | UgyldigtSvar | 114,7 | 0 | 0 | 8 | 0 |
| 02_laanetilbud | Gyldigt | 76,3 | 8 | 8 | 0 | 0 |

## Oversete fund

| Dokument | Facit-id | Fundtype | Side |
| --- | --- | --- | ---: |
| 01_aftale_badevaerelse | B1 | Frister | 1 |
| 01_aftale_badevaerelse | B2 | Frister | 1 |
| 01_aftale_badevaerelse | B3 | Frister | 1 |
| 01_aftale_badevaerelse | B4 | Frister | 1 |
| 01_aftale_badevaerelse | B5 | Økonomiske forhold | 2 |
| 01_aftale_badevaerelse | B6 | Økonomiske forhold | 2 |
| 01_aftale_badevaerelse | B7 | Økonomiske forhold | 2 |
| 01_aftale_badevaerelse | B8 | Økonomiske forhold | 2 |

## Falske fund

| Dokument | Fundtype | Side | Citat | Verificeret | Begrundelse |
| --- | --- | ---: | --- | --- | --- |
