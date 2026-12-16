"""Render the Purpose of the Rim cast (cast.json) from real RimWorld textures, for thumbnails.

Usage as a module:  from pawnkit import load_cast, render; img = render(load_cast()["3"], height=300)
Usage as a script:  python Workshop/mockup/pawnkit.py [OUT.png]   (sheet of the whole cast, check render)
Needs RimWorld 1.7 Assets.zip and rimtex.py. Layering follows the game: body, apparel in order,
head, beard, hair unless headgear covers it (face masks keep it), headgear.
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, "D:/Dev/Jarvis/teams/_archive/bob-renderer/thumbs")
import rimtex  # noqa: E402

HERE = Path(__file__).resolve().parent
CAST = HERE / "cast.json"
HUMAN = "Things/Pawn/Humanlike/"
LIFT = round(0.34 * 128 / 1.5)  # head offset above the body, south view, in source pixels
FACE_GEAR = {"ClothMask", "WarMask"}


def load_cast(path=CAST):
    """Cast pawns by id ("1" to "10")."""
    data = json.loads(Path(path).read_text(encoding="utf-8"))
    return {p["id"]: p for p in data["pawns"]}


def _layer(rel, rgb):
    img = rimtex.load(rel)
    if img.size != (128, 128):  # beards, capes and hoods ship at higher resolution for the same mesh
        img = img.resize((128, 128), Image.LANCZOS)
    out = ImageChops.multiply(img, Image.new("RGBA", img.size, tuple(rgb) + (255,)))
    out.putalpha(img.getchannel("A").point(lambda v: 0 if v < 12 else v))  # drop compression noise
    return out


def _apparel(folder, body):
    for b in (body, body.lower()):  # the game's file names mix case (FlakJacket_male, Duster_Male)
        rel = f"{HUMAN}Apparel/{folder}/{folder}_{b}_south"
        try:
            rimtex.load(rel)
            return rel
        except FileNotFoundError:
            continue
    raise FileNotFoundError(f"{folder} for body {body}")


def head_only(p, height):
    """Head, beard and hair of a pawn, e.g. for a patient lying in bed."""
    img = Image.new("RGBA", (128, 128))
    img.alpha_composite(_layer(f"{HUMAN}Heads/{p['head']}_south", p["skin"]))
    if p["beard"]:
        img.alpha_composite(_layer(f"{HUMAN}Beards/{p['beard']}_south", p["hair_colour"]))
    if p["hair"]:
        img.alpha_composite(_layer(f"{HUMAN}Hairs/{p['hair']}_south", p["hair_colour"]))
    return _scale(img, height * 128 / (128 + LIFT))


def render(p, height):
    """South view of a cast pawn, `height` pixels tall for the full 128 + head-lift frame."""
    img = Image.new("RGBA", (128, 128 + LIFT))
    img.alpha_composite(_layer(f"{HUMAN}Bodies/Naked_{p['body']}_south", p["skin"]), (0, LIFT))
    for a in p["apparel"]:
        img.alpha_composite(_layer(_apparel(a["folder"], p["body"]), a["colour"]), (0, LIFT))
    img.alpha_composite(_layer(f"{HUMAN}Heads/{p['head']}_south", p["skin"]))
    if p["beard"]:
        img.alpha_composite(_layer(f"{HUMAN}Beards/{p['beard']}_south", p["hair_colour"]))
    gear = p["headgear"]
    if p["hair"] and (not gear or gear["folder"] in FACE_GEAR):
        img.alpha_composite(_layer(f"{HUMAN}Hairs/{p['hair']}_south", p["hair_colour"]))
    if gear:
        img.alpha_composite(_layer(f"{HUMAN}Apparel/{gear['folder']}/{gear['file']}_south", gear["colour"]))
    return _scale(img, height)


def _scale(img, height):
    w = round(img.width * height / img.height)
    out = img.resize((w, round(height)), Image.LANCZOS)
    if height > img.height * 1.5:  # keep the game's crisp outline when enlarged
        out = out.filter(ImageFilter.UnsharpMask(radius=1.2, percent=60, threshold=2))
    return out


def sheet(out):
    cast = load_cast()
    cell_w, cell_h, cols = 300, 420, 5
    img = Image.new("RGBA", (cell_w * cols, cell_h * 2), (128, 128, 128, 255))
    d = ImageDraw.Draw(img)
    font = ImageFont.truetype(str(HERE / "fonts" / "RussoOne-Regular.ttf"), 48)
    for i, (pid, p) in enumerate(cast.items()):
        pawn = render(p, 330)
        x0, y0 = (i % cols) * cell_w, (i // cols) * cell_h
        img.alpha_composite(pawn, (x0 + (cell_w - pawn.width) // 2, y0 + 6))
        d.text((x0 + cell_w // 2, y0 + 380), f"{pid} {p['drive']}", font=font.font_variant(size=30),
               fill=(255, 255, 255), anchor="mm", stroke_width=3, stroke_fill=(20, 20, 22))
    img.convert("RGB").save(out, optimize=True)
    print(out, img.size)


if __name__ == "__main__":
    sheet(sys.argv[1] if len(sys.argv) > 1 else HERE / "cast.png")
