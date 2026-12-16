"""Turn Workshop/description.bbcode into the Steam-like mockup page Workshop/mockup/index.html.

Usage: python Workshop/mockup/render_mockup.py   (from the repository root)
The page text is the bbcode itself, so the mockup never drifts from what will be pasted on Steam.
[img]URL_TO_FILL/<file>[/img] resolves to Workshop/images/<file> or Workshop/screenshots/<file>.
"""
import html
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HERE = ROOT / "Workshop" / "mockup"
TITLE = "Trauma of the Rim"
ACCENT = "#b3261e"

HEAD = """<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Trauma Workshop Mockup</title>
<style>
  :root { --bg: #1b2838; --panel: #16202d; --text: #acb2b8; --bright: #ffffff; --link: #66c0f4; --accent: ACCENT; }
  * { box-sizing: border-box; }
  body { margin: 0; background: var(--bg); color: var(--text); font: 14px/1.5 Arial, Helvetica, sans-serif; }
  .page { max-width: 948px; margin: 0 auto; padding: 24px 16px 64px; }
  .variants { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 28px; }
  .variants figure { margin: 0; }
  .variants img { display: block; width: 100%; height: auto; border-radius: 2px; }
  .variants figcaption { margin-top: 6px; font-size: 13px; color: var(--bright); }
  .variants figcaption span { color: #8f98a0; }
  .head { display: flex; gap: 20px; align-items: flex-start; margin-bottom: 18px; }
  .head img { width: 315px; max-width: 45%; height: auto; border-radius: 2px; }
  .head h1 { color: var(--bright); font-size: 26px; font-weight: normal; margin: 0 0 6px; }
  .head .meta { font-size: 12px; color: #8f98a0; }
  .head .btn { display: inline-block; margin-top: 14px; padding: 6px 16px; background: linear-gradient(#75b022, #588a1b); color: #d2efa9; border-radius: 2px; font-size: 15px; }
  .desc { background: var(--panel); padding: 16px; width: 100%; max-width: 832px; }
  .desc img { display: block; max-width: 100%; height: auto; margin: 0 0 12px; }
  .desc img.banner { margin-top: 22px; }
  .desc img.banner:first-child { margin-top: 0; }
  .desc p { margin: 0 0 12px; }
  .desc b { color: var(--bright); }
  .desc ul { margin: 0 0 12px; padding-left: 0; list-style: none; }
  .desc li { margin: 0 0 6px; }
  .desc a { color: var(--link); text-decoration: none; }
  @media (max-width: 600px) { .variants { grid-template-columns: 1fr; } .head { flex-direction: column; } .head img { max-width: 100%; width: 100%; } }
</style>
</head>
<body>
<div class="page">
  <div class="variants">
    <figure><img src="../images/thumbnail_A_630x330.png" alt="Thumbnail variant A"><figcaption>A <span>series capsule, cropped</span></figcaption></figure>
    <figure><img src="../images/thumbnail_C_630x330.png" alt="Thumbnail variant C"><figcaption>C <span>the series cast, real game sprites</span></figcaption></figure>
  </div>
  <div class="head">
    <img src="../images/thumbnail_C_630x330.png" alt="TITLE thumbnail">
    <div>
      <h1>TITLE</h1>
      <div class="meta">Mod, 1.6, 1.7 &middot; Created by Fandeline</div>
      <span class="btn">+ Subscribe</span>
    </div>
  </div>
  <div class="desc">
"""
FOOT = """  </div>
</div>
</body>
</html>
"""


def inline(text):
    text = html.escape(text, quote=False)
    text = re.sub(r"\[b\](.*?)\[/b\]", r"<b>\1</b>", text)
    return re.sub(r"\[url=(.*?)\](.*?)\[/url\]", r'<a href="\1">\2</a>', text)


def image(name):
    for folder in ("images", "screenshots"):
        if (ROOT / "Workshop" / folder / name).exists():
            cls = ' class="banner"' if name.startswith("banner_") else ""
            return f'    <img{cls} src="../{folder}/{name}" alt="{name[:-4]}">'
    raise FileNotFoundError(name)


def main():
    out = []
    for line in (ROOT / "Workshop" / "description.bbcode").read_text(encoding="utf-8").splitlines():
        line = line.strip()
        m = re.fullmatch(r"\[img\]URL_TO_FILL/(.+?)\[/img\]", line)
        if m:
            out.append(image(m.group(1)))
        elif line == "[list]":
            out.append("    <ul>")
        elif line == "[/list]":
            out.append("    </ul>")
        elif line.startswith("[*]"):
            out.append(f"      <li>- {inline(line[3:])}</li>")
        elif line:
            out.append(f"    <p>{inline(line)}</p>")
    page = HEAD.replace("ACCENT", ACCENT).replace("TITLE", TITLE) + "\n".join(out) + "\n" + FOOT
    (HERE / "index.html").write_text(page, encoding="utf-8")
    print(HERE / "index.html")


if __name__ == "__main__":
    main()
