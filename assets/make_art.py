"""Agent Talon pixel art for Eagle Eye.

Writes, from one drawing:
  src/EagleEye.App/Art/TalonArt.cs   full body + 8 holiday costumes as text rows for the program
  assets/app.ico, assets/icon.png    the .exe icon (head and chest on a dark tile) and its PNG for the README
  assets/talon-full.png, assets/talon-bust.png
Run: python assets/make_art.py  (needs Pillow). The output is the same on every run.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
ART_CS = ROOT / "src" / "EagleEye.App" / "Art" / "TalonArt.cs"


class Canvas:
    """A grid of palette characters. '.' is transparent."""

    def __init__(self, w, h, pal):
        self.w, self.h, self.pal = w, h, pal
        self.g = [["."] * w for _ in range(h)]

    def p(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.g[y][x] = c

    def r(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.p(x, y, c)

    def circ(self, cx, cy, rad, c):
        for y in range(cy - rad, cy + rad + 1):
            for x in range(cx - rad, cx + rad + 1):
                if (x - cx) ** 2 + (y - cy) ** 2 <= rad * rad + rad:
                    self.p(x, y, c)

    def line(self, x0, y0, x1, y1, c):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1):
            self.p(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), c)

    def outline(self, oc="K"):
        out = [row[:] for row in self.g]
        for y in range(self.h):
            for x in range(self.w):
                if self.g[y][x] != ".":
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < self.w and 0 <= yy < self.h and self.g[yy][xx] != ".":
                        out[y][x] = oc
                        break
        self.g = out

    def img(self, k):
        im = Image.new("RGBA", (self.w * k, self.h * k), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        for y, row in enumerate(self.g):
            for x, c in enumerate(row):
                if c != ".":
                    d.rectangle([x * k, y * k, x * k + k - 1, y * k + k - 1], fill=self.pal[c] + (255,))
        return im


BASE_PAL = {"K": (8, 8, 8), "W": (246, 246, 246), "w": (200, 200, 205), "Y": (255, 214, 10), "y": (210, 160, 0),
            "k": (20, 20, 22), "s": (44, 44, 48), "S": (140, 200, 255), "G": (90, 220, 120)}

# Extra colors for the costumes (characters the base sprite does not use).
COSTUME_PAL = {
    "0": (214, 40, 48), "1": (250, 250, 250), "2": (40, 150, 70), "3": (20, 100, 45), "4": (250, 205, 50),
    "6": (60, 90, 210), "7": (130, 84, 44), "8": (240, 140, 40), "9": (30, 30, 34), "*": (150, 154, 168),
    "+": (110, 116, 132), "=": (170, 120, 230), "?": (90, 200, 170), "~": (250, 180, 200), "^": (90, 60, 30),
}


def talon():
    """Agent Talon, full body: 46 x 62 pixels."""
    c = Canvas(46, 62, BASE_PAL)
    # white feathered head with a crest
    c.r(13, 3, 30, 22, "W"); c.r(15, 1, 26, 2, "W"); c.r(28, 4, 30, 22, "w"); c.p(13, 3, "."); c.p(30, 3, "w")
    c.p(12, 8, "W"); c.p(11, 10, "W"); c.p(12, 12, "W")
    # aviator sunglasses with a shine
    c.r(14, 9, 20, 12, "k"); c.r(23, 9, 29, 12, "k"); c.r(20, 9, 23, 9, "k"); c.p(15, 10, "S"); c.p(24, 10, "S")
    # hooked yellow beak
    c.r(19, 13, 27, 16, "Y"); c.r(27, 15, 29, 18, "Y"); c.r(28, 18, 29, 19, "y"); c.r(19, 16, 26, 16, "y")
    c.r(20, 17, 26, 17, "y")
    # earpiece with a curly wire
    c.r(12, 13, 13, 14, "k"); c.line(12, 15, 11, 20, "k"); c.p(10, 21, "k"); c.p(11, 22, "k"); c.p(10, 23, "k")
    # neck feathers, black suit, white shirt, black tie, lapels, pocket square
    c.r(16, 23, 27, 25, "W")
    c.r(10, 26, 33, 44, "k"); c.r(31, 26, 33, 44, "s")
    c.r(19, 26, 24, 33, "W"); c.r(21, 26, 22, 34, "s"); c.p(21, 26, "k"); c.p(22, 26, "k")
    c.line(18, 26, 19, 34, "s"); c.line(25, 26, 24, 34, "s")
    c.r(26, 29, 28, 29, "W")
    # arms in sleeves, yellow talon hands
    c.r(6, 26, 9, 41, "k"); c.r(6, 42, 9, 43, "W"); c.r(6, 44, 9, 46, "Y"); c.p(6, 47, "y"); c.p(9, 47, "y")
    c.r(34, 26, 37, 36, "s"); c.r(34, 37, 37, 38, "W"); c.r(34, 39, 37, 41, "Y")
    # briefcase with a scanner screen
    c.r(31, 43, 44, 53, "k"); c.r(35, 41, 40, 42, "s"); c.r(33, 45, 42, 51, "s"); c.r(34, 46, 41, 50, "G"); c.r(34, 48, 41, 48, "W")
    c.r(37, 43, 38, 44, "Y")
    # trousers and talon feet
    c.r(12, 45, 31, 55, "k"); c.r(21, 48, 22, 55, "."); c.r(29, 45, 31, 55, "s")
    c.r(11, 56, 19, 58, "Y"); c.r(24, 56, 32, 58, "Y")
    for x in (11, 14, 17, 24, 27, 30):
        c.p(x, 59, "y")
    c.outline()
    return c


PAD = 14


class Look:
    """A padded copy of the base sprite. Costume parts are drawn in base coordinates and get their own outline."""

    def __init__(self, base):
        pal = dict(base.pal)
        pal.update(COSTUME_PAL)
        self.c = Canvas(base.w + 2 * PAD, base.h + 2 * PAD, pal)
        for y in range(base.h):
            for x in range(base.w):
                self.c.g[y + PAD][x + PAD] = base.g[y][x]

    def _layer(self, draw):
        layer = Canvas(self.c.w, self.c.h, self.c.pal)
        draw(Pen(layer))
        layer.outline()
        return layer

    def front(self, draw):
        self._merge(self._layer(draw), over=True)

    def behind(self, draw):
        self._merge(self._layer(draw), over=False)

    def _merge(self, layer, over):
        for y in range(self.c.h):
            for x in range(self.c.w):
                if layer.g[y][x] != "." and (over or self.c.g[y][x] == "."):
                    self.c.g[y][x] = layer.g[y][x]

    def recolor(self, mapping, box):
        for y in range(self.c.h):
            for x in range(self.c.w):
                bx, by = x - PAD, y - PAD
                if box[0] <= bx <= box[2] and box[1] <= by <= box[3] and self.c.g[y][x] in mapping:
                    self.c.g[y][x] = mapping[self.c.g[y][x]]

    def cropped(self):
        """Rows cut to the drawn pixels, plus where the base sprite's top-left pixel is in them."""
        bbox = self.c.img(1).getbbox()
        x0, y0, x1, y1 = bbox
        rows = ["".join(self.c.g[y][x0:x1]) for y in range(y0, y1)]
        return rows, (PAD - x0, PAD - y0)


