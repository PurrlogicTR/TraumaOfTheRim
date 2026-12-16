"""Build the Steam Workshop images of Trauma of the Rim (Vanilla Expanded page layout, series of Purpose of the Rim).

Usage: python Workshop/mockup/build.py   (from the repository root)
Writes Workshop/images/*.png. Text comes from Defs/ and Workshop/description.bbcode.
The thumbnail art is src/vignette-c.png, built from game textures by make_scene_c.py.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps

sys.path.insert(0, "D:/Dev/Jarvis/teams/_archive/bob-renderer/thumbs")
import rimtex  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
HERE = ROOT / "Workshop" / "mockup"
OUT = ROOT / "Workshop" / "images"
TEX = ROOT / "Textures"
SCENE_C = HERE / "src" / "vignette-c.png"
SHOT = ROOT / "Workshop" / "screenshots" / "psyche-conditions.png"

TITLE_FONT = HERE / "fonts" / "RussoOne-Regular.ttf"
WIN = Path("C:/Windows/Fonts")

RED = (179, 38, 30)  # the series capsule colour of Trauma
RED_LIGHT = (255, 150, 128)
RED_DARK = (104, 14, 10)
NAVY = (23, 26, 38)


def font(path, size):
    return ImageFont.truetype(str(path), size)


def gradient_text(size, text, fnt, top, bottom, stroke, shadow=True):
    """Text filled with a vertical gradient, thick black outline and drop shadow, on transparent RGBA."""
    w, h = size
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    mask = Image.new("L", size, 0)
    d = ImageDraw.Draw(mask)
    bbox = d.textbbox((0, 0), text, font=fnt, stroke_width=stroke)
    tx = (w - (bbox[2] - bbox[0])) // 2 - bbox[0]
    ty = (h - (bbox[3] - bbox[1])) // 2 - bbox[1]
    outline = Image.new("L", size, 0)
    ImageDraw.Draw(outline).text((tx, ty), text, font=fnt, fill=255, stroke_width=stroke, stroke_fill=255)
    d.text((tx, ty), text, font=fnt, fill=255)
    if shadow:
        sh = outline.filter(ImageFilter.GaussianBlur(stroke * 1.2))
        layer.paste((0, 0, 0, 200), (stroke // 2, stroke), sh)
    layer.paste((10, 10, 12, 255), (0, 0), outline)
    grad = Image.new("RGBA", size)
    gd = ImageDraw.Draw(grad)
    y0, y1 = ty + bbox[1], ty + bbox[3]
    for y in range(h):
        t = min(1, max(0, (y - y0) / max(1, y1 - y0)))
        gd.line([(0, y), (w, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)) + (255,))
    layer.paste(grad, (0, 0), mask)
    return layer


def vignette(w, h, art):
    """VE-style thumbnail: stacked outlined title in the bottom third, the cast in scene above."""
    s = 2
    W, H = w * s, h * s
    ch = int(art.width / (W / H))
    top = min(int(art.height * 0.02), art.height - ch)
    img = art.crop((0, top, art.width, top + ch)).resize((W, H), Image.LANCZOS).convert("RGBA")

    shade = Image.new("L", (W, H), 0)
    sd = ImageDraw.Draw(shade)
    for y in range(H):
        t = max(0, (y - H * 0.58) / (H * 0.50))
        sd.line([(0, y), (W, y)], fill=int(170 * t ** 1.3))
    img.paste((8, 10, 18, 255), (0, 0), shade)

    k = 0.72
    main = gradient_text((W, int(H * 0.32 * k)), "TRAUMA", font(TITLE_FONT, int(H * 0.25 * k)),
                         RED_LIGHT, RED_DARK, stroke=int(H * 0.016 * k))
    img.alpha_composite(main, (0, int(H * 0.615)))

    line_y = int(H * 0.85)
    d = ImageDraw.Draw(img)
    d.rectangle([int(W * 0.06), line_y - 3 * s, int(W * 0.94), line_y + 3 * s], fill=(12, 12, 14, 255))
    d.rectangle([int(W * 0.06) + s, line_y - 1 * s, int(W * 0.94) - s, line_y + 1 * s], fill=(222, 226, 232, 255))

    sub = gradient_text((W, int(H * 0.17 * k)), "OF THE RIM", font(TITLE_FONT, int(H * 0.105 * k)),
                        (250, 252, 255), (160, 168, 180), stroke=int(H * 0.012 * k))
    img.alpha_composite(sub, (0, int(H * 0.86)))
    return img.resize((w, h), Image.LANCZOS).convert("RGB")


def with_alpha(im, k):
    im = im.copy()
    im.putalpha(im.getchannel("A").point(lambda v: int(v * k)))
    return im


def banner_strip():
    """Background strip shared by every section banner: the game's concrete, dark, with two of its ground cracks."""
    conc = rimtex.load("Terrain/Surfaces/Concrete").convert("L").resize((800, 800), Image.LANCZOS)
    band = ImageOps.colorize(ImageOps.autocontrast(conc.crop((0, 380, 800, 420)), cutoff=1),
                             (24, 24, 28), (86, 86, 92)).convert("RGBA")
    for name, size, rot, pos, k in [("GroundCrackA", 170, 0, (470, -65), 0.55), ("GroundCrackC", 130, 80, (600, -45), 0.5)]:
        crack = rimtex.load(f"Things/Mote/GroundCracks/{name}").rotate(rot).resize((size, size), Image.LANCZOS)
        band.alpha_composite(with_alpha(crack, k), pos)
    fade = Image.new("L", band.size, 0)
    fd = ImageDraw.Draw(fade)
    for x in range(800):
        fd.line([(x, 0), (x, 40)], fill=int(230 * max(0, 1 - x / 380)))
    band.paste((12, 10, 14, 255), (0, 0), fade)
    return band


