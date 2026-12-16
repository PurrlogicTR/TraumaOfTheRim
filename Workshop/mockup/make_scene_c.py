"""Thumbnail scene for variant C: the "of the Rim" cast (cast.json) after a night raid.

Usage: python Workshop/mockup/make_scene_c.py   (needs RimWorld 1.7 Assets.zip and rimtex.py)
Writes Workshop/mockup/src/vignette-c.png (1280x720, no text), which build.py reads.
Every sprite is a game or mod texture; pawns come from pawnkit.py, the shared series cast.
The camera is closer than in play (one cell = 200 px) so the pawns read at thumbnail size.
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

from pawnkit import load_cast, render

sys.path.insert(0, "D:/Dev/Jarvis/teams/_archive/bob-renderer/thumbs")
import rimtex  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent / "src" / "vignette-c.png"
MOD_TEX = ROOT / "Textures"
RED = (179, 38, 30)
W, H = 1280, 720
C = 200  # pixels per game cell
PAWN_H = 1.5 * C * (128 + 23) / 128  # 1.5-cell body frame plus the head lift

SANDBAG = (150, 132, 98)
BLOOD = (112, 8, 8)


def tint(img, rgb):
    out = ImageChops.multiply(img, Image.new("RGBA", img.size, rgb + (255,)))
    out.putalpha(img.getchannel("A"))
    return out


def tex(rel, colour=None):
    """Game texture by path, or a mod texture when rel starts with 'mod:'."""
    if rel.startswith("mod:"):
        im = Image.open(MOD_TEX / (rel[4:] + ".png")).convert("RGBA")
    else:
        im = rimtex.load(rel)
    return tint(im, colour) if colour else im


def sized(im, width):
    return im.resize((round(width), round(im.height * width / im.width)), Image.LANCZOS)


def drop_shadow(canvas, im, x, y, alpha=110, blur=8, dx=5, dy=9):
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
    sh.putalpha(im.getchannel("A").point(lambda v: v * alpha // 255))
    canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(blur)), (x + dx, y + dy))


def place(canvas, rel, cx, cy, width_cells, colour=None, shadow=True, angle=0):
    im = sized(tex(rel, colour), width_cells * C)
    if angle:
        im = im.rotate(angle, expand=True, resample=Image.BICUBIC)
    x, y = round(cx * C - im.width / 2), round(cy * C - im.height / 2)
    if shadow:
        drop_shadow(canvas, im, x, y)
    canvas.alpha_composite(im, (x, y))


def stand(canvas, pawn, cx, cy):
    """Pawn whose body centre sits on cell (cx, cy), with the game's soft contact shadow."""
    x = round(cx * C - pawn.width / 2)
    y = round(cy * C + 0.75 * C - pawn.height)
    pad = 20  # room for the blur, or the shadow ends in a hard rectangle
    foot = Image.new("RGBA", (round(0.9 * C) + 2 * pad, round(0.3 * C) + 2 * pad))
    ImageDraw.Draw(foot).ellipse([pad, pad, foot.width - pad, foot.height - pad], fill=(0, 0, 0, 95))
    canvas.alpha_composite(foot.filter(ImageFilter.GaussianBlur(6)),
                           (round(cx * C - foot.width / 2), round(cy * C + 0.33 * C) - pad))
    canvas.alpha_composite(pawn, (x, y))


def ground():
    tile = tex("Terrain/Surfaces/Soil").resize((4 * C, 4 * C), Image.LANCZOS)
    img = Image.new("RGBA", (W, H))
    for y in range(0, H, tile.height):
        for x in range(0, W, tile.width):
            img.alpha_composite(tile, (x, y))
    return img


def sandbag_line(img, y_cells):
    """Straight sandbag barricade: the east-west run of the game's sandbag atlas, tiled."""
    atlas = tex("Things/Building/Linked/Sandbags_Atlas", SANDBAG)
    piece = atlas.crop((300, 140, 364, 240))
    h = round(C * 0.6)
    piece = piece.resize((round(piece.width * h / piece.height), h), Image.LANCZOS)
    row = Image.new("RGBA", (W + piece.width, h))
    for x in range(0, row.width, piece.width):
        row.alpha_composite(piece, (x, 0))
    y = round(y_cells * C - h / 2)
    drop_shadow(img, row, 0, y)
    img.alpha_composite(row, (0, y))


