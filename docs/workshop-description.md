# Steam Workshop description

Superseded by `Workshop/description.bbcode` (hybrid format, no plates). Kept for the French text and the plates version.

Ready-to-paste descriptions for the Steam Workshop page (Steam BBCode), in English and in French.
Each one stays under the 8,000-character limit of a Workshop description.

- Every figure comes from the mod's Defs and code, counted on 2026-12-13: 12 conditions
  (`Defs/HediffDefs_Conditions.xml`), 6 drugs (`Defs/ThingDefs_Drugs_*.xml`), 24 personality
  facets (`Defs/Psyche/PsycheFacetDefs.xml`), hourly watcher (`Source/GameComponent_TraumaWatcher.cs`).
  Update the text when the content changes.
- Names follow the in-game labels: English Defs, and `Languages/French` for the French text.
- The `[img]` lines point to the plates and banners of the `workshop/` folder (pull request #6).
  They only display once that folder is on `main`: merge #6 first, or remove those lines.
  The plates are in English, the French text says so.
- An upload from inside RimWorld can bring back the `About/About.xml` description: check the
  Workshop page again after each upload from the game.

## English

```bbcode
[b]What your colonists live through stays with them.[/b]
Trauma of the Rim adds a mental-health layer in the spirit of Darkest Dungeon: twelve conditions, each with a real cause, a course and a way back.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-details.png[/img]
[list]
[*][b]12 conditions, each with a cause.[/b] A near-death blow, the loss of someone close, grinding misery or an inborn predisposition: combat trauma, survivor's guilt, major depression, panic disorder, paranoia and more.
[*][b]Time and friends heal.[/b] Most conditions fade as normal life resumes, and a good talk with someone close helps. There is no new need to manage.
[*][b]Lasting marks are rare.[/b] Only a condition that keeps coming back at its worst for six days in total can turn into a permanent trait, and a good outcome is more likely than a bad one.
[*][b]Care for the hard cases.[/b] A therapy desk, colonists who try to calm a friend in crisis, and six drugs: antidepressant, anxiolytic, antipsychotic, mood stabilizer, herbal calmative and tranquil.
[*][b]A dark side, if you want it.[/b] Beat prisoners to break their resistance, or operate: lobotomy, terror conditioning, vivisection, medical experiments, mutilation. Victims hate their tormentor, and the surgeon slowly turns into a mad scientist.
[*][b]A hidden personality.[/b] Every colonist gets one, built on 24 facets, and it quietly shapes how they get along.
[/list]
Everything is available from the start, with no research to unlock.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-contents.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/mechanics.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/conditions-1.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/conditions-2.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/care.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/medicine.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/coercion-1.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/coercion-2.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/psyche.png[/img]

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-faq.png[/img]
[b]Which versions?[/b]
RimWorld 1.6 and 1.7. Requires Harmony.

[b]Which languages?[/b]
English, French, German, Spanish, Japanese, Korean and Simplified Chinese are fully translated (machine translation). Italian, Polish, Brazilian Portuguese, Russian and Turkish are partly translated: the rest shows in English. Corrections are welcome on GitHub.

[b]Can I add it to an existing save?[/b]
Yes. Each colonist gets a personality the first time the game needs it. Removing the mod from an ongoing save is not supported.

[b]Does it work with DLCs and other mods?[/b]
It only adds content and replaces nothing from the base game. It works with or without DLCs and with most pawn mods. Modded races are covered when they are flesh-and-blood humanlikes. The operations use the human body: a race with a different body needs a small patch, explained in Patches/Patch_RecipeUsers.xml on GitHub.

[b]Who can be affected?[/b]
Conditions only strike adult, flesh-and-blood colonists. Children, androids and mechanoids are left out on purpose.

[b]Is it heavy on performance?[/b]
No. The mod reacts to game events and checks on colonists once per in-game hour.

[b]Do I have to use the dark side?[/b]
No. Nothing happens unless you order a beating or an operation.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-known-issues.png[/img]
None known at the moment. Report bugs on GitHub, with your log file if you can.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-credits.png[/img]
Made by Fandeline. Source code on GitHub, MIT license: [url=https://github.com/PurrlogicTR/TraumaOfTheRim]github.com/PurrlogicTR/TraumaOfTheRim[/url]
```

## Français

```bbcode
[b]Ce que vivent vos colons laisse des traces.[/b]
Trauma of the Rim ajoute une couche de santé mentale dans l'esprit de Darkest Dungeon : douze troubles, chacun avec une vraie cause, une évolution et un chemin de retour.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-details.png[/img]
[list]
[*][b]12 troubles, chacun avec sa cause.[/b] Frôler la mort, perdre un proche, s'user dans la misère ou naître prédisposé : trauma de combat, culpabilité du survivant, dépression majeure, trouble panique, paranoïa, entre autres.
[*][b]Le temps et les amis soignent.[/b] La plupart des troubles s'estompent quand la vie reprend son cours, et une bonne discussion avec un proche aide. Aucun nouveau besoin à gérer.
[*][b]Les séquelles restent rares.[/b] Seul un trouble qui revient au plus fort pendant six jours au total peut devenir un trait permanent, et l'issue favorable reste la plus probable.
[*][b]Des soins pour les cas difficiles.[/b] Un bureau de thérapie, des colons qui tentent de calmer un ami en crise, et six médicaments : antidépresseur, anxiolytique, antipsychotique, stabilisateur d'humeur, calmant aux plantes et tranquil.
[*][b]Une face sombre, si vous le voulez.[/b] Battre les prisonniers pour briser leur résistance, ou opérer : lobotomie, conditionnement par la terreur, vivisection, expériences médicales, mutilations. Les victimes haïssent leur bourreau, et le chirurgien devient peu à peu un savant fou.
[*][b]Une personnalité cachée.[/b] Chaque colon en reçoit une, bâtie sur 24 facettes, qui pèse en silence sur ses relations.
[/list]
Tout est disponible dès le départ, sans recherche à débloquer.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-contents.png[/img]
Les planches sont en anglais.
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/mechanics.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/conditions-1.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/conditions-2.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/care.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/medicine.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/coercion-1.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/coercion-2.png[/img]
[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/psyche.png[/img]

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-faq.png[/img]
[b]Quelles versions ?[/b]
RimWorld 1.6 et 1.7. Harmony est requis.

[b]Quelles langues ?[/b]
Anglais, français, allemand, espagnol, japonais, coréen et chinois simplifié sont traduits en entier (traduction automatique). L'italien, le polonais, le portugais du Brésil, le russe et le turc sont traduits en partie : le reste s'affiche en anglais. Les corrections sont bienvenues sur GitHub.

[b]Peut-on l'ajouter à une partie en cours ?[/b]
Oui. Chaque colon reçoit sa personnalité dès que le jeu en a besoin. Retirer le mod d'une partie en cours n'est pas pris en charge.

[b]Et les DLC, les autres mods ?[/b]
Le mod ajoute du contenu sans rien remplacer du jeu de base. Il fonctionne avec ou sans DLC et avec la plupart des mods de colons. Les races moddées sont prises en compte si ce sont des humanoïdes de chair et de sang. Les opérations visent le corps humain : une race au corps différent demande un petit patch, expliqué dans Patches/Patch_RecipeUsers.xml sur GitHub.

[b]Qui peut être touché ?[/b]
Les troubles ne frappent que les colons adultes, de chair et de sang. Enfants, androïdes et mécanoïdes restent à l'écart, volontairement.

[b]Est-ce lourd pour les performances ?[/b]
Non. Le mod réagit aux événements du jeu et passe les colons en revue une fois par heure de jeu.

[b]La face sombre est-elle obligatoire ?[/b]
Non. Rien ne se passe tant que vous n'ordonnez ni passage à tabac ni opération.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-known-issues.png[/img]
Aucun connu pour l'instant. Signalez les bugs sur GitHub, avec votre fichier de log si possible.

[img]https://raw.githubusercontent.com/PurrlogicTR/TraumaOfTheRim/main/workshop/img/bar-credits.png[/img]
Créé par Fandeline. Code source sur GitHub, licence MIT : [url=https://github.com/PurrlogicTR/TraumaOfTheRim]github.com/PurrlogicTR/TraumaOfTheRim[/url]
```