def banner(label, strip, icon):
    """Section banner: title, a discreet blood spatter from the game's filth, the trauma medallion, a red rule."""
    img = strip.copy()
    blood = (120, 10, 8)
    spat = tint(rimtex.load("Things/Filth/Spatter/SpatterB"), blood).resize((46, 46), Image.LANCZOS)
    img.alpha_composite(with_alpha(spat, 0.85), (700, -4))
    drop = tint(rimtex.load("Things/Filth/Spatter/SpatterC"), blood).resize((22, 22), Image.LANCZOS)
    img.alpha_composite(with_alpha(drop, 0.8), (676, 16))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 38, 800, 40], fill=RED)
    d.text((14, 20), label, font=font(TITLE_FONT, 22), fill=(245, 245, 245), anchor="lm",
           stroke_width=2, stroke_fill=(8, 8, 10))
    d.ellipse([761, 1, 799, 39], fill=(30, 22, 26), outline=RED, width=2)
    ic = icon.resize((28, 28), Image.LANCZOS)
    img.alpha_composite(ic, (766, 6))
    return img.convert("RGB")


def tint(icon, colour):
    """Recolour a white mod icon, keeping its alpha and its dark details."""
    icon = icon.convert("RGBA")
    grey = icon.convert("L")
    col = Image.new("RGBA", icon.size, colour + (255,))
    black = Image.new("RGBA", icon.size, (0, 0, 0, 255))
    out = Image.composite(col, black, grey.point(lambda v: 255 if v > 90 else 0))
    out.putalpha(icon.getchannel("A"))
    return out


def map_backdrop(w, h):
    """Darkened in-game map that fades into night blue, as in VE showcase images."""
    shot = Image.open(SHOT).convert("RGB")
    crop = shot.crop((640, 120, 1600, 660))
    scale = max(w / crop.width, (h * 0.75) / crop.height)
    crop = crop.resize((int(crop.width * scale), int(crop.height * scale)), Image.LANCZOS)
    crop = crop.crop((0, 0, w, min(h, crop.height)))
    crop = Image.blend(crop, Image.new("RGB", crop.size, (12, 10, 18)), 0.4)
    img = Image.new("RGBA", (w, h), NAVY + (255,))
    img.paste(crop, (0, 0))
    fade = Image.new("L", (w, h), 0)
    fd = ImageDraw.Draw(fade)
    for y in range(h):
        t = min(1, max(0, (y - h * 0.18) / (h * 0.42)))
        fd.line([(0, y), (w, y)], fill=int(255 * t))
    img.paste(NAVY + (255,), (0, 0), fade)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w - 1, h - 1], outline=(62, 58, 70), width=2)
    d.rectangle([16, 18, 21, h - 18], fill=(90, 70, 76, 160))
    return img