def light(img, cx, cy, radius, colour, strength):
    layer = Image.new("RGBA", img.size, colour + (0,))
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).ellipse([cx - radius, cy - radius, cx + radius, cy + radius], fill=strength)
    layer.putalpha(mask.filter(ImageFilter.GaussianBlur(radius * 0.45)))
    img.alpha_composite(layer)


def emblem(img, cx, cy, size):
    """The mod's combat trauma icon, white with a red halo, as the series laurel is for Purpose."""
    icon = sized(tex("mod:UI/Conditions/Trauma_PTSD"), size)
    x, y = cx - icon.width // 2, cy - icon.height // 2
    halo = Image.new("RGBA", img.size, RED + (0,))
    mask = Image.new("L", img.size, 0)
    mask.paste(icon.getchannel("A"), (x, y))
    halo.putalpha(mask.filter(ImageFilter.GaussianBlur(22)).point(lambda v: min(255, v * 2)))
    img.alpha_composite(halo)
    img.alpha_composite(icon, (x, y))


def main():
    cast = load_cast()
    img = ground()
    sandbag_line(img, 0.22)

    # Aftermath of the raid, left: blood, the dropped rifle, a torch still burning.
    place(img, "Things/Filth/PoolSoft/PoolSoftA", 1.55, 1.95, 1.1, BLOOD, shadow=False)
    place(img, "Things/Filth/Spatter/SpatterA", 0.9, 1.7, 0.7, BLOOD, shadow=False)
    place(img, "Things/Filth/Spatter/SpatterB", 2.35, 1.0, 0.6, BLOOD, shadow=False)
    place(img, "Things/Filth/RubbleSandbags/SandbagsA", 2.6, 0.75, 0.6, SANDBAG)
    place(img, "Things/Item/Equipment/WeaponRanged/AssaultRifle", 0.95, 1.95, 0.95, angle=25)
    place(img, "Things/Building/Misc/TorchLamp", 0.45, 0.95, 0.6)

    # Care, right: the therapy desk and its medicine.
    place(img, "mod:Things/Building/Furniture/Trauma_PsychDesk_south", 5.0, 1.15, 1.4)

    # Night grade, then the fire and the desk lamp.
    img = Image.blend(img, Image.new("RGBA", img.size, (10, 14, 30, 255)), 0.42)
    light(img, round(0.45 * C), round(0.95 * C), round(1.6 * C), (255, 150, 70), 140)
    light(img, round(5.0 * C), round(1.0 * C), round(1.3 * C), (255, 214, 150), 80)
    light(img, round(3.0 * C), round(0.95 * C), round(1.4 * C), RED, 70)

    emblem(img, round(3.0 * C), round(0.92 * C), 280)

    # Cast: the soldier (10) after her first raid, the healer (1) holding her steady,
    # the scholar (5) waiting behind the therapy desk, the loner (8) come to talk.
    stand(img, render(cast["10"], PAWN_H), 1.45, 1.3)
    stand(img, render(cast["1"], PAWN_H), 2.0, 1.38)
    scholar = render(cast["5"], PAWN_H)
    stand(img, scholar, 5.0, 0.72)
    place(img, "mod:Things/Building/Furniture/Trauma_PsychDesk_south", 5.0, 1.15, 1.4, shadow=False)
    place(img, "mod:Things/Item/Drug/Trauma_Anxiolytic/Trauma_Anxiolytic_a", 4.72, 1.08, 0.32, shadow=False)
    stand(img, render(cast["8"], PAWN_H), 5.95, 1.45)

    edge = Image.new("L", img.size, 0)
    ImageDraw.Draw(edge).ellipse([-W * 0.2, -H * 0.4, W * 1.2, H * 1.3], fill=255)
    edge = Image.eval(edge.filter(ImageFilter.GaussianBlur(110)), lambda v: 255 - v)
    img.paste((6, 8, 18, 255), (0, 0), edge.point(lambda v: v * 120 // 255))
    img.convert("RGB").save(OUT)
    print(OUT, img.size)


if __name__ == "__main__":
    main()
