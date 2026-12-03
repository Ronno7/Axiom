"""Printed labels for the cockpit, at actual size on landscape US Letter (labels.pdf):

  1. Every label on the panel: the throttle (THROTTLE, LOW, CRUISE, BOOST), MASTER ARM, LOCK, RIBBON, MENU, SHIELD, the
     stick's FIRE, the EMP ring that slips over the dome and a strip to wrap round its bezel, and the AXIOM wordmark.
  2. Where each one goes, drawn on the panel (scaled).
  3. The front wall's name plate, twice.

Light words on the game's near-black, in Bahnschrift Bold Condensed like the warning lights' legends; the wordmark in
the menu title's Earth Orbiter Bold ("aXiom", spaced 1.15, leaning 15 degrees); the EMP ring in yellow and black.
Positions come from make_cockpit.py's design dimensions, so the labels follow the panel. Laminate the printed sheet,
then cut each label on its edge. Needs fontTools; Chrome prints the PDF:

    python Axiom/Arduino/cockpit/make_labels.py
"""
import math
import subprocess
from pathlib import Path

from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

HERE = Path(__file__).resolve().parent
CHROME = Path("C:/Program Files/Google/Chrome/Application/chrome.exe")

# The panel's design dimensions, read from make_cockpit.py (the part before Blender starts).
source = (HERE / "make_cockpit.py").read_text(encoding="utf-8")
dims = {"math": math}
exec(source[source.index("# ---------------- Design dimensions"):source.index("# ---------------- Scene")], dims)
d = type("Dims", (), dims)

PAGE_W, PAGE_H = 279.4, 215.9                                   # landscape US Letter
VOID, LIGHT, CYAN, YELLOW, INK = "#060a0c", "#e6ffff", "#6fc3df", "#ffd21f", "#0b0b0b"
CAP, PAD_X, PAD_Y = 4.5, 2.5, 1.8                               # label letters' cap height and the plate around them
BUTTON_R, BEZEL_R, STICK_R = 16.65, 30.0, 26.75                 # flanges, the EMP bezel, the stick's pressure ring
RING_IN, RING_OUT = 30.5, 36.0                                  # the EMP ring slips over the 60 mm bezel
WRAP_H = 6.0                                                    # the wrap strip: the bezel's side, trim to fit


class Face:
    """A font as outlines: path data and bounds for a word, in mm with the cap height given."""

    def __init__(self, font, spacing=1.0, lean=0.0):
        self.glyphs, self.cmap, self.metrics = font.getGlyphSet(), font.getBestCmap(), font["hmtx"]
        self.spacing, self.lean = spacing, math.tan(math.radians(lean))
        b = BoundsPen(self.glyphs)
        self.glyphs[self.cmap[ord("H")]].draw(b)
        self.cap_units = b.bounds[3]

    def word(self, text, cap):
        """(path d in mm with the baseline's left end at 0,0 and y down, bounds (x0, top, x1, bottom) in mm)."""
        s = cap / self.cap_units
        pen, bounds = SVGPathPen(self.glyphs, ntos=lambda v: f"{v:.3f}"), BoundsPen(self.glyphs)
        x = 0.0
        for ch in text:
            name = self.cmap[ord(ch)]
            if ch != " ":
                self.glyphs[name].draw(TransformPen(pen, (s, 0, self.lean * s, -s, x, 0)))
                self.glyphs[name].draw(TransformPen(bounds, (s, 0, self.lean * s, -s, x, 0)))
            x += self.metrics[name][0] * s * self.spacing
        x0, y0, x1, y1 = bounds.bounds
        return pen.getCommands(), (x0, y0, x1, y1)


din = Face(instantiateVariableFont(TTFont("C:/Windows/Fonts/bahnschrift.ttf"), {"wght": 700, "wdth": 75}))
title = Face(TTFont(str(HERE.parent.parent / "ArtSource" / "earth-orbiter" / "earthorbiterbold.ttf")), 1.15, 15.0)


def centred(face, text, cap, cx, cy, fill):
    """The word centred on (cx, cy)."""
    path, (x0, y0, x1, y1) = face.word(text, cap)
    return f'<path transform="translate({cx - (x0 + x1) / 2:.3f} {cy - (y0 + y1) / 2:.3f})" fill="{fill}" d="{path}"/>'


