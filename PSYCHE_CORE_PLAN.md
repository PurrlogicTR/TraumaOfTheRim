# Psyche Core v2 — Plan de chantier

Refonte de la couche personnalité de **Trauma of the Rim** pour concurrencer frontalement
**Rimpsyche** (Maux / jagerguy36), en le dépassant par un différenciateur : une personnalité
**forgée par le trauma** (mutation event-driven) qui **pilote** le système trauma, là où la
perso de Rimpsyche est quasi statique après génération.

Statut : **Phases 1 à 5 construites** (build vert, 31 tests verts, chaque phase passée en
revue adversariale). Phase 1 moteur, Phase 2 intégration trauma (ancien `PersonalityProfile`
supprimé), Phase 3 effets de stat + multiplicateur d'humeur data-driven, Phase 4 carte UI
riche, Phase 5 FR complet (DefInjected) + doc d'API (`PSYCHE_API.md`). **Reste : le test
in-game réel** (chargement des Defs sans erreur + ressenti + équilibrage longue partie) — non
faisable hors du jeu. L'équilibrage final des magnitudes se fait manette en main.

---

## 0. Décisions verrouillées

| Sujet | Choix | Conséquence |
|-------|-------|-------------|
| Modularité | **Core interne, extractable plus tard** | Le moteur vit dans Trauma, isolé derrière une API publique et un namespace neutre `Psyche`, conçu pour être levé en mod séparé sans réécriture. 1 seul mod à installer pour l'instant. |
| Migration saves | **Clean re-seed** | Aucun code de migration. À l'install de la v2, la perso est re-générée depuis les traits. Les anciens champs (`resilience`...) sont abandonnés. Le mod vient de sortir (~0 abonné) : risque nul. |
| Taxonomie | **Je propose, tu valides** | Liste complète des 18 facettes + 35 nodes ci-dessous (§4). Les poids exacts des nodes = tuning de Phase 1. |
| Coexistence Rimpsyche | **Détecter + avertir** | Si `Rimpsyche` est présent, alerte in-game + toggle pour désactiver notre couche perso, évitant la double personnalité. |
| Stockage | **ThingComp `CompPsyche`** (décision archi) | Lifecycle automatique, sauvé avec le pion, voyage en caravane/commerce, nettoyé à la mort. Remplace le dict `GameComponent_TraumaWatcher`. |
| Perf | **Zéro tick, pull + cache** | Le secret de Rimpsyche. Aucune dérivation sur timer ; tout est calculé à la demande et mémoïsé, invalidé seulement quand une facette change. |

---

## 1. Principe d'architecture

Trois couches strictement séparées (la modularité) :

```
  Psyche Core (namespace `Psyche`, sans dépendance à Trauma)
    = facettes + nodes + storage + cache + seeding + API + UI de base
            ▲ lit via API publique, ajoute du contenu via Defs
            │
  Trauma of the Rim (premier consumer)
    = conditions, cristallisation, côté sombre, MUTATION de la perso par le trauma
            ▲
  Futurs mods de la série + tiers
    = ajoutent facettes / nodes / effets / gates en Defs, sans toucher au Core
```

**Règle d'or de la pluggabilité :** tout contenu (facette, node, effet, gate) s'ajoute en **Def
XML** ; le C# n'est requis que pour une logique d'effet vraiment custom, via une **API publique
stable**. Aucun mod n'édite jamais le Core.

---

## 2. Storage & perf (le moteur)

- **`CompPsyche` (ThingComp)** injecté au démarrage sur toutes les races humanlike charnelles
  (via un `StaticConstructorOnStartup` qui ajoute le comp aux `ThingDef` éligibles, comme Rimpsyche).
  Porte les **18 floats de facettes** (-1..+1) + un petit état (annonces d'extrêmes pour l'hystérésis).
