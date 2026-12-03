"""Outlines of the warning-light legend words in Bahnschrift Bold Condensed (the DIN letter at 75 % width), written to
legend_glyphs.json for make_cockpit.py to draw as paths. Browsers and printers load Windows' variable Bahnschrift at its
full width whatever the page asks for, so the words are drawn rather than typed. Run after changing a word in
ANNUNCIATORS (needs fontTools):

    python Axiom/Arduino/cockpit/make_legend_glyphs.py
"""
import json
import re
from pathlib import Path

from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

HERE = Path(__file__).resolve().parent
WORDS = re.findall(r'\("([A-Z]+)", CENTRE', (HERE / "make_cockpit.py").read_text(encoding="utf-8"))

font = instantiateVariableFont(TTFont("C:/Windows/Fonts/bahnschrift.ttf"), {"wght": 700, "wdth": 75})
glyphs, cmap, metrics = font.getGlyphSet(), font.getBestCmap(), font["hmtx"]
words = {}
for word in WORDS:
    pen = SVGPathPen(glyphs, ntos=lambda v: f"{v:g}")
    x = 0
    for ch in word:
        name = cmap[ord(ch)]
        glyphs[name].draw(TransformPen(pen, (1, 0, 0, -1, x, 0)))  # the font's y runs up, the page's down
        x += metrics[name][0]
    words[word] = {"d": pen.getCommands(), "advance": x}
(HERE / "legend_glyphs.json").write_text(
    json.dumps({"unitsPerEm": font["head"].unitsPerEm, "words": words}, indent=1) + "\n", encoding="utf-8")
print("Wrote legend_glyphs.json:", ", ".join(WORDS))
