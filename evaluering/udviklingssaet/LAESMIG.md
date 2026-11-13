# Udviklingssæt til prompten

Udviklingssættet bruges til at udvikle og afprøve prompten til dokumentanalysen i `add-dokumentanalyse`. Det må bruges frit under udviklingen, også af AI-agenten.

Testsættet til evalueringen ligger adskilt på branchen `testsaet` (#59) og må **ikke** bruges til at udvikle prompten.

## Indhold

| Dokument | Sider | Frister | Økonomiske forhold | Dækker især |
|---|---|---|---|---|
| `01_aftale_badevaerelse` | 2 | 4 | 4 | Frister i hverdage, arbejdsdage og måneder før en hændelse; en dato med ugedag |
| `02_laanetilbud` | 2 | 2 | 6 | Renter, provision og gebyrer i procent og kroner; en relativ frist i måneder efter en hændelse |

For hvert dokument findes `.txt`, `.pdf` (lavet af `generer_pdf.py`) og `.forventet.json` med de forventede fund i samme format som testsættets facit.

## Tilblivelse

- Dokumenterne er konstrueret til formålet. Alle parter, adresser og beløb er opdigtede.
- Teksterne er udkast skrevet af Claude (Anthropic). De forventede fund er gennemgået og godkendt af Stephanie Lindorf.
- Forventningerne er mindre grundige end testsættets facit og bruges kun til at se, om en ændring af prompten forbedrer resultatet.
- Udviklingssættet er færdigt, før prompten udvikles, og ændres ikke undervejs.

## Kendt begrænsning

Udviklingssættet og testsættet er skrevet af samme forfatter. Formuleringerne er forskellige, men stilen ligner. En prompt, der klarer udviklingssættet godt, kan derfor have en lille fordel på testsættet sammenlignet med rigtige byggedokumenter.

## Generér PDF'erne igen

```text
pip install reportlab
python generer_pdf.py
```