- **Aucun tick.** `CompPsyche` n'override ni `CompTick` ni `CompTickInterval`.
- **Caches en cascade (Dictionnaires) :**
  - `nodeCache` : `Dictionary<ushort nodeId, float>` par comp — valeur de node mémoïsée.
  - `formulaCache` : `Dictionary<int formulaId, float>` par comp — résultat d'une formule d'effet.
  - `gateCache` : plages de facettes dérivées des traits/gènes (recalculé au changement de trait).
  - `compLookup` : `Dictionary<int thingId, CompPsyche>` statique + `HashSet` des races trackées
    → court-circuit O(1) pour les non-humanlikes, sans `GetComp` scan.
- **Invalidation explicite** : `DirtyCache()` au seul moment où une facette bouge (seeding,
  mutation trauma, changement de trait). Jamais sur timer.
- **Save** : `Scribe_Values` des 18 facettes uniquement. Nodes/gates/formules recalculés au load.

---

## 3. API publique (la pluggabilité)

Namespace `Psyche`, surface stable et versionnée (`PsycheApi.Version`).

```csharp
// Lecture (extension sur Pawn)
float f = pawn.Facet(PsycheFacetDefOf.Compassion);   // -1..1
float n = pawn.Node(myNodeDef);                       // -1..1, cache
bool has = pawn.HasPsyche();

// Effets data-driven : un mod déclare un PsycheNodeDef + un PsycheEffectDef, zéro C#.
// Effets custom : enregistrer une formule (id int auto), résultat caché par pion.
int id = PsycheFormulas.Register("myMod.workZeal", t => t.Node(Zeal) * 0.2f);
float v = pawn.Evaluate(id);

// Mutation (le hook que Trauma utilise, ouvert aux autres) :
pawn.Psyche().Mutate(PsycheFacetDefOf.Trust, -0.08f, correlated: true);

// Événements : s'abonner aux franchissements de pôle, aux mutations.
PsycheEvents.OnFacetExtreme += (pawn, facet, pole) => { ... };
```

**Defs d'extension** (tous `Psyche`-préfixés, defNames stables) :

