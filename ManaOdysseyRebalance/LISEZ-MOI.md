# [Aetherion] Mana Odyssey Rebalance – Maîtrise du noyau

[English](README.md) · [Proposition 3](https://aetherion-mana-odyssey.goldenthrush7.chatgpt.site/#audit/core)

Version expérimentale **0.2.0** pour **RimWorld 1.7** et **Mana Odyssey 1.0.5.1**. Ce module autonome applique la proposition de Zephiril. Les points permettent d’apprendre et d’améliorer les sorts. Le noyau permanent fixe le niveau maximal utilisable.

| Rang du sort | Niveaux 1–2 | Niveaux 3–4 | Niveau 5 |
| --- | --- | --- | --- |
| Novice | Noir 0 | Rouge 3 | Orange 6 |
| Adepte | Rouge 3 | Orange 6 | Jaune 9 |
| Expert | Orange 6 | Jaune 9 | Argent 12 |
| Saint | Jaune 9 | Argent 12 | Blanc 15 |
| Roi | Argent 12 | Blanc 15 | Blanc 17 |
| Empereur | Blanc 15 | Blanc 16 | Blanc 17 |
| Divin | Blanc 17 | Blanc 17 | Blanc 17 |

Le nombre indique le premier stade permanent requis. Les points, les prérequis, les affinités et les réglages plus stricts restent valables. Même en désactivant la limite d’origine, les seuils du tableau restent actifs. L’avance temporaire de Future Self ne débloque aucun niveau.

## Installation

Fermez le jeu et extrayez l’archive dans RimWorld/Mods. Vérifiez la présence de `ManaOdysseyRebalance/About/About.xml`. Pour une installation depuis les sources, copiez uniquement About, Assemblies et Languages dans le dossier du mod. Gardez les tests hors du jeu.

Activez Harmony, Core, Royalty, MANA ODYSSEY puis **[Aetherion] Mana Odyssey Rebalance**. Faites le premier essai sur une copie de la sauvegarde. Utilisez la même version et le même ordre de chargement chez tous les joueurs.

## Réglages

Ouvrez **Options → Paramètres des mods → [Aetherion] MO · Maîtrise du noyau**. Ce module remplace la version 0.1.0. Ne gardez qu’un exemplaire. Aucun autre module Aetherion n’est requis.

Le premier réglage impose le palier des niveaux 3–4 et le second celui du niveau 5. Désactiver le second permet de maîtriser le sort dès que le niveau 4 devient accessible. Avec les deux seuils désactivés, le rang de base reste requis. Les stades empruntés ne comptent que si vous activez cette option. Désactivez le module entier pour retrouver toutes les règles d’origine. Redémarrez après modification et utilisez les mêmes réglages sur chaque machine.

## Exemple

Un mage au noyau noir qui connaît déjà Mana Bolt au niveau 5 garde son investissement. Il utilise le niveau 2, puis le niveau 4 au rouge et récupère les trois perforations du niveau 5 à l’orange. Aucun point supplémentaire à payer. Le panneau affiche le niveau acquis et le niveau utilisable quand ils diffèrent.

Le plafond couvre les achats, les grimoires, les sorts forgés, les copies et les attaques des invocations. Un sort obtenu uniquement par un artefact chargé garde son niveau propre. Les capacités propres à chaque créature suivent le niveau effectif de son sort d’invocation. Au noir, le Sproutling garde donc Healing Sap. Le mage doit attendre le rouge pour lancer lui-même ce soin. Si des mods attribuent la même créature à plusieurs rangs d’invocation, le plus élevé est retenu. Les invocations déjà présentes conservent leur durée.

Cette version ne touche ni aux dégâts de base, ni aux quantités de bois, ni à la nutrition, ni à l’automatisation hors combat, ni aux délais divins. Elle n’ajoute aucune donnée à la sauvegarde. Les adaptations multijoueurs restent dans MPCompat. Les essais en partie multijoueur restent à faire.
