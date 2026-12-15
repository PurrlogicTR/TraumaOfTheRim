// Content of the medicine images, shared by every art direction.
// Every figure comes from the mod's code and Defs (Defs/ThingDefs_Drugs_*.xml, Patches/Patch_TranquilSedative.xml,
// Source/Core/TraumaRecoveryPolicy.cs, Source/TraumaPharma.cs), not from About.xml.
window.TTR = (() => {
  const SPRITE = "../../Textures/Things/Item/Drug/";
  const ICON = "../../Textures/UI/Conditions/";

  // Condition icons and names (labels as the game shows them, first letter capital).
  const COND = {
    ptsd: ["Trauma_PTSD", "Combat trauma"],
    depression: ["Trauma_Depression", "Major depression"],
    anxiety: ["Trauma_Anxiety", "Generalized anxiety"],
    panic: ["Trauma_Panic", "Panic disorder"],
    paranoia: ["Trauma_Paranoia", "Paranoia"],
    bipolar: ["Trauma_Bipolar", "Bipolar disorder"],
    dissociation: ["Trauma_Dissociation", "Dissociative episodes"],
    nightmares: ["Trauma_Nightmares", "Chronic nightmares"],
    shock: ["Trauma_CombatShock", "Combat shock"],
    void: ["Trauma_VoidTerror", "Void terror"],
    guilt: ["Trauma_SurvivorGuilt", "Survivor's guilt"],
    fervor: ["Trauma_Fervor", "Destructive fervor"],
  };

  const HAZE = "Calm haze: mental break threshold −5%, and a repeated shock adds half as much severity.";

  const DRUGS = [
    { sprite: "Trauma_Antidepressant", name: "Antidepressant", speed: "slow",
      big: "−35%", cap: "severity a day, for 2 days",
      desc: "Slow and steady: one pill keeps working long after it is swallowed.",
      treats: ["depression", "guilt", "ptsd", "anxiety"], made: "2 Neutroamine" },
    { sprite: "Trauma_Anxiolytic", name: "Anxiolytic", speed: "fast",
      big: "−20%", cap: "severity per pill",
      desc: "The fast answer to panic and shock.",
      treats: ["panic", "anxiety", "ptsd", "shock", "nightmares"], made: "2 Neutroamine" },
    { sprite: "Trauma_Antipsychotic", name: "Antipsychotic", speed: "fast",
      big: "−18%", cap: "severity per pill",
      desc: "Anchors a mind that has come loose.",
      treats: ["paranoia", "dissociation", "void", "fervor"], made: "3 Neutroamine" },
    { sprite: "Trauma_Stabilizer", name: "Mood stabilizer", speed: "slow",
      big: "−40%", cap: "severity a day, for 2 days",
      desc: "Slow and steady, like the antidepressant. Bipolar is innate: it can be pushed down to its baseline, never to zero.",
      treats: ["bipolar"], made: "3 Neutroamine" },
    { sprite: "Trauma_Tranquil", name: "Tranquil", speed: "fast",
      big: "−18%", cap: "severity per pill",
      desc: "A sedative with two jobs: it eases the conditions below, then leaves a calm haze for about a day.",
      haze: HAZE, treats: ["nightmares", "shock", "fervor"], made: "2 Neutroamine" },
    { sprite: "Trauma_HerbalCalm", name: "Herbal calmative", speed: "haze",
      big: "19 h", cap: "of calm haze, no direct healing",
      desc: "The cheap field version of the tranquil.",
      haze: HAZE, treats: [], made: "1 Herbal medicine" },
  ];

  const SPEED = { slow: "Slow acting", fast: "On the spot", haze: "Calm haze" };

  const FOOT_HEAD = "Every one of the 12 conditions has a pill.";
  const FOOT_BODY = "Percentages are condition severity, where 100% is the worst. The four psychiatric pills build tolerance: each dose adds 12% to its drug, it fades by about 15% a day and weakens the effect, down to a floor of 25%. No addiction.";

  const load = src => new Promise((ok, ko) => { const i = new Image(); i.onload = () => ok(i); i.onerror = () => ko(new Error(src)); i.src = src; });

  // Crop a sprite to its visible pixels and fit it in a square, so a small box and a big bottle read at the same size.
  function fitSprite(img, box) {
    const w = img.naturalWidth, h = img.naturalHeight;
    const probe = document.createElement("canvas"); probe.width = w; probe.height = h;
    const p = probe.getContext("2d"); p.drawImage(img, 0, 0);
    const d = p.getImageData(0, 0, w, h).data;
    let x0 = w, y0 = h, x1 = -1, y1 = -1;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (d[(y * w + x) * 4 + 3] > 16) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    const cw = x1 - x0 + 1, ch = y1 - y0 + 1;
    const k = Math.min(box / cw, box / ch);
    const out = document.createElement("canvas"); out.width = box; out.height = box;
    const c = out.getContext("2d"); c.imageSmoothingEnabled = true; c.imageSmoothingQuality = "high";
    c.drawImage(img, x0, y0, cw, ch, (box - cw * k) / 2, (box - ch * k) / 2, cw * k, ch * k);
    return out;
  }

  const el = (tag, cls, text) => { const e = document.createElement(tag); if (cls) e.className = cls; if (text != null) e.textContent = text; return e; };

  // A condition icon as a mask, so each art direction paints it with its own ink.
  function glyph(key) {
    const g = el("i", "g");
    g.style.setProperty("--icon", `url(${ICON + COND[key][0]}.png)`);
    return g;
  }

  async function sprite(d, box) { return fitSprite(await load(SPRITE + d.sprite + "/" + d.sprite + "_a.png"), box); }

  // Small pictograms drawn here (no image files): bolt = on the spot, hourglass = slow, wave = haze.
  function pictogram(kind) {
    const paths = {
      fast: '<path d="M10 0 1 14h6l-2 10 10-15H9l3-9z"/>',
      slow: '<path d="M2 0h12v3c0 4-4 6-4 9s4 5 4 9v3H2v-3c0-4 4-6 4-9S2 7 2 3z"/>',
      haze: '<path d="M0 6c3-3 5 3 8 0s5 3 8 0v3c-3 3-5-3-8 0S3 12 0 9zM0 14c3-3 5 3 8 0s5 3 8 0v3c-3 3-5-3-8 0S3 20 0 17z"/>',
    };
    const wrap = el("span", "pic");
    wrap.innerHTML = `<svg viewBox="0 0 16 24" width="14" height="21" fill="currentColor">${paths[kind]}</svg>`;
    return wrap;
  }

  const ready = async () => { await document.fonts.ready; };
  const done = () => Promise.all([...document.images].map(i => i.decode())).then(() => { window.__ready = true; });

  return { COND, DRUGS, SPEED, FOOT_HEAD, FOOT_BODY, load, fitSprite, el, glyph, sprite, pictogram, ready, done };
})();
