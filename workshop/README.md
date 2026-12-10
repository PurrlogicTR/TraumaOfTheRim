# Workshop images

Images for the Steam Workshop page of Trauma of the Rim, 640 px wide like the Vanilla Expanded infographics.
Art direction: the colony medic's ledger (chosen by Théo among two proposals): pale kraft paper, rubber stamps, manila tags that carry the sprites, the key number in stamp red.

Rules for everything in this folder:

- Only real textures: the mod's own sprites and icons from `Textures/`, read in place by the pages. No generated or AI images, no copy of the game's art. Paper and ink are drawn by code (CSS and SVG turbulence filters), not images.
- Every figure comes from the mod's code and Defs, not from `About/About.xml`. `src/data.js` lists its source files.
- Text stays in English and short. The essential text of the Workshop page itself lives in the description, not in these images.
- Legibility first: sentences and the list of conditions are set in Atkinson Hyperlegible at 15 to 16 px in dark ink on pale paper. The typewriter face (Courier Prime) is only for small labels, Bevan only for titles and numbers.

## Files

| Path | What |
|---|---|
| `src/data.js` | The content (drugs, conditions, figures) and the helpers |
| `src/style-a.css` | The look: colors, fonts, tags, stamps, banner |
| `src/medicine-a.html` | Infographic of the 6 drugs: what each treats and does |
| `src/bar-contents-a.html` | `CONTENTS` section banner, 640x40, torn ends transparent |
| `img/*.png` | Rendered images, the ones the Workshop page points to |
| `render.cjs` | Renders `src/*.html` to `img/*.png` |

## Render

```
NODE_PATH=<folder with playwright-core>[;<folder with sharp>] node workshop/render.cjs [medicine-a] [bar-contents-a]
```

Set `CHROMIUM_PATH` to a Chromium or headless shell executable if Playwright's default browser is not installed.
`sharp` is optional: with it the textured images are packed to a palette (about a third of the size).
The open fonts (SIL OFL) are downloaded once into `workshop/.fonts/`, which is not tracked.

## Using the images on the Workshop page

The images are served from this public repository, so keep the paths stable (never rename the repository, the branch or the files):

```
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-contents-a.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/medicine-a.png[/img]
```

They only resolve once this folder is on `main`.