class Pen:
    """Draws in base-sprite coordinates on a padded layer."""

    def __init__(self, c):
        self.c = c

    def p(self, x, y, k): self.c.p(x + PAD, y + PAD, k)
    def r(self, x0, y0, x1, y1, k): self.c.r(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, k)
    def circ(self, x, y, rad, k): self.c.circ(x + PAD, y + PAD, rad, k)
    def line(self, x0, y0, x1, y1, k): self.c.line(x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD, k)

    def heart(self, x, y, k):
        self.p(x, y, k); self.p(x + 2, y, k); self.r(x, y + 1, x + 2, y + 1, k); self.p(x + 1, y + 2, k)

    def shamrock(self, x, y):
        for dx, dy in ((-2, 0), (1, 0), (0, -2)):
            self.r(x + dx, y + dy, x + dx + 1, y + dy + 1, "2")
        self.p(x, y + 2, "3"); self.p(x, y + 3, "3")

    def egg(self, x, y, k, band):
        self.r(x + 1, y, x + 2, y, k); self.r(x, y + 1, x + 3, y + 4, k); self.r(x + 1, y + 5, x + 2, y + 5, k)
        self.r(x, y + 3, x + 3, y + 3, band)

    def santa(self, x0, x1, base, tipx, tipy):
        for y in range(tipy, base):
            t = (y - tipy) / max(1, base - tipy)
            a = round(tipx + (x0 - tipx) * t); b = round(tipx + (x1 - tipx) * t)
            self.r(min(a, b), y, max(a, b), y, "0")
        self.r(x0 - 1, base, x1 + 1, base + 1, "1"); self.r(tipx - 1, tipy - 2, tipx + 1, tipy, "1")

    def flag(self, x, y, w, h):
        for i in range(h):
            self.r(x, y + i, x + w, y + i, "0" if i % 2 == 0 else "1")
        self.r(x, y, x + 3, y + 2, "6"); self.p(x + 1, y + 1, "1")


