"""Genererer testsættets PDF'er til den manuelle test ud fra tekstfilerne.

Hver tekstfil er delt i sider med linjer på formen '--- Side N ---'. Hver side i
tekstfilen bliver præcis én side i PDF'en, så sidetallene i facit altid passer.
Scriptet stopper med en fejl, hvis en side ikke kan være på én PDF-side.

Kør: python generer_pdf.py   (kræver: pip install reportlab)
"""
import re
import sys
from pathlib import Path

from reportlab.lib.pagesizes import A4
from reportlab.pdfbase.pdfmetrics import stringWidth
from reportlab.pdfgen import canvas

MAPPE = Path(__file__).parent
SKRIFT, STOERRELSE, LINJEAFSTAND = "Helvetica", 10.5, 14
MARGIN = 60
BREDDE, HOEJDE = A4


def ombryd(afsnit: str) -> list[str]:
    linjer, linje = [], ""
    for ord_ in afsnit.split():
        forsoeg = f"{linje} {ord_}".strip()
        if stringWidth(forsoeg, SKRIFT, STOERRELSE) <= BREDDE - 2 * MARGIN:
            linje = forsoeg
        else:
            linjer.append(linje)
            linje = ord_
    linjer.append(linje)
    return linjer


def lav_pdf(tekstfil: Path) -> None:
    tekst = tekstfil.read_text(encoding="utf-8")
    sider = re.split(r"^--- Side \d+ ---$", tekst, flags=re.M)[1:]
    pdf = canvas.Canvas(str(tekstfil.with_suffix(".pdf")), pagesize=A4)
    pdf.setTitle(tekstfil.stem)
    pdf.setAuthor("Byggeværnet manuel test")
    for nummer, side in enumerate(sider, start=1):
        y = HOEJDE - MARGIN
        for afsnit in side.strip().split("\n"):
            linjer = ombryd(afsnit) if afsnit.strip() else [""]
            for linje in linjer:
                if y < MARGIN + 30:
                    sys.exit(f"{tekstfil.name}: side {nummer} er for lang til én PDF-side.")
                pdf.setFont(SKRIFT, STOERRELSE)
                pdf.drawString(MARGIN, y, linje)
                y -= LINJEAFSTAND
        pdf.setFont(SKRIFT, 8)
        pdf.drawCentredString(BREDDE / 2, MARGIN / 2, f"Side {nummer} af {len(sider)}")
        pdf.showPage()
    pdf.save()
    print(f"{tekstfil.with_suffix('.pdf').name}: {len(sider)} sider")


if __name__ == "__main__":
    for fil in sorted(MAPPE.glob("0*.txt")):
        lav_pdf(fil)