def plate_size(text, cap=CAP, face=din, pad_x=PAD_X, pad_y=PAD_Y):
    _, (x0, y0, x1, y1) = face.word(text, cap)
    return x1 - x0 + 2 * pad_x, y1 - y0 + 2 * pad_y


# ---------------- The labels: text, cap, where its centre goes on the panel (x, y), turned upright or not ----------
THR_MID = (d.LED_YS[0] + d.LED_YS[-1]) / 2
LABELS = [  # number, text, cap, centre on the panel, quarter turns (1 = reads bottom to top), note for the guide
    (1, "THROTTLE", CAP, (d.THR_X - 22, THR_MID), 1, "left of the throttle"),
    (2, "BOOST", CAP, (d.LED_X, d.SLOT_Y1 + 9), 0, "far end of the throttle"),
    (3, "CRUISE", 3.6, (d.LED_X - 11.5, d.LEVER_Y), 0, "middle of the travel, between the knob and the lights"),
    (4, "LOW", CAP, (d.LED_X, d.SLOT_Y0 - 1.5), 0, "near end of the throttle"),
    (5, "MASTER ARM", 4.0, (d.ARM[0], d.ARM[1] - 25), 0, "in front of the switch (tight: between LOCK and the switch)"),
    (6, "LOCK", CAP, (d.LOCK[0], d.LOCK[1] - 21.5), 0, "in front of LOCK"),
    (7, "RIBBON", CAP, (d.RIBBON[0], d.RIBBON[1] - 21.5), 0, "in front of RIBBON"),
    (8, "MENU", CAP, (d.MENU[0], d.MENU[1] + 21.5), 0, "behind MENU"),
    (9, "SHIELD", CAP, (d.SHIELD_XS[1], d.SHIELD_YS + 11), 0, "behind the shield lights"),
    (10, "FIRE", CAP, (d.STICK[0], d.STICK[1] - STICK_R - 7), 0, "in front of the stick (its top button)"),
]
WORDMARK = (11, (d.W - 54.0, d.D_SLOPE - 25.5), 13.0)  # number, centre, letter height
EMP_RING, EMP_WRAP = 12, 13


def word_label(text, cap, turns, cx, cy):
    """A dark plate with the word, centred on (cx, cy), upright or a quarter turn."""
    w, h = plate_size(text, cap)
    inner = (f'<rect x="{-w / 2:.2f}" y="{-h / 2:.2f}" width="{w:.2f}" height="{h:.2f}" fill="{VOID}"/>'
             + centred(din, text, cap, 0, 0, LIGHT))
    return f'<g transform="translate({cx:.2f} {cy:.2f}) rotate({-90 * turns})">{inner}</g>', \
        ((h, w) if turns % 2 else (w, h))


def wordmark(cx, cy, letters):
    path, (x0, y0, x1, y1) = title.word("aXiom", 100.0)
    s = letters / (y1 - y0)
    w, h = (x1 - x0) * s + 14.0, letters + 7.0
    inner = (f'<rect x="{-w / 2:.2f}" y="{-h / 2:.2f}" width="{w:.2f}" height="{h:.2f}" fill="{VOID}"/>'
             f'<path transform="scale({s:.5f}) translate({-(x0 + x1) / 2:.3f} {-(y0 + y1) / 2:.3f})" fill="{LIGHT}" '
             f'd="{path}"/>')
    return f'<g transform="translate({cx:.2f} {cy:.2f})">{inner}</g>', (w, h)


def stripes(clip, x0, y0, x1, y1, pitch=4.0):
    """Black hazard stripes over a box, clipped."""
    bars = "".join(f'<path d="M{x:.2f} {y1:.2f}L{x + (y1 - y0):.2f} {y0:.2f}h{pitch / 2:.2f}'
                   f'L{x + pitch / 2:.2f} {y1:.2f}Z"/>'
                   for x in [x0 - (y1 - y0) + i * pitch for i in range(int((x1 - x0 + (y1 - y0)) / pitch) + 2)])
    return f'<g clip-path="url(#{clip})" fill="{INK}">{bars}</g>'


