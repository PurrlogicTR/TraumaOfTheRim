# Workshop images

Images for the Steam Workshop page of Trauma of the Rim, in the style of the Vanilla Expanded pages:
640 px wide infographics and section banners on the dark Steam navy, cream name pills, green octagon badges.

Rules for everything in this folder:

- Only real textures: the mod's own sprites and icons from `Textures/`, read in place by the pages. No generated or AI images, no copy of the game's art.
- Every figure comes from the mod's code and Defs, not from `About/About.xml`. A page that shows figures lists its source files in a comment.
- Text stays in English and short. The essential text of the Workshop page itself lives in the description, not in these images.

## Files

| Path | What |
|---|---|
| `src/style.css` | Shared look (colors, pills, badges, banner) |
| `src/medicine.html` | Infographic: the 6 drugs, what each treats and does (data at the top of the script) |
| `src/bar-contents.html` | `CONTENTS` section banner, 640x40, transparent corners |
| `img/*.png` | Rendered images, the ones the Workshop page points to |
| `render.cjs` | Renders `src/*.html` to `img/*.png` |

## Render

```
NODE_PATH=<folder that contains playwright-core> node workshop/render.cjs [medicine] [bar-contents]
```

Set `CHROMIUM_PATH` to a Chromium or headless shell executable if Playwright's default browser is not installed.
The open fonts (Russo One, Rajdhani, Arimo, SIL OFL) are downloaded once into `workshop/.fonts/`, which is not tracked.

## Using the images on the Workshop page

The images are served from this public repository, so keep the paths below stable (never rename the repository, the branch or the files):

```
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-contents.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/medicine.png[/img]
```

They only resolve once this folder is on `main`.
