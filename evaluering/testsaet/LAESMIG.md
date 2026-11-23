# Testsæt til evaluering af AI-analysen

Testsættet måler, hvor præcist sprogmodellen (ADR-0010) identificerer frister og økonomiske forhold i danske byggedokumenter. Formål, målinger og kendte begrænsninger er beskrevet i issue #59.

## Indhold

| Dokument | Sider | Frister | Økonomiske forhold | Ikke-fund | Tester især |
|---|---|---|---|---|---|
| `01_entreprisekontrakt` | 3 | 7 | 5 | 5 | Absolutte og relative frister i dage, uger, måneder og arbejdsdage; en dato, koden ikke kan aflæse (uge 34) |
| `02_tilbud` | 2 | 3 | 9 | 3 | Økonomiske forhold med og uden beløb; datoer i forskellige formater |
| `03_byggebeskrivelse` | 2 | 0 | 0 | 3 | At modellen ikke finder frister eller økonomiske forhold, der ikke findes |

For hvert dokument findes:

- `.txt`: teksten med sideskift markeret som `--- Side N ---`.
- `.pdf`: lavet af `generer_pdf.py` ud fra tekstfilen. Hver side i tekstfilen bliver præcis én side i PDF'en.
- `.facit.json`: facit med fund og ikke-fund.

## Tilblivelse

- Dokumenterne er konstrueret til formålet; de er aldrig egne byggedokumenter. Alle parter, adresser og beløb er opdigtede.
- Teksterne er udkast skrevet af Claude (Anthropic) og gennemgået af Stephanie Lindorf.
- Den overordnede plan for indholdet, dvs. hvilke typer fund og grænsetilfælde hvert dokument skulle indeholde, blev aftalt på forhånd. Facit er annoteret af Stephanie Lindorf ved gennemlæsning af de færdige tekster, uden Claudes liste over de konkrete fund, der var lagt ind. Efter annoteringen blev facit sammenholdt med de tilsigtede fund, og uenighederne blev afgjort af Stephanie Lindorf.
- Facit er annoteret og committet, før modellen er kørt på dokumenterne. Testsættet ligger på branchen `testsaet` og flettes først ind, når prompten i `add-dokumentanalyse` er låst, så prompten ikke kan tilpasses testsættet.

## Format for facit

- `fund`: hvert fund har `id`, `fundtype` (`frist` eller `oekonomi`), `side` og ordret `citat`. Frister har desuden `fristtype` (`absolut` eller `relativ`), og relative frister har `haendelse`, `antal` og `enhed` med samme værdier som `prompts/dokumentanalyse.schema.json`.
- `ikkeFund`: sætninger, der er vurderet til ikke at være fund, med en begrundelse. Finder modellen dem, tæller de som falske fund.

## Grænsetilfælde

- `K4` (uge 34, 2027) er en absolut frist, som koden ikke kan aflæse som en dato.
- `T9` (forventet opstart) er regnet som en absolut frist, selvom datoen er angivet som forventet.
- `T3` (prisregulering efter tre måneder) er regnet som et økonomisk forhold og ikke som en frist, da den ikke er en frist, nogen skal overholde.

## Kontrol

Alle citater i facit er kontrolleret til at stå ordret på den angivne side i både tekstfilen og den genererede PDF, og kun på den side.

## Generér PDF'erne igen

```text
pip install reportlab
python generer_pdf.py
```