def emp_ring(cx, cy):
    """Yellow and black: EMP at the back and the front, stripes between; cut on both circles."""
    band = (RING_IN + RING_OUT) / 2
    clip = (f'<clipPath id="ringclip"><path clip-rule="evenodd" d="M{cx - RING_OUT:.2f} {cy:.2f}'
            f'a{RING_OUT} {RING_OUT} 0 1 0 {2 * RING_OUT} 0a{RING_OUT} {RING_OUT} 0 1 0 {-2 * RING_OUT} 0Z'
            f'M{cx - RING_IN:.2f} {cy:.2f}a{RING_IN} {RING_IN} 0 1 0 {2 * RING_IN} 0'
            f'a{RING_IN} {RING_IN} 0 1 0 {-2 * RING_IN} 0Z"/></clipPath>')
    # Stripes on the sides only: two boxes left and right of the words.
    side = (f'<clipPath id="sideclip"><rect x="{cx - RING_OUT:.2f}" y="{cy - 22:.2f}" width="{RING_OUT - 9:.2f}" height="44"/>'
            f'<rect x="{cx + 9:.2f}" y="{cy - 22:.2f}" width="{RING_OUT - 9:.2f}" height="44"/></clipPath>')
    words = "".join(centred(din, "EMP", 3.6, cx, cy + s * band, INK) for s in (-1, 1))
    return (f'<defs>{clip}{side}</defs>'
            f'<g clip-path="url(#ringclip)"><rect x="{cx - RING_OUT:.2f}" y="{cy - RING_OUT:.2f}" width="{2 * RING_OUT}" '
            f'height="{2 * RING_OUT}" fill="{YELLOW}"/><g clip-path="url(#sideclip)">'
            + stripes("ringclip", cx - RING_OUT, cy - RING_OUT, cx + RING_OUT, cy + RING_OUT) + f'</g>{words}</g>'
            f'<circle cx="{cx:.2f}" cy="{cy:.2f}" r="{RING_OUT}" fill="none" stroke="#999" stroke-width="0.15"/>'
            f'<circle cx="{cx:.2f}" cy="{cy:.2f}" r="{RING_IN}" fill="none" stroke="#999" stroke-width="0.15"/>')


def emp_wrap(x, y):
    """A strip the bezel's circumference long (plus a 6 mm overlap), EMP repeated between stripes."""
    length = math.pi * 2 * BEZEL_R + 6.0
    clip = f'<clipPath id="wrapclip"><rect x="{x:.2f}" y="{y:.2f}" width="{length:.2f}" height="{WRAP_H}"/></clipPath>'
    parts = [f'<defs>{clip}</defs><rect x="{x:.2f}" y="{y:.2f}" width="{length:.2f}" height="{WRAP_H}" fill="{YELLOW}"/>']
    step, n = 47.0, 4
    for i in range(n):
        sx = x + 8 + i * step
        parts.append(stripes("wrapclip", sx + 12, y, sx + step - 4, y + WRAP_H, 3.0))
        parts.append(f'<rect x="{sx - 1:.2f}" y="{y:.2f}" width="12" height="{WRAP_H}" fill="{YELLOW}"/>')
        parts.append(centred(din, "EMP", 3.4, sx + 5, y + WRAP_H / 2, INK))
    parts.append(f'<rect x="{x:.2f}" y="{y:.2f}" width="{length:.2f}" height="{WRAP_H}" fill="none" stroke="#999" '
                 f'stroke-width="0.15"/>')
    return "".join(parts), length


def caption(x, y, text):
    return (f'<text x="{x:.2f}" y="{y:.2f}" font-family="Segoe UI, Arial" font-size="2.4" fill="#777" '
            f'text-anchor="middle">{text}</text>')


def svg_page(body):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{PAGE_W}mm" height="{PAGE_H}mm" '
            f'viewBox="0 0 {PAGE_W} {PAGE_H}">{body}</svg>')


# ---------------- Page 1: every label at actual size ----------------
M = 14.0
page1 = [f'<text x="{M}" y="{M - 5}" font-family="Segoe UI, Arial" font-size="3.4" fill="#333">Axiom cockpit labels, '
         f'actual size: print at 100 % on landscape Letter, laminate the sheet, then cut each label on its edge</text>',
         f'<text x="{M}" y="{M - 0.8}" font-family="Segoe UI, Arial" font-size="3.4" fill="#333">(the EMP ring on both '
         f'circles). Page 2 shows where each one goes.</text>']