def costume(holiday):
    """Agent Talon in his costume for one holiday (owner-approved list, see the notes repo)."""
    look = Look(talon())
    if holiday == "Halloween":       # "undercover" as a pigeon; the sunglasses stay on
        look.recolor({"W": "*", "w": "+"}, (10, 0, 33, 25)); look.recolor({"Y": "9", "y": "9"}, (18, 12, 30, 20))
        look.front(lambda p: (p.r(15, 21, 28, 24, "?"), p.r(17, 23, 26, 24, "=")))
    elif holiday == "Christmas":     # Santa hat, gift-wrapped briefcase
        look.recolor({"k": "0", "s": "0"}, (31, 41, 44, 53))
        look.front(lambda p: (p.santa(13, 30, 2, 33, -8), p.r(37, 43, 38, 53, "4"), p.r(31, 47, 44, 48, "4")))
    elif holiday == "NewYear":       # bow tie, countdown on the scanner screen
        look.front(lambda p: (p.r(18, 27, 20, 29, "4"), p.r(23, 27, 25, 29, "4"), p.r(21, 28, 22, 28, "4"),
                              p.r(34, 46, 41, 50, "9"), p.r(35, 47, 36, 49, "4"), p.r(39, 47, 40, 49, "4")))
    elif holiday == "Valentine":     # FOR YOUR EYES ONLY love letter
        look.front(lambda p: (p.r(0, 40, 10, 46, "1"), p.line(0, 40, 5, 43, "*"), p.line(10, 40, 5, 43, "*"), p.heart(4, 43, "0")))
    elif holiday == "StPatrick":     # green tie, scans a clover
        look.recolor({"s": "2"}, (21, 26, 22, 34))
        look.front(lambda p: (p.r(34, 46, 41, 50, "1"), p.shamrock(37, 48), p.p(39, 47, "2"), p.p(40, 48, "2")))
    elif holiday == "Easter":        # scans an egg: cleared
        look.front(lambda p: (p.r(34, 46, 41, 50, "1"), p.egg(36, 46, "~", "?"), p.egg(1, 42, "=", "4")))
    elif holiday == "July4":         # flag cape and pin
        look.behind(lambda p: ([p.r(2 + max(0, 30 - y) // 2, y, 41 - max(0, 30 - y) // 2, y, "0" if (y // 2) % 2 == 0 else "1")
                                for y in range(25, 54)], p.r(2, 30, 9, 37, "6")))
        look.front(lambda p: p.flag(26, 30, 5, 4))
    elif holiday == "Thanksgiving":  # guards a turkey in witness protection (the turkey wears sunglasses too)
        def turkey(p):
            for i, k in enumerate("80^8"):
                p.circ(-6, 48, 9 - i * 2, k)
            p.r(-10, 47, -2, 58, "^"); p.r(-8, 41, -4, 47, "7")
            p.r(-9, 43, -3, 44, "9"); p.p(-8, 43, "S")                      # sunglasses with a shine
            p.p(-3, 46, "4"); p.r(-8, 46, -7, 48, "0")
            p.r(-8, 59, -7, 61, "4"); p.r(-5, 59, -4, 61, "4")
        look.front(turkey)
    return look


HOLIDAYS = ["Halloween", "Christmas", "NewYear", "Valentine", "StPatrick", "Easter", "July4", "Thanksgiving"]


def icon(base):
    """Family icon style: head and chest on a dark tile with a 1-pixel yellow edge and cut corners."""
    head = base.img(1).crop((4, 0, 42, 38))
    n, card, edge = 40, (22, 22, 22), (255, 224, 20)
    tile = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    is_edge = lambda x, y: min(x, n - 1 - x, y, n - 1 - y) == 0 or min(x, n - 1 - x) + min(y, n - 1 - y) == 2
    for y in range(n):
        for x in range(n):
            if min(x, n - 1 - x) + min(y, n - 1 - y) >= 2:
                tile.putpixel((x, y), (edge if is_edge(x, y) else card) + (255,))
    inner = Image.new("RGBA", (n - 2, n - 2), (0, 0, 0, 0))
    inner.paste(head, ((n - 2 - head.width) // 2, n - 2 - head.height), head)
    tile.alpha_composite(inner, (1, 1))
    for y in range(n):
        for x in range(n):
            if tile.getpixel((x, y))[3] and is_edge(x, y):
                tile.putpixel((x, y), edge + (255,))
    return tile


def cs_rows(name, rows):
    body = "\n".join(f'        "{r}",' for r in rows)
    return f"    public static readonly string[] {name} =\n    {{\n{body}\n    }};\n"


def main():
    base = talon()

    big = icon(base).resize((320, 320), Image.NEAREST)
    big.save(ASSETS / "app.ico", sizes=[(z, z) for z in (16, 24, 32, 48, 64, 128, 256)])
    big.resize((256, 256), Image.NEAREST).save(ASSETS / "icon.png")
    base.img(10).save(ASSETS / "talon-full.png")
    base.img(1).crop((4, 0, 42, 36)).resize((38 * 12, 36 * 12), Image.NEAREST).save(ASSETS / "talon-bust.png")

    pal = dict(BASE_PAL); pal.update(COSTUME_PAL)
    colors = "\n".join(f"        ['{k}'] = 0x{r:02X}{g:02X}{b:02X}," for k, (r, g, b) in pal.items())
    parts = [cs_rows("Rows", ["".join(r) for r in base.g])]
    origins = []
    for h in HOLIDAYS:
        rows, (ox, oy) = costume(h).cropped()
        parts.append(cs_rows(h, rows))
        origins.append(f"        [\"{h}\"] = ({ox}, {oy}),")

    ART_CS.parent.mkdir(parents=True, exist_ok=True)
    ART_CS.write_text(
        "// <auto-generated> by assets/make_art.py. Do not edit by hand. </auto-generated>\n"
        "namespace EagleEye.App.Art;\n\n"
        "/// <summary>Agent Talon, full body, and his holiday costumes. '.' is transparent; other characters map to Colors.</summary>\n"
        "public static class TalonArt\n{\n"
        "    public static readonly Dictionary<char, int> Colors = new()\n    {\n" + colors + "\n    };\n\n"
        "    /// <summary>Where the normal sprite's top-left pixel is inside each costume sprite.</summary>\n"
        "    public static readonly Dictionary<string, (int X, int Y)> Origins = new()\n    {\n" + "\n".join(origins) + "\n    };\n\n"
        + "\n".join(parts) + "}\n", encoding="utf-8", newline="\n")

    # A preview of all costumes, for checking by eye (not used by the program).
    looks = [base.img(4)] + [costume(h).c.img(4).crop(tuple(v * 4 for v in costume(h).c.img(1).getbbox())) for h in HOLIDAYS]
    sheet = Image.new("RGBA", (sum(i.width for i in looks) + 20 * len(looks), max(i.height for i in looks) + 20), (16, 16, 16, 255))
    x = 10
    for i in looks:
        sheet.alpha_composite(i, (x, sheet.height - 10 - i.height)); x += i.width + 20
    sheet.save(ASSETS / "costumes-preview.png")


if __name__ == "__main__":
    main()