def wrap(text, fnt, width):
    words, lines, cur = text.split(), [], ""
    for wd in words:
        trial = (cur + " " + wd).strip()
        if fnt.getlength(trial) <= width:
            cur = trial
        else:
            lines.append(cur)
            cur = wd
    lines.append(cur)
    return lines


def showcase(header, entries, h=560, icon_colour=(244, 240, 236)):
    """Entries are (icon path, title, tag, body text). Built bottom-up like the VE faction showcase."""
    w = 800
    img = map_backdrop(w, h)
    d = ImageDraw.Draw(img)
    d.text((48, 40), header, font=font(TITLE_FONT, 34), fill=(250, 250, 250), stroke_width=3, stroke_fill=(8, 8, 10))
    d.rectangle([48, 88, 48 + 90, 92], fill=RED)

    f_title = font(WIN / "arial.ttf", 27)
    f_tag = font(WIN / "arial.ttf", 20)
    f_body = font(WIN / "ariali.ttf", 16)
    blocks = []
    for icon, title, tag, body in entries:
        lines = wrap(body, f_body, 630)
        blocks.append((icon, title, tag, lines, 44 + len(lines) * 21 + 16))
    y = h - 22 - sum(b[4] for b in blocks) - 16 * (len(blocks) - 1)
    for icon, title, tag, lines, bh in blocks:
        ic = Image.open(icon).convert("RGBA")
        ic = (tint(ic, icon_colour) if icon_colour else ic).resize((56, 56), Image.LANCZOS)
        img.alpha_composite(ic, (44, y - 6))
        d.text((112, y + 20), title, font=f_title, fill=(250, 250, 250), anchor="lm")
        tw = f_title.getlength(title)
        d.text((112 + tw + 10, y + 22), tag, font=f_tag, fill=(186, 176, 180), anchor="lm")
        box = Image.new("RGBA", (650, bh - 44), (16, 14, 22, 205))
        img.alpha_composite(box, (110, y + 44))
        d.rectangle([110, y + 44, 760, y + bh], outline=(112, 96, 104), width=1)
        for i, line in enumerate(lines):
            d.text((122, y + 52 + i * 21), line, font=f_body, fill=(236, 232, 234))
        y += bh + 16
    return img.convert("RGB")


def tab_showcase():
    """The real Psyche tab, framed as an interface showcase rather than a raw screenshot."""
    w, h = 800, 600
    img = map_backdrop(w, h)
    d = ImageDraw.Draw(img)
    d.text((48, 40), "THE PSYCHE TAB", font=font(TITLE_FONT, 34), fill=(250, 250, 250),
           stroke_width=3, stroke_fill=(8, 8, 10))
    d.rectangle([48, 88, 138, 92], fill=RED)
    panel = Image.open(SHOT).convert("RGB").crop((0, 110, 540, 650))
    pw = 450
    panel = panel.resize((pw, int(panel.height * pw / panel.width)), Image.LANCZOS)
    px, py = 48, 116
    glow = Image.new("RGBA", (pw + 24, panel.height + 24), (0, 0, 0, 0))
    ImageDraw.Draw(glow).rectangle([12, 12, pw + 12, panel.height + 12], fill=(0, 0, 0, 220))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(8)), (px - 6, py - 4))
    img.paste(panel, (px, py))
    d.rectangle([px - 1, py - 1, px + pw, py + panel.height], outline=RED, width=2)
    f_body = font(WIN / "ariali.ttf", 17)
    text = "Both are the Psyche tab of a colonist: conditions on the left, personality on the right."
    lines = wrap(text, f_body, 230)
    box_h = 24 + len(lines) * 23
    bx, by = 520, py + 40
    img.alpha_composite(Image.new("RGBA", (256, box_h), (16, 14, 22, 205)), (bx, by))
    d.rectangle([bx, by, bx + 256, by + box_h], outline=(112, 96, 104), width=1)
    for i, line in enumerate(lines):
        d.text((bx + 10, by + 12 + i * 23), line, font=f_body, fill=(236, 232, 234))
    return img.convert("RGB")