cx = M + RING_OUT
cy = M + RING_OUT + 4
page1.append(emp_ring(cx, cy))
page1.append(caption(cx, cy + RING_OUT + 4.5, f"{EMP_RING}  EMP ring: slips over the dome onto the panel"))
svg_w, (ww, wh) = wordmark(0, 0, WORDMARK[2])
wx = M + 2 * RING_OUT + 16 + ww / 2
page1.append(f'<g transform="translate({wx:.2f} {M + 4 + wh / 2:.2f})">{svg_w}</g>')
page1.append(caption(wx, M + 4 + wh + 4.5, f"{WORDMARK[0]}  wordmark: back right corner"))
# The word labels in a row, then a second where needed, beside the ring and under the wordmark.
x, y, row_h = M + 2 * RING_OUT + 16, M + 4 + wh + 14, 0.0
for number, text, cap, _, turns, _ in LABELS:
    group, (w, h) = word_label(text, cap, turns, 0, 0)
    if x + w > PAGE_W - M:
        x, y, row_h = M + 2 * RING_OUT + 16, y + row_h + 12, 0.0
    page1.append(f'<g transform="translate({x + w / 2:.2f} {y + h / 2:.2f})">{group}</g>')
    page1.append(caption(x + w / 2, y + h + 4, str(number)))
    x, row_h = x + w + 9, max(row_h, h)
wrap, length = emp_wrap(M, M + 2 * RING_OUT + 20)
page1.append(wrap)
page1.append(caption(M + length / 2, M + 2 * RING_OUT + 20 + WRAP_H + 4.5,
                     f"{EMP_WRAP}  EMP wrap: round the dome's bezel, the plain end under the other; trim the height to fit"))

# ---------------- Page 2: where each label goes ----------------
S = min((PAGE_W - 2 * M) / d.W, (PAGE_H - 2 * M - 42) / d.D_SLOPE)   # room for the notes underneath
OX, OY = (PAGE_W - d.W * S) / 2, M + 10


def at(px, py):
    """Panel (x from the left, y from the front edge) to the page; the front edge at the bottom."""
    return OX + px * S, OY + (d.D_SLOPE - py) * S


