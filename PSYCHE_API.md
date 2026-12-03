# Psyche Core - API addon

Surface publique stable du moteur de personnalité **Psyche** (namespace `Psyche`),
embarqué dans *Trauma of the Rim* mais conçu pour être branché par d'autres mods sans
toucher au Core. Tout le contenu (facettes, nodes, effets) s'ajoute en **Def XML** ; le
C# n'est requis que pour une logique d'effet vraiment custom.

`PsycheApi.Version` = **1**. Les defNames et cette API sont figés : ils ne casseront pas
après publication. Vérifiez la version pour la compat : `if (Psyche.PsycheApi.Version >= 1)`.

---

## 1. Lire la personnalité (C#)

Extensions sur `Verse.Pawn` (`using Psyche;`) :

```csharp
bool has   = pawn.HasPsyche();                 // le pion porte-t-il une psyché ?
float f    = pawn.Facet(facetDef);             // valeur d'une facette, -1..+1
float n    = pawn.Node(nodeDef);               // valeur d'un node (cache), -1..+1
CompPsyche c = pawn.Psyche();                  // le comp (null si non éligible)
```

- Tout est **no-tick** : rien n'est calculé sur timer. Les facettes sont seedées au
  premier accès (lazy, déterministe par pion), les nodes sont mémoïsés et invalidés
  seulement quand une facette bouge.
- Renvoie `0` proprement si le pion n'a pas de psyché (non-humanlike, non charnel).

Référencez les Defs via un `[DefOf]` côté votre mod :

```csharp
[DefOf]
public static class MyModPsycheDefOf
{
    public static PsycheNodeDef Psyche_Node_Compassion;
    public static PsycheFacetDef Psyche_Facet_Trust;
    static MyModPsycheDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MyModPsycheDefOf));
}
```

---

## 2. Muter la personnalité (le hook de dérive)

```csharp
// Décale une facette (clampé -1..+1). correlated:true pousse aussi de 10% les 2 autres
// facettes de la même dimension (dérive OCEAN-like). Lève les événements, gère
// l'hystérésis des extrêmes. Renvoie le delta net appliqué.
pawn.Mutate(facetDef, -0.08f, correlated: true);
```

On mute des **facettes**, jamais des nodes (les nodes sont dérivés). C'est ce hook que
*Trauma* utilise pour forger la perso par le vécu ; il est ouvert à tous.

---

## 3. Événements

```csharp
// Une facette vient d'entrer en zone extrême (|valeur| >= PsycheApi.ExtremeThreshold).
// pole = +1 / -1. Levé une fois par entrée (hystérésis).
PsycheEvents.OnFacetExtreme += (pawn, facet, pole) => { /* ... */ };

// Chaque mutation effective.
PsycheEvents.OnMutate += (pawn, facet, delta) => { /* ... */ };
```

Les handlers sont protégés : une exception dans un handler ne casse pas la mutation.
Abonnez-vous dans un `[StaticConstructorOnStartup]`.

---

## 4. Formules d'effet custom (C#)

Pour un effet que les Defs ne couvrent pas, enregistrez une fonction `CompPsyche -> float` ;
le résultat est caché par pion.

```csharp
int id = PsycheFormulas.Register("myMod.workZeal", c => c.NodeValue(zealNode) * 0.2f);
float v = pawn.Evaluate(id);
```

Re-register d'une même clef est idempotent (renvoie l'id existant).

---

## 5. Master-switch

```csharp
Psyche.PsycheRuntime.Enabled   // false => effets de stat et multiplicateur d'humeur inertes
```

Défaut `true`. Un mod de config peut le binder sur son propre toggle.

---

## 6. Ajouter du contenu en XML (zéro C#)

### Facette (`PsycheFacetDef`) - unité de stockage, -1..+1

```xml
<Psyche.PsycheFacetDef>
  <defName>MyMod_Facet_Spite</defName>
  <label>spite</label>
  <dimension>Psyche_Dimension_Agreeableness</dimension>
  <lowLabel>Forgiving</lowLabel>
  <highLabel>Spiteful</highLabel>
</Psyche.PsycheFacetDef>
```

### Dimension (`PsycheDimensionDef`) - groupe de facettes (dérive corrélée + UI)

```xml
<Psyche.PsycheDimensionDef>
  <defName>MyMod_Dimension_Custom</defName>
  <label>custom</label>
  <seedSigma>0.30</seedSigma>
  <facets>
    <li>MyMod_Facet_Spite</li>
  </facets>
</Psyche.PsycheDimensionDef>
```

### Node (`PsycheNodeDef`) - mélange pondéré de facettes (la couche que tout lit)

Convention : la somme des |poids| vaut ~1. Un poids négatif inverse le pôle.

```xml
<Psyche.PsycheNodeDef>
  <defName>MyMod_Node_Vindictiveness</defName>
  <label>vindictiveness</label>
  <lowLabel>Magnanimous</lowLabel>
  <highLabel>Vindictive</highLabel>
  <weights>
    <li><facet>MyMod_Facet_Spite</facet><weight>0.6</weight></li>
    <li><facet>Psyche_Facet_Compassion</facet><weight>-0.4</weight></li>
  </weights>
</Psyche.PsycheNodeDef>
```

### Gate (`PsycheGateDef`) - un trait/gène COMPRIME une facette au seeding

