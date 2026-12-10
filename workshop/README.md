# Workshop images

Images for the Steam Workshop page of Trauma of the Rim, 640 px wide like the Vanilla Expanded infographics.
Two art directions are on the table for the medicine infographic; one will be kept.

Rules for everything in this folder:

- Only real textures: the mod's own sprites and icons from `Textures/`, read in place by the pages. No generated or AI images, no copy of the game's art. Paper, steel and ink are drawn by code (CSS and SVG turbulence filters), not images.
- Every figure comes from the mod's code and Defs, not from `About/About.xml`. `src/data.js` lists its source files.
- Text stays in English and short. The essential text of the Workshop page itself lives in the description, not in these images.

## The two directions

| | A, the medic's ledger | B, the supply cabinet |
|---|---|---|
| Idea | A colony medic's ledger: kraft paper, typed entries, rubber stamps, manila tags that carry the sprites | A riveted steel medicine cabinet from the colony stores: stenciled paint, amber label plates, perforated bins |
| Palette | Paper, one brown ink, one stamp red | Gunmetal, off-white paint, one amber |
| Type | Bevan (wood-type slab), Courier Prime (typewriter) | Big Shoulders Stencil, Barlow Semi Condensed |
| Composition | One entry per drug, tag alternating left and right, the key number in red | Six bays in two columns, the key number in amber |
| Files | `medicine-a.png`, `bar-contents-a.png` | `medicine-b.png`, `bar-contents-b.png` |

## Files

| Path | What |
|---|---|
| `src/data.js` | The content (drugs, conditions, figures) and the helpers shared by both directions |
| `src/style-a.css`, `src/medicine-a.html`, `src/bar-contents-a.html` | Direction A |
| `src/style-b.css`, `src/medicine-b.html`, `src/bar-contents-b.html` | Direction B |
| `img/*.png` | Rendered images, the ones the Workshop page points to |
| `render.cjs` | Renders `src/*.html` to `img/*.png` |

## Render

```
NODE_PATH=<folder with playwright-core>[;<folder with sharp>] node workshop/render.cjs [medicine-a] [bar-contents-b] ...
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

They only resolve once this folder is on `main`. The direction that is not chosen gets removed before the merge.