def guide():
    g = [f'<text x="{M}" y="{M}" font-family="Segoe UI, Arial" font-size="4" fill="#222">Where each label goes '
         f'(panel seen from the front edge, scaled {S:.2f}). Numbers match page 1.</text>',
         f'<rect x="{OX:.2f}" y="{OY:.2f}" width="{d.W * S:.2f}" height="{d.D_SLOPE * S:.2f}" fill="#1b1f22"/>']
    px0, py0 = at(0, d.PALM)
    g.append(f'<rect x="{px0:.2f}" y="{py0:.2f}" width="{d.W * S:.2f}" height="{d.PALM * S:.2f}" fill="#3a3d40"/>')
    g.append(caption(*at(d.W / 2, d.PALM / 2), "palm rest"))
    part = 'fill="none" stroke="#8a9399" stroke-width="0.3"'
    sx, sy = at(d.THR_X - d.SLOT_W / 2, d.SLOT_Y1)
    g.append(f'<rect x="{sx:.2f}" y="{sy:.2f}" width="{d.SLOT_W * S:.2f}" height="{(d.SLOT_Y1 - d.SLOT_Y0) * S:.2f}" {part}/>')
    kx, ky = at(d.THR_X - d.KNOB[0] / 2, d.LEVER_Y + d.KNOB[1] / 2)
    g.append(f'<rect x="{kx:.2f}" y="{ky:.2f}" width="{d.KNOB[0] * S:.2f}" height="{d.KNOB[1] * S:.2f}" {part} '
             f'stroke-dasharray="1 1"/>')
    for ly in d.LED_YS:
        g.append(f'<circle cx="{at(d.LED_X, ly)[0]:.2f}" cy="{at(d.LED_X, ly)[1]:.2f}" r="{2.5 * S:.2f}" {part}/>')
    for x_ in d.SHIELD_XS:
        g.append(f'<circle cx="{at(x_, d.SHIELD_YS)[0]:.2f}" cy="{at(x_, d.SHIELD_YS)[1]:.2f}" r="{2.5 * S:.2f}" {part}/>')
    for bx, by in (d.MENU, d.LOCK, d.RIBBON):
        g.append(f'<circle cx="{at(bx, by)[0]:.2f}" cy="{at(bx, by)[1]:.2f}" r="{BUTTON_R * S:.2f}" {part}/>')
    ex, ey = at(*d.BIG)
    g.append(f'<circle cx="{ex:.2f}" cy="{ey:.2f}" r="{RING_OUT * S:.2f}" fill="{YELLOW}" fill-opacity="0.85"/>')
    g.append(f'<circle cx="{ex:.2f}" cy="{ey:.2f}" r="{BEZEL_R * S:.2f}" fill="#1b1f22" stroke="#8a9399" stroke-width="0.3"/>')
    g.append(f'<text x="{ex:.2f}" y="{ey + 1.2:.2f}" font-family="Segoe UI, Arial" font-size="3.2" fill="#bbb" '
             f'text-anchor="middle">{EMP_RING}, {EMP_WRAP}</text>')
    stx, sty = at(*d.STICK)
    g.append(f'<circle cx="{stx:.2f}" cy="{sty:.2f}" r="{STICK_R * S:.2f}" {part}/>')
    ax_, ay_ = at(d.ARM[0] - 14, d.ARM[1] + 20)
    g.append(f'<rect x="{ax_:.2f}" y="{ay_:.2f}" width="{28 * S:.2f}" height="{40 * S:.2f}" {part}/>')
    lx, ly = at(d.LCD[0] - d.LCD_WINDOW[0] / 2, d.LCD[1] + d.LCD_WINDOW[1] / 2)
    g.append(f'<rect x="{lx:.2f}" y="{ly:.2f}" width="{d.LCD_WINDOW[0] * S:.2f}" height="{d.LCD_WINDOW[1] * S:.2f}" {part}/>')
    for _, wx_, _, _ in d.ANNUNCIATORS:
        wx0, wy0 = at(wx_ - d.LB_WINDOW[0] / 2, d.ANN_Y + d.LB_WINDOW[1] / 2)
        g.append(f'<rect x="{wx0:.2f}" y="{wy0:.2f}" width="{d.LB_WINDOW[0] * S:.2f}" '
                 f'height="{d.LB_WINDOW[1] * S:.2f}" {part}/>')
    g.append(caption(*at(d.CENTRE, d.ANN_Y + 9), "warning lights (legends.pdf, under the panel)"))
    for number, text, cap, (px, py), turns, _ in LABELS:
        group, _ = word_label(text, cap, turns, 0, 0)
        gx, gy = at(px, py)
        g.append(f'<g transform="translate({gx:.2f} {gy:.2f}) scale({S:.4f})">{group}</g>')
        w, h = plate_size(text, cap)
        if turns:  # the number under a turned label, beside the others
            nx, ny, anchor = gx, gy + w * S / 2 + 3.2, "middle"
        else:
            nx, ny, anchor = gx - w * S / 2 - 0.8, gy + 1.0, "end"
        g.append(f'<text x="{nx:.2f}" y="{ny:.2f}" font-family="Segoe UI, Arial" font-size="2.8" '
                 f'fill="{CYAN}" text-anchor="{anchor}">{number}</text>')
    wgroup, (ww_, wh_) = wordmark(0, 0, WORDMARK[2])
    gx, gy = at(*WORDMARK[1])
    g.append(f'<g transform="translate({gx:.2f} {gy:.2f}) scale({S:.4f})">{wgroup}</g>')
    g.append(f'<text x="{gx:.2f}" y="{gy - wh_ * S / 2 - 1.2:.2f}" font-family="Segoe UI, Arial" font-size="2.8" '
             f'fill="{CYAN}" text-anchor="middle">{WORDMARK[0]}</text>')
    g.append(caption(*at(d.W / 2, -5), "FRONT EDGE (the palm rest side, nearest you)"))
    notes = [f"{n}  {t}: {note}" for n, t, _, _, _, note in LABELS]
    notes += [f"{WORDMARK[0]}  AXIOM: back right corner, behind the stick",
              f"{EMP_RING}  EMP ring: over the dome, flat on the panel round the bezel; {EMP_WRAP}  wrap: round the bezel's side"]
    for i, n in enumerate(notes):
        col, row = divmod(i, 7)
        g.append(f'<text x="{M + col * 128:.1f}" y="{OY + d.D_SLOPE * S + 9 + row * 3.4:.1f}" font-family="Segoe UI, Arial" '
                 f'font-size="2.7" fill="#333">{n}</text>')
    return "".join(g)


