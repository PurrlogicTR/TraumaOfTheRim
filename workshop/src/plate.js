// Builds a ledger plate from a short description (blocks of entries, sections, tables).
// Needs data.js (TTR) and defs.js (TTRDefs). Text values may carry inline HTML (<b>, &minus;): they are ours.
window.TTRPlate = (() => {
  const T = window.TTR;
  const el = (tag, cls, html) => { const e = document.createElement(tag); if (cls) e.className = cls; if (html != null) e.innerHTML = html; return e; };

  const FILTERS = `<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>
    <filter id="ink" x="-4%" y="-6%" width="108%" height="112%"><feTurbulence type="fractalNoise" baseFrequency=".045" numOctaves="2" seed="4" result="t"/><feDisplacementMap in="SourceGraphic" in2="t" scale="2.4"/></filter>
    <filter id="stampink" x="-4%" y="-4%" width="108%" height="108%"><feTurbulence type="fractalNoise" baseFrequency=".8" numOctaves="2" seed="9" result="n"/><feColorMatrix in="n" type="matrix" values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 0 0 -14 11.6" result="m"/><feComposite in="SourceGraphic" in2="m" operator="in"/></filter>
  </defs></svg>`;

  const string = () => {
    const s = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    s.setAttribute("class", "string"); s.setAttribute("viewBox", "0 0 34 44");
    s.innerHTML = '<path d="M17 40C2 34 4 6 17 4c13 2 15 30 0 36" fill="none" stroke="#6e5a3a" stroke-width="2.4" stroke-linecap="round"/>';
    return s;
  };

  // A tag icon: a mod icon painted in ink, or a real sprite on the tag
  async function tagArt(icon) {
    if (icon.glyph) { const g = el("i", "bigglyph"); g.style.setProperty("--icon", `url(../../Textures/UI/Conditions/${icon.glyph}.png)`); return g; }
    if (icon.op) { const g = el("i", "bigglyph"); g.style.setProperty("--icon", `url(../../Textures/UI/Operations/${icon.op}.png)`); return g; }
    if (icon.sprite) { const c = T.fitSprite(await T.load("../../Textures/" + icon.sprite), icon.size || 92); c.className = "art"; return c; }
    return el("div", "numeral", icon.num || "");
  }

  async function drugChips(keys) {
    const wrap = el("span", "chips");
    for (const k of keys) {
      const id = TTRDefs.CHEM[k];
      const chip = el("span", "chip");
      chip.append(await T.fitSprite(await T.load(`../../Textures/Things/Item/Drug/${id.replace("Trauma_Drug_", "Trauma_")}/${id.replace("Trauma_Drug_", "Trauma_")}_a.png`), 30), el("span", null, TTRDefs.CHEM_NAME[k]));
      wrap.append(chip);
    }
    return wrap;
  }

  async function entry(b, index) {
    const wide = !!b.wide;
    const flip = !wide && index % 2 === 1;
    const root = el("section", "entry " + (wide ? "wide" : "slim") + (flip ? " flip" : ""));
    const wrap = el("div", "tagwrap"), tag = el("div", "tag");
    tag.append(el("i", "eyelet"));
    if (b.n) tag.append(el("span", "no", b.n));
    tag.append(await tagArt(b.icon || {}));
    if (b.made) tag.append(el("div", "made", `<small>${b.made[0]}</small><b>${b.made[1]}</b>`));
    wrap.append(tag, string());

    const head = el("div", "body");
    head.append(el("h2", null, b.name));
    if (b.label) head.append(el("div", "famlabel", b.label));
    if (b.lead) head.append(el("p", "desc", b.lead));
    // In a wide entry the details run under the tag, across the whole sheet
    const body = wide ? el("div", "full") : head;
    if (b.stages) {
      const t = el("div", "stg");
      for (const s of b.stages) t.append(el("div", "stage", `<span class="sl"><b>${s.name}</b><small>${s.range}</small></span><span class="sm">${s.mood}</span><span class="st">${s.text}</span>`));
      body.append(t);
    }
    if (b.rows) for (const [k, v] of b.rows) body.append(el("div", "rw", `<span class="k">${k}</span><span class="v">${v}</span>`));
    if (b.drugs && b.drugs.length) { const r = el("div", "rw chiprow", `<span class="k">${b.drugsLabel || "Eased by"}</span>`); const v = el("span", "v"); v.append(await drugChips(b.drugs)); if (b.may) v.append(el("span", "may", b.may)); r.append(v); body.append(r); }
    if (b.note) body.append(el("p", "haze", b.note));
    root.append(wrap, head);
    if (wide) root.append(body);
    return root;
  }

  async function section(b) {
    const root = el("section", "sect");
    root.append(el("h2", null, b.title));
    if (b.lead) root.append(el("p", "desc", b.lead));
    for (const it of b.items || []) {
      const r = el("div", "rw wide", `<span class="k">${it.k}</span><span class="v">${it.v}</span>`);
      if (it.glyphs) { const g = el("span", "gl"); for (const key of it.glyphs) { const c = el("span", "gc"); c.append(T.glyph(key), el("span", null, T.COND[key][1])); g.append(c); } r.lastChild.append(g); }
      root.append(r);
    }
    if (b.table) {
      const t = el("div", "tbl");
      t.style.setProperty("--cols", b.table.cols);
      for (const row of b.table.rows) for (const cell of row) t.append(el("span", row === b.table.rows[0] ? "th" : "td", cell));
      root.append(t);
    }
    if (b.note) root.append(el("p", "haze", b.note));
    return root;
  }

  async function build(spec) {
    await T.ready();
    document.body.insertAdjacentHTML("afterbegin", FILTERS);
    const sheet = el("div"); sheet.id = "sheet";
    const head = el("header", "head");
    head.append(el("div", "kicker", spec.kicker));
    const h1 = el("h1", null, spec.title); if (spec.titleSize) h1.style.fontSize = spec.titleSize + "px";
    head.append(h1, el("p", "sub", spec.sub));
    if (spec.stamp) head.append(el("div", "stamp", spec.stamp.join("<br>")));
    sheet.append(head);
    const main = el("main");
    let i = 0;
    for (const b of spec.blocks) {
      if (b.type === "entry") main.append(await entry(b, i++)); else if (b.type === "section") main.append(await section(b)); else if (b.type === "html") main.append(b.node);
    }
    sheet.append(main);
    if (spec.foot) { const f = el("footer", "foot"); f.append(el("i", "tape t1"), el("i", "tape t2"), el("b", null, spec.foot[0]), el("p", null, spec.foot[1])); sheet.append(f); }
    document.body.append(sheet);
    const h = sheet.getBoundingClientRect().height;
    const holes = Math.max(4, Math.round(h / 420));
    for (let k = 0; k < holes; k++) { const p = el("i", "punch"); p.style.top = Math.round(70 + k * (h - 150) / (holes - 1)) + "px"; sheet.append(p); }
    await T.done();
  }


  // An entry for one of the 12 conditions, with its stages read from the Defs
  function cond(C, def, glyph, n, label, lead, opts = {}) {
    const c = C[def];
    const cap = t => t.charAt(0).toUpperCase() + t.slice(1);
    const range = i => `${Math.round(c.stages[i].min * 100)}\u2013${i < c.stages.length - 1 ? Math.round(c.stages[i + 1].min * 100) : 100}%`;
    const may = opts.leave === false ? "" : `may leave: <b>${c.trait}</b>`;
    return { type: "entry", wide: true, n, icon: { glyph }, name: cap(c.label), label, lead, may,
      stages: c.stages.map((s, i) => ({ name: s.name, range: range(i), mood: TTRDefs.signed(s.mood), text: TTRDefs.stageText(s) || "Mood only." })),
      drugs: c.helped, rows: opts.rows || [], note: opts.note };
  }

  return { build, el, cond };
})();