def save(img, name):
    path = OUT / name
    img.quantize(256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.FLOYDSTEINBERG).save(path, optimize=True)
    print(f"{name}: {img.size[0]}x{img.size[1]}, {path.stat().st_size // 1024} KB")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    # Thumbnail A (series capsule) is cropped and rendered by T:/Dev/_tools/vignette-cadrage.
    art = Image.open(SCENE_C).convert("RGB")
    save(vignette(630, 330, art), "thumbnail_C_630x330.png")
    save(vignette(640, 360, art), "Preview_C_640x360.png")

    strip = banner_strip()
    head = tint(Image.open(TEX / "UI" / "Conditions" / "Trauma_PTSD.png"), (245, 240, 236))
    for label in ["DETAILS", "CONTENTS", "DARK SIDE", "COMPATIBILITY", "KNOWN ISSUES", "FAQ", "CREDITS"]:
        save(banner(label, strip, head), f"banner_{label.lower().replace(' ', '_')}.png")

    cond = TEX / "UI" / "Conditions"
    save(showcase("12 CONDITIONS", [
        (cond / "Trauma_PTSD.png", "Combat trauma", "(condition)",
         "A deep, lasting wound left by surviving the unsurvivable. The mind stays braced for a threat "
         "that has already passed. Sudden memories, hypervigilance, and a body that will not stand down."),
        (cond / "Trauma_SurvivorGuilt.png", "Survivor's guilt", "(condition)",
         "The unbearable weight of having lived when others did not. Their faces return in quiet moments, "
         "asking a question with no answer. It dulls slowly, with time and the care of others."),
        (cond / "Trauma_Nightmares.png", "Chronic nightmares", "(condition)",
         "Sleep brings no rest, only the same terrors replayed night after night. Waking exhausted, "
         "dreading the dark, the body never fully recovers. Bad sleep feeds bad days feeds worse sleep."),
    ]), "showcase_conditions.png")

    drug = TEX / "Things" / "Item" / "Drug"
    save(showcase("OPTIONAL CARE", [
        (TEX / "Things" / "Building" / "Furniture" / "Trauma_PsychDesk_south.png", "Therapy desk", "(building)",
         "A calm desk for counseling sessions. A skilled therapist works faster and reaches deeper relief "
         "here. Better craftsmanship improves the outcome."),
        (drug / "Trauma_Antidepressant" / "Trauma_Antidepressant_a.png", "Antidepressant", "(drug)",
         "A psychiatric compound that slowly lifts the weight of depression and grief. It works over days, "
         "not minutes. Used alone against bipolar swings it can tip a colonist into a manic high."),
        (drug / "Trauma_Anxiolytic" / "Trauma_Anxiolytic_a.png", "Anxiolytic", "(drug)",
         "A fast-acting calming agent. It cuts through anxiety and panic on the spot and softens the "
         "hypervigilance of combat trauma. Of little use against depression, which it can quietly deepen."),
    ], icon_colour=None), "showcase_care.png")

    ops = TEX / "UI" / "Operations"
    save(showcase("DARK SIDE", [
        (ops / "Trauma_Op_Lobotomy.png", "Lobotomize", "(surgery)",
         "Cut away part of the brain to break the will for good. Leaves a docile, slow husk. "
         "High chance of death."),
        (ops / "Trauma_Op_Condition.png", "Condition through terror", "(surgery)",
         "Break someone down through sustained terror. Repeated sessions leave them permanently cowed "
         "and compliant."),
        (ops / "Trauma_Op_Vivisect.png", "Perform vivisection", "(surgery)",
         "Cut a living subject open to harvest usable material. Maims or kills, and yields neutroamine "
         "and chemfuel. The work teaches a great deal."),
    ], icon_colour=(236, 120, 104)), "showcase_dark_side.png")

    save(tab_showcase(), "showcase_psyche_tab.png")


if __name__ == "__main__":
    main()