# ---------------- Page 3: the front wall's name plate ----------------
PLATE_W, PLATE_H, TITLE_H = 250.0, 44.0, 28.0                   # laminated with a 3 mm edge: 256 x 50 on 337 x 57
BRACKET, BRACKET_IN, STROKE, BLEED, MARK, MARK_GAP = 9.0, 4.0, 0.6, 1.5, 5.0, 2.0


def front_plate(left, top):
    path, (x0, y0, x1, y1) = title.word("aXiom", TITLE_H)
    parts = [f'<rect x="{left - BLEED:.2f}" y="{top - BLEED:.2f}" width="{PLATE_W + 2 * BLEED:.2f}" '
             f'height="{PLATE_H + 2 * BLEED:.2f}" fill="{VOID}"/>',
             f'<path transform="translate({left + PLATE_W / 2 - (x0 + x1) / 2:.3f} {top + PLATE_H / 2 - (y0 + y1) / 2:.3f})" '
             f'fill="{LIGHT}" d="{path}"/>']
    for cx_, cy_, sx_, sy_ in ((left, top, 1, 1), (left + PLATE_W, top, -1, 1),
                               (left, top + PLATE_H, 1, -1), (left + PLATE_W, top + PLATE_H, -1, -1)):
        ax2, ay2 = cx_ + sx_ * BRACKET_IN, cy_ + sy_ * BRACKET_IN
        parts.append(f'<path d="M{ax2 + sx_ * BRACKET:.2f} {ay2:.2f}H{ax2:.2f}V{ay2 + sy_ * BRACKET:.2f}" fill="none" '
                     f'stroke="{CYAN}" stroke-width="{STROKE}" stroke-linecap="square"/>')
        gap = MARK_GAP + BLEED
        parts.append(f'<path d="M{cx_ - sx_ * gap:.2f} {cy_:.2f}h{-sx_ * MARK:.2f}M{cx_:.2f} {cy_ - sy_ * gap:.2f}'
                     f'v{-sy_ * MARK:.2f}" stroke="#000" stroke-width="0.2"/>')
    return "".join(parts)


left = (PAGE_W - PLATE_W) / 2
page3 = [front_plate(left, 35.0), front_plate(left, 35.0 + PLATE_H + 30.0),
         f'<text x="{left:.1f}" y="{35 + 2 * PLATE_H + 50:.1f}" font-family="Segoe UI, Arial" font-size="3.2" fill="#555">'
         f'Front wall name plate, {PLATE_W:g} x {PLATE_H:g} mm. Cut on the marks, laminate, trim leaving a 3 mm clear edge, '
         f'centre it on the birch under the palm rest.</text>']

pages = [svg_page("".join(page1)), svg_page(guide()), svg_page("".join(page3))]
html = ('<!DOCTYPE html><html><head><meta charset="utf-8"><style>@page { size: letter landscape; margin: 0 } '
        'html, body { margin: 0 } svg { display: block; break-after: page }</style></head><body>'
        + "".join(pages) + '</body></html>')
(HERE / "labels.html").write_text(html, encoding="utf-8")
print(f"Wrote labels.html: {len(LABELS)} word labels, the wordmark, the EMP ring and wrap, the front plate")
if CHROME.exists():
    subprocess.run([str(CHROME), "--headless", "--no-pdf-header-footer", f"--print-to-pdf={HERE / 'labels.pdf'}",
                    (HERE / "labels.html").as_uri()], check=True, capture_output=True)
    print("Wrote labels.pdf")
