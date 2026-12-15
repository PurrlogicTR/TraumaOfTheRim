# Audit technique — Trauma of the Rim (cible RimWorld 1.7)

- **Périmètre audité** : `T:\Dev\TraumaOfTheRim` (83 fichiers `.cs` dans `Source/` + 9 dans `Tests/`, 491 fichiers `.xml` dont 4 patches XML, traductions `English` et `French`).
- **Référence RimWorld 1.7 vérifiée** : `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Assembly-CSharp.dll` (`1.7.5021 rev1365`, `.NETCoreApp,Version=v10.0`) et `Data\Core\Defs\`.
- **Compteurs par gravité** :
  - **Critique** : 2
  - **Haute** : 6
  - **Moyenne** : 7
  - **Basse** : 4
  - **Total** : 19

---

## Points vérifiés conformes

- **XML (491 fichiers)** : 0 erreur de parsing XML, 0 `defName` dupliqué, 0 `Name` abstrait dupliqué, 0 référence de Def cassée (mod + RimWorld 1.7 Core), toutes les textures référencées dans `Defs/` existent sous `Textures/`.
- **`[DefOf]`** : tous les champs de `TraumaDefOf` et `TraumaPsycheDefOf` correspondent à des Defs existantes.
- **Patches XML (`Patches/`)** : `MentalBreakThreshold`, `MedicalSurgerySuccessChance` (vérifiés dans RimWorld 1.7 Core) et `Trauma_Drug_Tranquil/ingestible/outcomeDoers` existent ; `Patch_RecipeUsers.xml` ne contient que des exemples commentés.
- **Signatures Harmony dans RimWorld 1.7** : les 8 méthodes ciblées (`InteractionWorker_RomanceAttempt.RandomSelectionWeight`, `PawnGenerator.GeneratePawn(PawnGenerationRequest)`, `Pawn.SetFaction`, `Pawn.Kill`, `Pawn_InteractionsTracker.TryInteractWith` + champ `pawn`, `Pawn_HealthTracker.MakeDowned` + champ `pawn`, `MentalState.PostEnd`, `ThoughtHandler.MoodOffsetOfGroup`) ainsi que `HediffComp.CompPostTickInterval`, `MentalState.MentalStateTick`, `FloatMenuOptionProvider.GetSingleOptionFor` et `IngestionOutcomeDoer.DoIngestionOutcomeSpecial` existent avec les mêmes signatures dans `Assembly-CSharp.dll` 1.7.
- **Clés `Keyed`** : 88 clés en anglais, 88 clés en français, parité exacte (0 clé manquante de part et d'autre ; les clés `NoPath` et `Reserved` dans `FloatMenuOptionProvider_CalmDown.cs` sont des clés vanilla).

---

## Critique

### 1. Métadonnées et compilation toujours ciblées sur RimWorld 1.6 (.NET Framework 4.7.2)

- **Fichier et ligne** : `About/About.xml:15-17`, `LoadFolders.xml:10-14`, `Source/TraumaOfTheRim.csproj:5,31`
- **Gravité** : Critique
- **Effet en jeu** : Le mod est marqué incompatible dans le gestionnaire de mods RimWorld 1.7 (`<supportedVersions>` ne liste que `1.6` et `LoadFolders.xml` ne définit que `<v1.6>`). De plus, `Assemblies/TraumaOfTheRim.dll` est compilée en `net472` contre `Krafs.Rimworld.Ref 1.6.4850` et référence `UnityEngine.CoreModule`, `UnityEngine.TextRenderingModule` et `UnityEngine.IMGUIModule`, alors que RimWorld 1.7 (`1.7.5021`) tourne sur `.NET 10` avec Waylith (`UnityStubs.dll` / `Waylith.UnityCompat.dll`) : la compatibilité de chargement binaire de la DLL 1.6 par le loader Waylith reste **à vérifier** en jeu.
- **Comment le reproduire** : Lancer RimWorld 1.7 avec `TraumaOfTheRim` dans `Mods/` et ouvrir le menu Mods.
- **Correctif proposé** :
  - Ajouter `<li>1.7</li>` dans `About/About.xml` et `<v1.7><li>/</li></v1.7>` dans `LoadFolders.xml`.
  - Mettre à jour `Source/TraumaOfTheRim.csproj` (ou ajouter un ciblage multi-versions) vers les références RimWorld 1.7 / .NET 10 dès disponibilité de `Krafs.Rimworld.Ref` 1.7 (ou des DLLs locales 1.7) et valider le chargement réel sous Waylith.

### 2. `PsycheCache` non vidé avant `PostLoadInit` au changement de sauvegarde

- **Fichier et ligne** : `Source/Psyche/PsycheGameComponent.cs:14-28`, `Source/Psyche/PsycheCache.cs:29-41`
- **Gravité** : Critique
- **Effet en jeu** : `PsycheCache.CompByThingId` (dictionnaire statique indexé par `thingIDNumber`) n'est vidé que dans `LoadedGame()` et `StartedNewGame()`, jamais dans le constructeur `PsycheGameComponent(Game game)`. Lorsqu'un joueur charge une sauvegarde B depuis une partie A, tout appel à `PsycheCache.Get(pawn)` survenant pendant `LoadingVars` ou `PostLoadInit` (avant `LoadedGame()`) renvoie le `CompPsyche` d'un pion de la partie A ayant le même `thingIDNumber`, provoquant une lecture/corruption silencieuse de personnalité ou de stats.
- **Comment le reproduire** : Charger une partie A (peuple `PsycheCache`), puis charger une sauvegarde B sans quitter le jeu ; un `StatPart_Psyche` ou hook déclenché pendant `PostLoadInit` lit l'entrée périmée de la partie A.
- **Correctif proposé** :
  ```csharp
  public PsycheGameComponent(Game game)
  {
      PsycheCache.Clear();
  }
  ```

---

## Haute

### 3. Les 6 opérations chirurgicales sombres n'appellent jamais `CheckSurgeryFail`

- **Fichier et ligne** : `Source/Recipes/Recipe_Condition.cs:18-26`, `Source/Recipes/Recipe_Experiment.cs:17-25`, `Source/Recipes/Recipe_Lobotomy.cs:15-23`, `Source/Recipes/Recipe_Mutilation.cs:14-22`, `Source/Recipes/Recipe_NeuralImplant.cs:12-20`, `Source/Recipes/Recipe_Vivisect.cs:13-21`
- **Gravité** : Haute
- **Effet en jeu** : Dans RimWorld 1.7 (`Assembly-CSharp.dll`), `Recipe_Surgery` ne surcharge pas `ApplyOnPawn` ; appeler `base.ApplyOnPawn(...)` ne teste jamais l'échec chirurgical. Les 6 opérations réussissent donc à 100 % (même avec un médecin niveau 0 dans le noir), ce qui rend aussi `StatPart_SurgeonMastery` sans effet sur les chirurgies du mod.
- **Comment le reproduire** : Planifier une lobotomie, vivisection, mutilation, expérimentation, implant neural ou conditionnement avec un médecin niveau 0 sur un lit au sol dans le noir : l'opération n'échoue jamais.
- **Correctif proposé** : En tête de `ApplyOnPawn` dans chacune des 6 classes :
  ```csharp
  if (billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill))
      return;
  ```

### 4. Effets de fin de job déclenchés même si le job est annulé (`AddFinishAction`)

- **Fichier et ligne** : `Source/Jobs/JobDriver_TherapySession.cs:36`, `Source/Jobs/JobDriver_CalmDown.cs:31`
- **Gravité** : Haute
- **Effet en jeu** : `Toil.AddFinishAction` s'exécute aussi lors d'une interruption/annulation du toil. Dès que le thérapeute ou le colon atteint la cible et démarre le `Wait`, le recruter (draft) ou l'interrompre après 1 tick déclenche immédiatement `ApplyOutcome()` (soin complet + XP Social/Médecine + pensées + dérive) ou `TryCalm()` (200 XP Social + tirage de sortie de crise).
- **Comment le reproduire** : Ordonner « Tenter de calmer » ou laisser démarrer une séance de thérapie ; dès que la barre de progression apparaît, recruter (draft) le colon. L'effet complet s'applique instantanément.
- **Correctif proposé** : Remplacer `AddFinishAction(...)` par un toil final dédié après le `Wait` :
  ```csharp
  yield return session;
  yield return Toils_General.Do(ApplyOutcome);
  ```

### 5. La dissociation issue d'une dégénérescence ne peut jamais cristalliser et perd sa cause

- **Fichier et ligne** : `Source/Comps/HediffComp_Trauma.cs:225-237, 288-295`
- **Gravité** : Haute
- **Effet en jeu** : `TryDegenerateToDissociation()` (et `DebugForceDegenerate()`) ajoute `Trauma_Dissociation` via `Pawn.health.AddHediff(dissoc)` sans appeler `ConfigureEpisode(true, causeKey)`. Le hediff créé garde `recurrenceEligible == false` et `causeKey == null`. Comme `TraumaScarPolicy.CanCrystallize` exige `recurrenceEligible == true`, la dissociation ne cristallisera jamais (contrairement au comportement documenté lignes 18-20) et n'affiche aucune cause dans l'onglet Psyche.
- **Comment le reproduire** : Laisser un trauma de choc récidivant dégénérer en dissociation (ou utiliser l'action debug `Chain: degenerate to dissociation`), puis inspecter l'état avec `Dump trauma state` : `recurrence=False` et aucune cause.
- **Correctif proposé** :
  ```csharp
  Hediff added = Pawn.health.AddHediff(dissoc);
  added?.TryGetComp<HediffComp_Trauma>()?.ConfigureEpisode(true, causeKey);
  ```

### 6. Trauma impossible lors du tabassage de prisonniers (filtre `IsColonist` bloquant)

- **Fichier et ligne** : `Source/Jobs/JobDriver_BeatPrisoner.cs:98`, `Source/HarmonyPatches/TraumaTriggers.cs:74`
- **Gravité** : Haute
- **Effet en jeu** : `JobDriver_BeatPrisoner.ApplyOutcome()` appelle `TraumaTriggers.TryTriggerFamily(p, TraumaCauseFamily.AcuteShock, TraumaChance, "Trauma_Cause_NearDeath")` sur un prisonnier. Or `TraumaTriggers.IsEligible(p)` retourne `false` dès que `!p.IsColonist`. Les 20 % de chance d'infliger un trauma au prisonnier sont donc totalement inactifs.
- **Comment le reproduire** : Régler un prisonnier sur « Tabasser », laisser un gardien effectuer plusieurs séances : le prisonnier ne reçoit jamais de condition mentale (même en montant `TraumaChance` à 1).
- **Correctif proposé** : Si les prisonniers doivent rester hors du système de trauma acquis (règle `AGENTS.md`), supprimer l'appel mort ligne 98 (et le commentaire ligne 11) ; sinon ajouter une voie dédiée explicite qui n'exige pas `IsColonist`.

### 7. 171 traductions françaises Psyche ignorées par RimWorld (dossiers `DefInjected` sans namespace)

- **Fichier et ligne** : `Languages/French/DefInjected/PsycheDimensionDef/Dimensions.xml` (12 entrées), `Languages/French/DefInjected/PsycheFacetDef/Facets.xml` (54 entrées), `Languages/French/DefInjected/PsycheNodeDef/Nodes.xml` (105 entrées)
- **Gravité** : Haute
- **Effet en jeu** : `PsycheDimensionDef`, `PsycheFacetDef` et `PsycheNodeDef` appartiennent au namespace `Psyche`, qui n'est pas dans `Verse.GenTypes.IgnoredNamespaceNames` (vérifié dans `Assembly-CSharp.dll` 1.7). RimWorld résout les noms de dossiers `DefInjected` via `GenTypes.GetTypeInAnyAssembly` : sans le préfixe `Psyche.`, ces 3 dossiers ne correspondent à aucun type et les 171 traductions françaises ne sont pas chargées (tout l'onglet Personnalité reste en anglais).
- **Comment le reproduire** : Lancer le jeu en français et ouvrir l'onglet Psyche > Personnalité d'un colon : les noms de dimensions, facettes et pastilles restent en anglais.
- **Correctif proposé** : Renommer les 3 dossiers sous `Languages/French/DefInjected/` en `Psyche.PsycheDimensionDef`, `Psyche.PsycheFacetDef` et `Psyche.PsycheNodeDef`.

### 8. `FloatMenuOptionProvider_CalmDown` autorise à calmer ennemis et animaux chasseurs d'hommes

- **Fichier et ligne** : `Source/UI/FloatMenuOptionProvider_CalmDown.cs:17-22`
- **Gravité** : Haute
- **Effet en jeu** : Le menu contextuel ne filtre ni `RaceProps.Humanlike`, ni l'appartenance à la colonie / l'hostilité, ni l'incapacité sociale du colon sélectionné (`WorkTags.Social`). On peut faire clic droit sur un animal chasseur d'hommes ou un raider en berserk pour le calmer et stopper immédiatement sa crise.
- **Comment le reproduire** : Sélectionner un colon non recruté et faire clic droit sur un animal chasseur d'hommes ou un ennemi en berserk : l'option « Tenter de calmer » apparaît et exécute `JobDriver_CalmDown`.
- **Correctif proposé** : Ajouter les gardes dans `GetSingleOptionFor` :
  ```csharp
  if (clickedPawn.RaceProps == null || !clickedPawn.RaceProps.Humanlike) return null;
  if (clickedPawn.HostileTo(psy) || !clickedPawn.IsColonist) return null;
  if (psy.WorkTagIsDisabled(WorkTags.Social)) return null;
  ```

---

## Moyenne

### 9. `Patch_Pawn_SetFaction_Bipolar` retire au sort la bipolarité innée à chaque `SetFaction`

- **Fichier et ligne** : `Source/HarmonyPatches/TraumaLifeEventPatches.cs:41-57`
- **Gravité** : Moyenne
- **Effet en jeu** : Le Postfix ne vérifie ni si le pion était déjà dans la faction joueur avant l'appel, ni si `!p.Dead`. Un pion généré ou transféré qui passe par `SetFaction(Faction.OfPlayer)` subit un nouveau tirage de `innateBipolarChance` (pouvant doubler la probabilité à la génération ou déclencher une bipolarité « innée » en cours de partie sur un colon existant).
- **Comment le reproduire** : Appeler `SetFaction(Faction.OfPlayer)` sur un colon déjà joueur (ou via un événement/mod réassignant la faction) : le tirage `Rand.Chance(innateBipolarChance)` s'exécute à nouveau.
- **Correctif proposé** : Ajouter un `Prefix` capturant `bool __state = __instance?.Faction != null && __instance.Faction.IsPlayer;` et sortir dans le `Postfix` si `__state || p.Dead`.

### 10. Tolérance et pensée pharmacologiques ignorées lors d'une reprise d'antidépresseur ou stabilisateur actif

- **Fichier et ligne** : `Source/Comps/HediffComp_TraumaModulate.cs:41-45`, `Defs/ThingDefs_Drugs_Conditions.xml:76-98, 247-267`
- **Gravité** : Moyenne
- **Effet en jeu** : `Trauma_Drug_Antidepressant` et `Trauma_Drug_Stabilizer` n'utilisent pas `IngestionOutcomeDoer_TraumaModulate` : ils appellent `TraumaPharma.OnDose()` uniquement dans `HediffComp_TraumaModulate.CompPostMake()`. Si le colon reprend une dose alors que le hediff actif (durée ~2 jours) est encore présent, `IngestionOutcomeDoer_GiveHediff` augmente seulement sa sévérité sans rappeler `CompPostMake()`, donc la tolérance n'augmente pas et la pensée `Medicated`/`OverMedicated` n'est pas appliquée.
- **Comment le reproduire** : Faire ingérer 2 doses d'antidépresseur ou de stabilisateur à un colon à quelques heures d'intervalle : la tolérance ne monte qu'à la première prise.
- **Correctif proposé** : Appeler `TraumaPharma.OnDose` depuis un `IngestionOutcomeDoer` dédié sur ces deux drogues (ou surcharger `CompPostMerged(Hediff other)` dans `HediffComp_TraumaModulate`).

### 11. Événements de facettes sœurs émis avant invalidation du cache (`DirtyCache`)

- **Fichier et ligne** : `Source/Psyche/PsycheApi.cs:87-95, 112-135`
- **Gravité** : Moyenne
- **Effet en jeu** : `ApplyCorrelatedNudge` émet `PsycheEvents.RaiseMutate` et `PsycheEvents.RaiseFacetExtreme` pour les facettes sœurs avant que `comp.DirtyCache()` ne soit appelé ligne 94. Tout abonné (ex. addon tiers) qui lit `pawn.Node(...)` dans son callback reçoit les valeurs en cache d'avant la mutation.
- **Comment le reproduire** : S'abonner à `PsycheEvents.OnMutate`, lire un node dérivé d'une facette sœur pendant un `Mutate(..., correlated: true)` : la valeur lue est l'ancienne valeur mémorisée.
- **Correctif proposé** : Appeler `comp.DirtyCache()` juste après `SetFacetRaw` (avant `ApplyCorrelatedNudge` et avant `RaiseMutate`), puis ré-invalider après la boucle des facettes sœurs si au moins une a changé.

### 12. Risque de `ArgumentNullException` / `NullReferenceException` après désérialisation

- **Fichier et ligne** : `Source/Psyche/CompPsyche.cs:275`, `Source/GameComponent_TraumaWatcher.cs:436, 444, 516`
- **Gravité** : Moyenne
- **Effet en jeu** :
  - Dans `CompPsyche.RestoreFacetsFromLoad`, si `defs[i]` est `null` (entrée vide dans une sauvegarde modifiée/partielle), `indexByDefName.TryGetValue(defs[i], out int idx)` lève `ArgumentNullException`.
  - Dans `GameComponent_TraumaWatcher`, `cooldowns` est désérialisé en `LookMode.Deep` sans purge des entrées `null` en `PostLoadInit` ; si `IsOnCooldown` ou `RegisterCooldown` est appelé avant le premier `CleanupStale()` (toutes les 2500 ticks), `c.pawn` lève une `NullReferenceException`.
- **Comment le reproduire** : Charger une sauvegarde contenant un `<li />` nul dans `facetDefs` ou `traumaCooldowns` et déclencher une condition avant le premier tick horaire.
- **Correctif proposé** : Vérifier `if (defs[i] != null && indexByDefName.TryGetValue(defs[i], out int idx))` dans `CompPsyche.cs`, et ajouter `cooldowns.RemoveAll(c => c == null || c.pawn == null || c.def == null);` dans `GameComponent_TraumaWatcher.ExposeData()` (`PostLoadInit`).

### 13. Gardes `null` manquantes sur `skills`, `Map`, `Patient` et `hediffSet`

- **Fichier et ligne** : `Source/Jobs/JobDriver_CalmDown.cs:39, 46, 51, 55`, `Source/Jobs/JobDriver_TherapySession.cs:43-44, 79, 90-91`, `Source/WorkGivers/WorkGiver_DoTherapy.cs:18`, `Source/HarmonyPatches/TraumaTriggers.cs:96, 111`
- **Gravité** : Moyenne
- **Effet en jeu** :
  - `pawn.skills.GetSkill(...).Level` lève une `NullReferenceException` si un pion moddé n'a pas de `Pawn_SkillTracker` ou de `SkillRecord`.
  - `MoteMaker.ThrowText(Target.DrawPos, Target.Map, ...)` échoue si `Target.Map == null` (cible despawnée au dernier tick).
  - `JobDriver_TherapySession.ApplyOutcome()` déréférence `Patient.health` sans vérifier `Patient == null`.
  - `WorkGiver_DoTherapy.PotentialWorkThingsGlobal` déréférence `pawn.Map` sans garde `null`.
  - `TraumaTriggers.CountConditions` et `CountAcquiredConditions` (méthodes `public static`) déréférencent `p.health.hediffSet.hediffs` et `hediffs[i].def` sans garde `null`.
- **Comment le reproduire** : Exécuter ces méthodes avec un pion sans `skills` (race/mod tiers), un pion despawné (`Map == null`) ou un appel externe avec `p == null`.
- **Correctif proposé** : Utiliser `pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0`, garder `if (Target.Map != null)` avant `MoteMaker.ThrowText`, `if (Patient == null) return;` dans `ApplyOutcome`, `pawn?.Map?.mapPawns?.FreeColonistsSpawned` dans `WorkGiver_DoTherapy`, et `List<Hediff> hediffs = p?.health?.hediffSet?.hediffs; if (hediffs == null) return 0;` dans `TraumaTriggers`.

### 14. Textes d'interface codés en dur (mélange FR/EN quelle que soit la langue)

- **Fichier et ligne** : `Source/TraumaMod.cs:32, 38, 41, 56-58, 63-65`, `Source/Alerts/Alert_SelfHarmRisk.cs:33-36`, `Source/Jobs/JobDriver_CalmDown.cs:51, 55`
- **Gravité** : Moyenne
- **Effet en jeu** : Les joueurs anglophones voient toute la fenêtre d'options du mod en français (`TraumaMod.cs`) ; les joueurs francophones voient l'alerte critique `Colonist at risk of crisis` (`Alert_SelfHarmRisk.cs`) et les textes flottants `"Calmed down"` / `"No effect"` (`JobDriver_CalmDown.cs`) en anglais.
- **Comment le reproduire** : Ouvrir Options > Paramètres de mods > Trauma of the Rim en anglais ; déclencher `Alert_SelfHarmRisk` ou `JobDriver_CalmDown` en français.
- **Correctif proposé** : Déplacer ces chaînes dans `Languages/English/Keyed/Keys.xml` et `Languages/French/Keyed/Keys.xml` et les charger via `.Translate()`.

### 15. 12 Defs avec `<label>` sans traduction française dans `DefInjected`

- **Fichier et ligne** : `Defs/Beating.xml:44` (`Trauma_RecentlyBeaten`), `Defs/ChemicalDefs_Trauma.xml:24,33,42,51,65` (5 `ChemicalDef`), `Defs/ThingDefs_OperationIcons.xml:21,28,35,42,49,56` (6 `ThingDef`)
- **Gravité** : Moyenne
- **Effet en jeu** : En jeu en français, le hediff `recently beaten` sur les prisonniers, les 5 noms de familles chimiques (`antidepressant`, `anxiolytic`, `antipsychotic`, `mood stabilizer`, `sedative`) affichés dans l'onglet Stats des médicaments et dans les cartes Psyche (`TraumaCardUtility.DrawChemLine`), ainsi que les 6 libellés d'icônes d'opérations apparaissent en anglais.
- **Comment le reproduire** : Jouer en français, ouvrir l'onglet Stats d'un anxiolytique ou tabasser un prisonnier et ouvrir son onglet Santé.
- **Correctif proposé** : Ajouter les traductions correspondantes dans `Languages/French/DefInjected/HediffDef/`, `Languages/French/DefInjected/ChemicalDef/` et `Languages/French/DefInjected/ThingDef/`.

---

## Basse

### 16. Allocations LINQ évitables dans le watcher horaire et `Alert_TraumaBreakImminent`

- **Fichier et ligne** : `Source/GameComponent_TraumaWatcher.cs:124, 194-201, 488, 511-528`, `Source/Alerts/Alert_TraumaBreakImminent.cs:19-31`
- **Gravité** : Basse
- **Effet en jeu** : Pas de coût par tick (le watcher tourne toutes les 2500 ticks), mais `TryEmerge` appelle `PickCondition` (qui alloue `.Where().ToList()`) avant de tester `value < threshold`, générant 3 allocations de liste par colon chaque heure même quand les jauges sont à 0. De même, `CleanupStale()` alloue 3 listes LINQ chaque heure et `Alert_TraumaBreakImminent.Culprits()` alloue une `List<Pawn>` à chaque rafraîchissement d'alerte même quand aucun colon n'est concerné.
- **Comment le reproduire** : Profiler les allocations GC sur une colonie de 20+ colons pendant quelques jours en jeu.
- **Correctif proposé** : Tester `if (value <= 0f) return;` (ou vérifier le seuil minimal avant `PickCondition`), réutiliser un buffer statique dans `CleanupStale()`, et renvoyer une liste vide partagée dans `Alert_TraumaBreakImminent` (comme dans `Alert_SelfHarmRisk.cs:29`).

### 17. Cache statique `GameComponent_TraumaWatcher.cached` non libéré au retour menu

- **Fichier et ligne** : `Source/GameComponent_TraumaWatcher.cs:111-116`
- **Gravité** : Basse
- **Effet en jeu** : Après retour au menu principal (`Current.Game == null`), `cached` continue de référencer l'ancien `GameComponent` (et ses dictionnaires de `Pawn`), retardant leur collecte par le GC jusqu'à l'instanciation d'une nouvelle partie.
- **Comment le reproduire** : Charger une partie puis revenir au menu principal ; le champ statique `cached` pointe toujours sur l'instance de la partie fermée.
- **Correctif proposé** : Vérifier `Current.Game != null` dans `Get()` ou réinitialiser `cached` si `Current.Game == null` (et vérifier `cached != null && Current.Game != null`).

### 18. `JobDriver_BeatPrisoner.beatTicksElapsed` non persisté dans `ExposeData`

- **Fichier et ligne** : `Source/Jobs/JobDriver_BeatPrisoner.cs:25, 55-56`
- **Gravité** : Basse
- **Effet en jeu** : En cas de sauvegarde/chargement en plein passage à tabac, `beatTicksElapsed` repart à 0, ce qui déclenche immédiatement un coup supplémentaire (`0 % ExchangeInterval == 0`) à la reprise.
- **Comment le reproduire** : Sauvegarder pendant l'animation de tabassage juste après un coup, puis recharger : un nouveau coup part immédiatement.
- **Correctif proposé** : Surcharger `ExposeData()` dans `JobDriver_BeatPrisoner` et y ajouter `Scribe_Values.Look(ref beatTicksElapsed, "beatTicksElapsed", 0);`.

### 19. Indice de stage non borné dans `ThoughtWorker_MadScience` et accès non protégé à `TraumaMod.Settings`

- **Fichier et ligne** : `Source/Personality/ThoughtWorker_MadScience.cs:19`, `Source/Personality/PersonalityModulation.cs:45,68,81,90`, `Source/Personality/StatPart_Personality.cs:27`, `Source/Personality/StatPart_SurgeonMastery.cs:27`, `Source/HarmonyPatches/PersonalityRomancePatch.cs:16`
- **Gravité** : Basse
- **Effet en jeu** : `ThoughtState.ActiveAtStage(t.Degree - 1)` lève une exception hors bornes si un mod ou une commande debug attribue un degré inattendu à `Trauma_MadScience`. Par ailleurs, plusieurs classes lisent `TraumaMod.Settings.enablePersonality` sans opérateur `?.` (contrairement à `Alert_RimpsycheCoexistence.cs:34` et `TraumaMod.cs:85`), ce qui peut casser si un `StatPart` est évalué hors cycle normal d'initialisation.
- **Comment le reproduire** : Ajouter `Trauma_MadScience` avec un degré 0 ou 4 via outil tiers/debug, ou évaluer `StatPart_Personality` avant initialisation de `TraumaMod.Settings`.
- **Correctif proposé** : Borner l'indice (`Mathf.Clamp(t.Degree - 1, 0, def.stages.Count - 1)`) si `def?.stages != null && def.stages.Count > 0`, et utiliser `TraumaMod.Settings?.enablePersonality != true`.