| Def | Rôle |
|-----|------|
| `PsycheFacetDef` | Une facette : id, label, pôles (-/+), dimension parente. |
| `PsycheDimensionDef` | Un groupe de 3 facettes (pour la dérive corrélée + l'UI). |
| `PsycheNodeDef` | Un node : liste `<facet, weight>` (somme \|poids\| = 1), pôles, description. |
| `PsycheGateDef` | Un trait/gène → compression d'une facette (`center`, `range`, `rank`). |
| `PsycheScopeDef` | Un trait → clamp direct d'un node (override fin). |
| `PsycheEffectDef` | Un node → offset d'un `StatDef` (les ~20 StatParts sans code). |
| `PsycheThoughtTagDef` | Un `ThoughtDef` (+ stage) → node qui module son intensité d'humeur. |

---

## 4. La taxonomie (À VALIDER) — 18 facettes / 35 nodes

### 4.1 Facettes (couche 1, stockée) — 6 dimensions × 3

Format : `Facette` — pôle− (FR/EN) ↔ pôle+ (FR/EN).

**Ouverture (Openness)**
- `Imagination` — Terre-à-terre / Grounded ↔ Rêveur / Imaginative
- `Curiosite` — Routinier / Incurious ↔ Curieux / Curious
- `Intellect` — Concret / Concrete ↔ Cérébral / Cerebral

**Conscienciosité (Conscientiousness)**
- `Application` — Indolent / Idle ↔ Travailleur / Industrious
- `Ordre` — Brouillon / Messy ↔ Méthodique / Orderly
- `Integrite` — Velléitaire / Wayward ↔ Discipliné / Principled

**Extraversion**
- `Sociabilite` — Solitaire / Solitary ↔ Sociable / Sociable
- `Assurance` — Réservé / Reserved ↔ Affirmé / Assertive
- `Entrain` — Posé / Subdued ↔ Exubérant / Exuberant

**Agréabilité (Agreeableness)**
- `Compassion` — Froid / Callous ↔ Compatissant / Compassionate
- `Cooperation` — Compétitif / Competitive ↔ Conciliant / Cooperative
- `Humilite` — Orgueilleux / Proud ↔ Humble / Humble

**Névrosisme (Neuroticism)**
- `Anxiete` — Serein / Calm ↔ Anxieux / Anxious
- `Volatilite` — Placide / Even ↔ Colérique / Volatile
- `Pessimisme` — Optimiste / Sunny ↔ Pessimiste / Bleak

**Blessure / Psyché (NOTRE dimension — l'edge trauma)**
- `Confiance` — Méfiant / Guarded ↔ Confiant / Trusting *(le pôle bas = paranoïa)*
- `EstimeDeSoi` — Dévalorisé / Worthless ↔ Assuré / Self-assured
- `Ancrage` — Détaché / Dissociated ↔ Présent / Grounded *(le pôle bas = dissociation)*

### 4.2 Nodes (couche 2, l'API que tout lit) — 35

Chaque node = mélange pondéré de facettes (poids exacts = tuning Phase 1). Pôles FR/EN.
Les **★** = nodes trauma propres, que Rimpsyche n'a pas.

| # | Node | Pôles (− / +) | Facettes principales |
|---|------|---------------|----------------------|
| 1 | Bavardage | Taciturne / Loquace | Sociabilite, Entrain |
| 2 | Tact | Cassant / Diplomate | Cooperation, Compassion, −Volatilite |
| 3 | Presence | Effacé / Charismatique | Assurance, Entrain |
| 4 | Dominance | Soumis / Dominateur | Assurance, −Humilite, −Cooperation |
| 5 | Chaleur | Distant / Chaleureux | Compassion, Sociabilite |
| 6 | Loyaute | Volage / Loyal | Integrite, Cooperation, Confiance |
| 7 | Application | Indolent / Acharné | Application |
| 8 | Organisation | Chaotique / Méthodique | Ordre |
| 9 | Concentration | Dispersé / Concentré | −Anxiete, Ordre, Intellect |
| 10 | Perseverance | Lâcheur / Tenace | Integrite, −Anxiete, EstimeDeSoi |
| 11 | Ambition | Nonchalant / Ambitieux | Assurance, Application, −Humilite |
| 12 | Audace | Prudent / Audacieux | Curiosite, −Anxiete, Assurance |
| 13 | Imagination | Pragmatique / Inventif | Imagination, Curiosite |
| 14 | Reflexion | Impulsif / Réfléchi | Intellect, −Entrain |
| 15 | Optimisme | Sombre / Lumineux | −Pessimisme, −Anxiete |
| 16 | Stabilite | Instable / Stable | −Anxiete, −Volatilite, Ancrage |
| 17 | Tension | Détendu / Tendu | Anxiete, −EstimeDeSoi |
| 18 | Irritabilite | Calme / Soupe au lait | Volatilite |
| 19 | Spontaneite | Bridé / Spontané | Entrain, −Ordre |
| 20 | Compassion | Brutal / Compatissant | Compassion |
| 21 | Moralite | Sans foi / Intègre | Integrite, Compassion |
| 22 | Honnetete | Manipulateur / Franc | Integrite, −Cooperation |
| 23 | Egoisme | Altruiste / Égoïste | −Compassion, −Humilite, −Cooperation |
| 24 | Bravoure | Peureux / Brave | −Anxiete, Assurance, EstimeDeSoi |
| 25 | Agressivite | Pacifique / Agressif | Volatilite, −Compassion, Assurance |
| 26 | SangFroid | Paniqueur / Imperturbable | −Anxiete, −Volatilite, Ancrage |
| 27 | Mefiance ★ | Naïf / Paranoïaque | −Confiance |
| 28 | EstimeDeSoi ★ | Brisé / Assuré | EstimeDeSoi |
| 29 | Detachement ★ | Présent / Dissocié | −Ancrage |
| 30 | CulpabiliteFacile ★ | Imperméable / Rongé | Compassion, −EstimeDeSoi, Integrite |
| 31 | VulnerabiliteChoc ★ | Blindé / À vif | Anxiete, −EstimeDeSoi, −Ancrage |
| 32 | ResistanceChoc ★ | Fragile / Endurci | −Anxiete, EstimeDeSoi, Ancrage |
| 33 | Refoulement ★ | Expansif / Refoulé | −Entrain, −Anxiete, Ancrage *(intériorise vs exprime)* |
| 34 | FuiteOuLutte ★ | Fuite / Lutte | Agressivite-like : Volatilite, Assurance, −Anxiete |
| 35 | Rumination ★ | Tourné vers l'avant / Ruminant | Intellect, Pessimisme, Anxiete |

> Les 4 vieux axes (resilience/temperament/sociability/optimism) restent disponibles comme
> **nodes dérivés** (ResistanceChoc, Irritabilite, Sociabilite, Optimisme) → le code trauma
> existant continue de lire la perso sans réécriture pendant la transition.

---

## 5. Le différenciateur — la mutation par le trauma

Ce que Rimpsyche ne fait quasiment pas. Deux sens :

**A → Psyché (la perso se forge) :** les événements du Module A poussent des **facettes**
(pas des nodes) via `Mutate()`, avec **dérive corrélée intra-dimension** (10% sur les 2 autres
facettes du groupe, comme le nudge OCEAN de Rimpsyche) et **magnitude scalée par l'âge** (un
jeune encaisse/change plus).
- Émergence d'une condition → `−Ancrage`, `+Anxiete`.
- Cristallisation affliction → durcit le pôle "abîmé" (`−EstimeDeSoi`, `−Confiance`).
- Cristallisation vertu → `+ResistanceChoc` (via facettes).
- Meurtre / acte sombre → `−Compassion`, `−Confiance` (lien Module C/D existant).
- Thérapie réussie → remonte doucement `EstimeDeSoi`, `Ancrage`.

**Psyché → A (la perso pilote le trauma) :** le système A lit des **nodes** au lieu des 4 axes.
- `VulnerabiliteChoc` module la proba d'émergence par famille.
- `ResistanceChoc` module les seuils d'accumulation + le biais vertu (remplace l'actuel).
- `CulpabiliteFacile` module la vulnérabilité à la culpabilité du survivant.
- `Detachement` ↑ → glissement vers la dissociation plus probable.
- `MentalBreakThreshold` lit `Stabilite` + `ResistanceChoc` (StatPart, remplace l'actuel).

---

## 6. Seeding par gates (la variance)

Au premier accès (lazy, comme aujourd'hui mais sur le comp) :
1. Roll d'une base corrélée : une moyenne gaussienne par **dimension**, puis chaque facette =
   `Gaussian(moyenneDim, σ)` clampée. Les facettes d'une même dimension cluster (variance réaliste).
2. Les traits/gènes appliquent des **gates** (`PsycheGateDef`) qui *compriment la plage* d'une
   facette au lieu de fixer une valeur. Ex. Psychopath gate `Compassion` vers [-1..-0.8].
   Rang de priorité en cas de conflit. Gènes d'abord, traits par-dessus.
3. Les `PsycheScopeDef` clampent éventuellement un **node** final (override fin).

→ Deux psychopathes sont froids mais pas identiques. Data-driven : un mod ajoute ses gates pour
ses traits sans toucher au Core.

---

## 7. Plan de build phasé + décomposition

Chaque phase est livrable et testable seule. Les vagues (W) à l'intérieur d'une phase sont
parallélisables.

### Phase 1 — Le moteur (Core)
But : `CompPsyche` + facettes + nodes + cache + seeding gates + API + save, **sans aucun effet**.
Trauma continue de tourner via les nodes dérivés.
- **W1** : `PsycheFacetDef/DimensionDef/NodeDef/GateDef` + DefOf + les Defs XML des 18 facettes/6 dims.
- **W1** : `CompPsyche` (storage 18 floats, save) + injection `StaticConstructorOnStartup` + `compLookup`.
- **W2** : moteur de nodes (résolution pondérée + `nodeCache`) + `gateCache` + seeding par gates.
- **W2** : API publique (`Pawn.Facet/Node/Psyche/Evaluate`, `PsycheFormulas.Register`, `PsycheEvents`).
- **W3** : les 35 `PsycheNodeDef` XML + les `PsycheGateDef` des traits vanilla.
- **W3** : détection Rimpsyche (alerte + toggle) + tests xunit du moteur (résolution, clamps, gates, save round-trip).
- **Critère** : build vert ; un colon a 18 facettes seedées, 35 nodes lisibles ; save/reload stable.

### Phase 2 — Intégration trauma (le différenciateur)
But : brancher A↔Psyché sur le nouveau moteur, supprimer l'ancien `PersonalityProfile`.
- Recâbler `PersonalityModulation` → lit les nodes (`ResistanceChoc`, `VulnerabiliteChoc`...).
- `Mutate()` branché sur les hooks A existants (émergence, cristallisation, meurtre, thérapie) avec dérive corrélée.
- StatPart `MentalBreakThreshold` → `Stabilite`/`ResistanceChoc`.
- Supprimer `PersonalityProfile`/`PersonalitySeeder`/le dict du watcher (clean re-seed).
- **Critère** : une partie tourne, la perso dérive avec le trauma, le couplage A↔Psyché est vérifié en debug.

### Phase 3 — Largeur comportementale (le "felt")
But : que la perso se SENTE en jeu, façon Disposition de Rimpsyche, en data-driven.
- `PsycheEffectDef` + un `StatPart` générique → ~20 stats (vitesse de travail, social, négo, tir...).
- `PsycheThoughtTagDef` + transpile de `ThoughtHandler.MoodOffsetOfGroup` → multiplicateur d'humeur
  **thought-par-thought** (un compatissant encaisse une mort plus fort, un brave ignore la peur).
- **Critère** : ≥15 stats et le moodmult actifs, visibles dans les infobulles ; perf no-tick préservée.

### Phase 4 — UI riche
But : remplacer l'onglet 4 barres par une carte de perso de niveau Rimpsyche.
- Carte : facettes groupées par dimension + nodes marqués avec libellés de pôles + mots d'intensité.
- **Critère** : l'onglet Psyché affiche la richesse ; lisible, FR/EN.

### Phase 5 — Polish
- Textes de pôles/descriptions FR+EN complets, debug actions, équilibrage en partie longue,
  doc d'API pour les addons (le "branchable" documenté).

### Quoi shipper en premier
1. **Maintenant** : le mod actuel (optimisé + 12 langues). Indépendant de la v2.
2. **Phase 1 + 2** = première vraie livraison de la v2 (moteur + trauma intégré). C'est le palier
   où la perso devient riche ET pilote le trauma.
3. **Phase 3** = le palier où ça rivalise vraiment avec Disposition (le ressenti).
4. **Phase 4-5** = finition.

---

## 8. Risques & garde-fous

- **Transpile du mood** (Phase 3) = le point le plus sensible (compat avec d'autres mods qui
  patchent `ThoughtHandler`). Postfix/transpile prudent, testé contre Rimpsyche/Psychology absents ET présents.
- **Double perso** si Rimpsyche présent : géré par la détection+toggle (Phase 1 W3).
- **API stabilité** : figer `PsycheApi.Version` + defNames dès Phase 1, ne jamais casser après publication.
- **Scope creep** : ne PAS écrire les 20 stats à la main — le moteur data-driven (Def + StatPart générique)
  rend chaque effet trivial. C'est ça, "économique".
