# Workshop images

Images for the Steam Workshop page of Trauma of the Rim, 640 px wide like the Vanilla Expanded infographics, at most 2200 px tall.
Art direction: the colony medic's ledger (chosen by Théo): pale kraft paper, rubber stamps, manila tags that carry the sprites and icons, key numbers in stamp red.

Rules for everything in this folder:

- Only real textures: the mod's own sprites and icons from `Textures/`, read in place by the pages. No generated or AI images, no copy of the game's art. Paper and ink are drawn by code (CSS and SVG turbulence filters), not images.
- Every figure comes from the mod's code and Defs, not from `About/About.xml`. The condition plates read their stages, moods and break chances straight from `Defs/HediffDefs_Conditions.xml` and `Defs/ThoughtDefs_Conditions.xml` when they are rendered; the other plates list their source files in a comment.
- Text stays in English and short, and factual: the coercion plates say what each option does and costs, nothing more.
- Legibility first: sentences and lists are in Atkinson Hyperlegible at 15 to 16 px in dark ink on pale paper. The typewriter face (Courier Prime) is only for small labels, Bevan only for titles and numbers.

## Plates

| Image | Content |
|---|---|
| `medicine.png` | The 6 drugs: what each treats and does, and its cost |
| `mechanics.png` | How a condition starts, fades and turns into a permanent trait |
| `conditions-1.png` | The 6 shock conditions: stages, moods, break chances, what eases them |
| `conditions-2.png` | The 6 others: loss, wear, inborn, derived |
| `care.png` | Time and friends, the therapy desk, calming a crisis, medicine, what happens when it goes wrong |
| `coercion-1.png`, `coercion-2.png` | Beating and the operations, with their costs, and what the surgeon becomes (mature content) |
| `psyche.png` | The hidden personality: facets, nodes, gates, effects, what moves it |
| `bar-details.png`, `bar-contents.png`, `bar-known-issues.png`, `bar-faq.png`, `bar-credits.png` | Section banners, 640x40 |

## Sources

| Path | What |
|---|---|
| `src/style.css` | The look: colors, fonts, tags, stamps, entries, tables, banner |
| `src/data.js`, `src/medicine.html` | Medicine plate and the shared helpers |
| `src/defs.js` | Reads the real Defs (conditions, Psyche counts) |
| `src/plate.js` | Builds a plate from a short description (entries, sections, tables) |
| `src/mechanics.html`, `conditions-1.html`, `conditions-2.html`, `care.html`, `coercion-1.html`, `coercion-2.html`, `psyche.html` | One page per plate |
| `src/bar.html`, `src/renders.json` | One banner template, five banners (word and stamp in the query) |
| `img/*.png` | Rendered images, the ones the Workshop page points to |
| `render.cjs` | Renders `src/*.html` and the variants of `renders.json` to `img/*.png` |

## Render

```
NODE_PATH=<folder with playwright-core>[;<folder with sharp>] node workshop/render.cjs [medicine] [conditions-1] [bar-faq] ...
```

Set `CHROMIUM_PATH` to a Chromium or headless shell executable if Playwright's default browser is not installed.
`sharp` is optional: with it the textured images are packed to a palette (about a third of the size).
The open fonts (SIL OFL) are downloaded once into `workshop/.fonts/`, which is not tracked.

## Using the images on the Workshop page

The images are served from this public repository, so keep the paths stable (never rename the repository, the branch or the files):

```
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-contents.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/medicine.png[/img]
```

They only resolve once this folder is on `main`. Each image costs about 100 characters of the 8000 allowed in a description.