```xml
<Psyche.PsycheGateDef>
  <defName>MyMod_Gate_Vengeful</defName>
  <trait>Vengeful</trait>
  <degree>0</degree>
  <facets>
    <li><facet>MyMod_Facet_Spite</facet><center>0.7</center><range>0.2</range><rank>1</rank></li>
  </facets>
</Psyche.PsycheGateDef>
```

`center` ± `range` = la fenêtre où la valeur seedée est ramenée (variance préservée).
Conflit sur une facette : le `rank` le plus haut gagne. Gènes (`<gene>...</gene>`)
appliqués avant les traits.

### Effet de stat (`PsycheEffectDef`) - un node module un StatDef

```xml
<Psyche.PsycheEffectDef>
  <defName>MyMod_Effect_Vindictive_Social</defName>
  <statDef>SocialImpact</statDef>
  <node>MyMod_Node_Vindictiveness</node>
  <mode>Factor</mode>   <!-- Factor (×) ou Offset (+) -->
  <curve><points><li>(-1, 1.1)</li><li>(1, 0.9)</li></points></curve>
</Psyche.PsycheEffectDef>
```

Le StatPart générique est injecté automatiquement sur le StatDef ciblé. Aucun patch XML.

### Tag d'humeur (`PsycheThoughtTagDef`) - un node module l'humeur d'une pensée

```xml
<Psyche.PsycheThoughtTagDef>
  <defName>MyMod_Tag_Insulted_Spite</defName>
  <thought>InsultedMood</thought>
  <node>MyMod_Node_Vindictiveness</node>
  <curve><points><li>(-1, 0.8)</li><li>(1, 1.4)</li></points></curve>
</Psyche.PsycheThoughtTagDef>
```

La courbe mappe la valeur du node vers un multiplicateur d'humeur. Sur une humeur
négative, mult > 1 = plus douloureux.

---

## 7. Traduction

Les libellés (label, lowLabel, highLabel) sont écrits en anglais dans les Defs et
surchargés par langue via `Languages/<Langue>/DefInjected/<TypeCourt>/<fichier>.xml` :

```xml
<Psyche_Node_Vindictiveness.label>rancune</Psyche_Node_Vindictiveness.label>
<Psyche_Node_Vindictiveness.lowLabel>Magnanime</Psyche_Node_Vindictiveness.lowLabel>
<Psyche_Node_Vindictiveness.highLabel>Rancunier</Psyche_Node_Vindictiveness.highLabel>
```

Dossiers : `PsycheFacetDef`, `PsycheDimensionDef`, `PsycheNodeDef` (nom de classe court,
sans namespace).

---

## 8. Garanties

- **No-tick** : aucune dérivation sur timer. Pull + cache, invalidation explicite.
- **Save** : seules les 18 (+N) valeurs brutes de facettes sont sérialisées. Nodes,
  gates et formules recalculés au load.
- **Déterminisme** : le seed d'un pion dépend de son `thingIDNumber` (stable, sûr en
  multijoueur).
- **Stabilité** : `PsycheApi.Version` et les defNames du Core ne changent pas après
  publication.

---

## 9. Hooks Trauma par réflexion (sans dépendance)

Deux méthodes publiques d'instance de `TraumaOfTheRim.GameComponent_TraumaWatcher`
permettent à un mod tiers d'agir sur la boucle de trauma sans référencer la DLL.
*Purpose of the Rim* les appelle ainsi (`Source/Compat/TraumaBridge.cs`).

```csharp
Type t = GenTypes.GetTypeInAnyAssembly("TraumaOfTheRim.GameComponent_TraumaWatcher");
object watcher = Current.Game.components.FirstOrDefault(c => t.IsInstanceOfType(c));

// void AddExternalStress(Pawn p, float stressAmount)
t.GetMethod("AddExternalStress").Invoke(watcher, new object[] { pawn, 2.0f });

// void GrantExternalResilience(Pawn p)
t.GetMethod("GrantExternalResilience").Invoke(watcher, new object[] { pawn });
```

### `AddExternalStress(Pawn p, float stressAmount)`

- `stressAmount` est en **jours** de stress, ajoutés à la jauge de stress du colon : la
  même jauge que les besoins vitaux bas et les crises mentales (1,5 jour par crise).
- Borné à **3 jours par appel** (`TraumaExternalStressPolicy.MaxDaysPerCall`). Une valeur
  nulle, négative ou `NaN` ne fait rien.
- Rien n'apparaît tout de suite : l'anxiété n'émerge qu'au passage horaire suivant du
  watcher, si la jauge a franchi le seuil de la condition. Hors pression, la jauge retombe
  d'un demi-jour par jour.
- Ignoré si le pion n'est pas éligible au trauma acquis : colon, humanlike charnel, adulte,
  vivant.

### `GrantExternalResilience(Pawn p)`

- Soutient une récupération **en cours** : sans condition acquise active, l'appel ne fait
  rien.
- Effet d'une séance de thérapie réussie, sans thérapeute ni cooldown : sévérité de la
  condition −0,12 (retirée si elle tombe à zéro), récupération naturelle doublée pendant
  4 jours, et la dérive de personnalité d'une thérapie (Estime de soi +0,03, Ancrage +0,03).

Les deux noms et signatures sont figés : pas de surcharge, la résolution se fait par nom.
