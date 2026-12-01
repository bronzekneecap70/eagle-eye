"""Downloads the program fonts (SIL Open Font License 1.1) into assets/fonts/ at build time.

Oxanium (titles) is a variable font. WPF shows only the default weight of a variable font, so a fixed
Bold copy is cut from it with fontTools. Run: python assets/fetch_fonts.py  (needs fontTools).
"""
from pathlib import Path
from urllib.request import urlopen

from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

BASE = "https://raw.githubusercontent.com/google/fonts/main/ofl/"
OUT = Path(__file__).resolve().parent / "fonts"
FILES = {
    "Oxanium-Variable.ttf": "oxanium/Oxanium%5Bwght%5D.ttf",
    "Oxanium-OFL.txt": "oxanium/OFL.txt",
    "ChakraPetch-Medium.ttf": "chakrapetch/ChakraPetch-Medium.ttf",
    "ChakraPetch-SemiBold.ttf": "chakrapetch/ChakraPetch-SemiBold.ttf",
    "ChakraPetch-OFL.txt": "chakrapetch/OFL.txt",
    "Silkscreen-Regular.ttf": "silkscreen/Silkscreen-Regular.ttf",
    "Silkscreen-OFL.txt": "silkscreen/OFL.txt",
}


def main():
    OUT.mkdir(exist_ok=True)
    for name, path in FILES.items():
        target = OUT / name
        if not target.exists():
            with urlopen(BASE + path, timeout=60) as response:
                target.write_bytes(response.read())
    bold = OUT / "Oxanium-Bold.ttf"
    if not bold.exists():
        font = instancer.instantiateVariableFont(TTFont(OUT / "Oxanium-Variable.ttf"), {"wght": 700})
        # A plain static "Oxanium Bold" face, so WPF finds it as family "Oxanium" with FontWeight Bold.
        names = font["name"]
        for record_id in (16, 17, 25):
            names.removeNames(nameID=record_id)
        for record_id, value in ((1, "Oxanium"), (2, "Bold"), (4, "Oxanium Bold"), (6, "Oxanium-Bold")):
            names.setName(value, record_id, 3, 1, 0x409)
            names.setName(value, record_id, 1, 0, 0)
        font["OS/2"].usWeightClass = 700
        font["OS/2"].fsSelection = (font["OS/2"].fsSelection | 0x20) & ~0x40   # bold, not regular
        font["head"].macStyle |= 0x01
        font.save(bold)


if __name__ == "__main__":
    main()
