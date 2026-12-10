// Reads the real Defs of the mod (served from the repo root by render.cjs), so the figures on the images
// are the ones in Defs/HediffDefs_Conditions.xml and Defs/ThoughtDefs_Conditions.xml, not retyped numbers.
window.TTRDefs = (() => {
  const parse = async path => new DOMParser().parseFromString(await (await fetch(path)).text(), "text/xml");
  const child = (e, tag) => Array.from(e.children).find(c => c.tagName === tag);
  const text = (e, tag) => { const c = e && child(e, tag); return c ? c.textContent.trim() : null; };
  const num = (e, tag) => { const t = text(e, tag); return t == null ? null : parseFloat(t); };

  const STATE = {
    Trauma_Flashback: "flashback", Berserk: "berserk", Wander_Sad: "sad wandering", Wander_OwnRoom: "hides in own room",
    GiveUpExit: "leaves the colony", Trauma_SelfHarmCrisis: "self-harm crisis", PanicFlee: "panic flight",
    Wander_Psychotic: "psychotic wandering", InsultingSpree: "insulting spree", TargetedInsultingSpree: "targeted insults",
    Binging_DrugMajor: "hard-drug binge", Binging_DrugExtreme: "extreme drug binge", FireStartingSpree: "fire-starting spree", Tantrum: "tantrum",
  };
  const CHEM = { Anxiolytic: "Trauma_Drug_Anxiolytic", Antidepressant: "Trauma_Drug_Antidepressant", Antipsychotic: "Trauma_Drug_Antipsychotic",
    Stabilizer: "Trauma_Drug_Stabilizer", Sedative: "Trauma_Drug_Tranquil" };
  const CHEM_NAME = { Anxiolytic: "Anxiolytic", Antidepressant: "Antidepressant", Antipsychotic: "Antipsychotic", Stabilizer: "Mood stabilizer", Sedative: "Tranquil" };
  const TRAIT = { Trauma_Shellshocked: "shell-shocked", Trauma_Hollowed: "hollowed", Trauma_Volatile: "volatile", Trauma_Disposition: "shaken" };

  const pct = v => (v >= 0 ? "+" : "−") + Math.round(Math.abs(v) * 100) + "%";
  const signed = v => (v > 0 ? "+" : v < 0 ? "−" : "") + Math.abs(v);

  async function conditions() {
    const hed = await parse("../../Defs/HediffDefs_Conditions.xml");
    const tho = await parse("../../Defs/ThoughtDefs_Conditions.xml");
    const moods = {};
    for (const t of tho.getElementsByTagName("ThoughtDef")) {
      const h = text(t, "hediff");
      if (h) moods[h] = Array.from(child(t, "stages").children).map(s => num(s, "baseMoodEffect"));
    }
    const out = {};
    for (const d of hed.getElementsByTagName("HediffDef")) {
      const name = text(d, "defName");
      const ext = child(d, "modExtensions") && child(d, "modExtensions").children[0];
      if (!ext || !name.startsWith("Trauma_")) continue;
      const stages = Array.from(child(d, "stages").children).map((s, i) => {
        const off = child(s, "statOffsets");
        const o = k => (off && num(off, k)) || null;
        const caps = {};
        const cm = child(s, "capMods");
        if (cm) for (const c of cm.children) caps[text(c, "capacity")] = num(c, "offset");
        const giv = child(s, "mentalStateGivers");
        const breaks = giv ? Array.from(giv.children).map(g => ({ state: STATE[text(g, "mentalState")] || text(g, "mentalState"), mtb: num(g, "mtbDays") })) : [];
        return { name: text(s, "label"), min: num(s, "minSeverity"), mood: moods[name] ? moods[name][i] : null,
          threshold: o("MentalBreakThreshold"), work: o("WorkSpeedGlobal"), rest: o("RestFallRateFactor"), caps, breaks };
      });
      out[name] = { def: name, label: text(d, "label"), initial: num(d, "initialSeverity"), family: text(ext, "causeFamily"), weight: num(ext, "familyWeight"),
        gauge: text(ext, "gauge"), threshold: num(ext, "accumulationThreshold"), trait: TRAIT[text(ext, "negativeTrait")] || text(ext, "negativeTrait"),
        canDegenerate: text(ext, "canDegenerateToDissociation") === "true",
        helped: Array.from(child(ext, "helpedByChemicals").children).map(c => c.textContent.trim().replace("Trauma_Chem_", "")), stages };
    }
    return out;
  }

  // "Break threshold +4%. Flashback every ~14 days." as the table shows it
  function stageText(s) {
    const bits = [];
    if (s.threshold != null) bits.push("Break threshold " + pct(s.threshold));
    if (s.work != null) bits.push("Work speed " + pct(s.work));
    if (s.caps.Moving != null) bits.push("Moving " + pct(s.caps.Moving));
    if (s.caps.Consciousness != null) bits.push("Consciousness " + pct(s.caps.Consciousness));
    if (s.rest != null) bits.push("Rest drains " + pct(s.rest - 1).replace("+", "+"));
    const br = s.breaks.map(b => b.state + " every ~" + b.mtb + " days");
    return bits.map((b, i) => i ? b.charAt(0).toLowerCase() + b.slice(1) : b).join(", ") + (bits.length && br.length ? ". " : "") + (br.length ? br.join(", ").replace(/^./, c => c.toUpperCase()) : "") + (bits.length || br.length ? "." : "");
  }

  async function count(path, tag) { return (await parse(path)).getElementsByTagName(tag).length; }
  async function psyche() {
    const [facets, nodes, gates, effects, tags, dims] = await Promise.all([
      count("../../Defs/Psyche/PsycheFacetDefs.xml", "Psyche.PsycheFacetDef"), count("../../Defs/Psyche/PsycheNodeDefs.xml", "Psyche.PsycheNodeDef"),
      count("../../Defs/Psyche/PsycheGateDefs.xml", "Psyche.PsycheGateDef"), count("../../Defs/Psyche/PsycheEffectDefs.xml", "Psyche.PsycheEffectDef"),
      count("../../Defs/Psyche/PsycheThoughtTagDefs.xml", "Psyche.PsycheThoughtTagDef"), count("../../Defs/Psyche/PsycheFacetDefs.xml", "Psyche.PsycheDimensionDef"),
    ]);
    const doc = await parse("../../Defs/Psyche/PsycheFacetDefs.xml");
    const facetDefs = {};
    for (const f of doc.getElementsByTagName("Psyche.PsycheFacetDef")) facetDefs[text(f, "defName")] = { low: text(f, "lowLabel"), high: text(f, "highLabel"), dim: text(f, "dimension") };
    const dimOrder = [];
    for (const d of doc.getElementsByTagName("Psyche.PsycheDimensionDef")) dimOrder.push({ def: text(d, "defName"), label: text(d, "label"), facets: Array.from(child(d, "facets").children).map(c => c.textContent.trim()) });
    return { counts: { facets, nodes, gates, effects, tags, dims }, facetDefs, dims: dimOrder };
  }

  return { conditions, stageText, psyche, pct, signed, CHEM, CHEM_NAME };
})();
