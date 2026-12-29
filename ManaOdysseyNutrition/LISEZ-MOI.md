# [Aetherion] Mana Odyssey Rebalance – Équilibrage des sorts

[English](README.md) · Version expérimentale **0.3.0** pour RimWorld 1.7 et Mana Odyssey 1.0.5.1

## Mise à jour depuis Sève curative

1. Fermez RimWorld et mettez à jour Healing Sap dans RimWebSort. Le mod s’appelle désormais **Spell Balance**. Il garde le dossier `ManaOdysseyNutrition`, l’identifiant `manaether.aetherion.manaodysseynutrition` et les réglages de la sève.
2. Désactivez les anciens modules **Combat** et **Resources** avant de relancer le jeu. Leurs fonctions sont intégrées. Si une ancienne DLL reste chargée, elle garde la priorité pour les règles communes et un avertissement apparaît dans le journal.
3. Chargez le mod après Harmony, Core, Royalty et MANA ODYSSEY. La maîtrise du noyau et les sorts automatiques de colonie restent indépendants. Les sorts de mécas nécessitent Biotech. Testez sur une copie de votre sauvegarde.
4. Ouvrez **Options → Paramètres des mods → [Aetherion] MO · Équilibrage des sorts**. Redémarrez après modification. L’interrupteur général et la réinitialisation concernent les six onglets. Désactiver la règle d’un sort rétablit son fonctionnement d’origine.

L’ancien interrupteur général de Sève curative contrôle désormais uniquement la sève. Un refus explicite de la règle alimentaire en 0.2.0 reste valable. Les paramètres des anciens modules Combat et Resources repartent des nouvelles valeurs par défaut. Reportez vos réglages personnalisés si nécessaire. Pour retrouver les anciens rendements du bois, désactivez la progression par puissance et gardez les trois paliers à 6, 8 et 10.

## Valeurs par défaut

Les bases correspondent au rang 1 à puissance normale. Le rang et la puissance du mage s’appliquent une seule fois. La croissance et la récupération d’acier utilisent le multiplicateur de rang et la racine carrée de la puissance. Les durées suivent le calcul d’origine. L’équipement peut dépasser les exemples. Les limites naturelles des jauges, blessures et batteries restent en vigueur. Les délais sont exprimés en secondes de simulation, sauf mention contraire.

| Onglet | Sort | Effet |
| --- | --- | --- |
| Ressources | Timber Harvest | 5 bois × puissance totale, arrondis à l’unité, minimum 1. Blossom ajoute 2 après arrondi. Une récolte réussie lance un délai de 8 h en jeu par mage, commun aux quatre variantes. Les échos ne le contournent pas. |
| Ressources | Smelt | 6 aciers × multiplicateur de croissance par débris compatible. La zone augmente toujours avec la puissance. |
| Agriculture | Ripen | Ajoute 0,4 jour de croissance par plante, rayon de base 3, délai 180 s. Le sort ne force plus le seuil de récolte. |
| Agriculture | Fast Forward | Ajoute 0,25 jour de croissance par impulsion. Le coût continu en mana et la dégradation d’un jour par impulsion pour les aliments et cadavres sont conservés. |
| Agriculture | Raise Grove | Les arbres commencent à 25 % de croissance sur les cases libres. Les plantes existantes sont protégées. |
| Agriculture | Preserve | Suspend la dégradation naturelle durant 120 s avant bonus, délai 180 s. Conserve la dégradation existante. Le temps restant suit l’objet, même après division ou rechargement. La fusion des piles calcule une moyenne pondérée. Les effets magiques directs et Stasis Field restent indépendants. |
| Ingénierie | Jumpstart | 5 unités d’énergie de base par méca, délai 500 s. |
| Ingénierie | Field Weld | 10 PV de base avant bonus, délai 45 s. Seules les blessures temporaires de 24 h en jeu ou moins sont admissibles. |
| Ingénierie | Charge / Arc Weld | 2 unités d’énergie par batterie avant rendement ou 5 PV par cible à chaque demi-seconde, avant bonus. |
| Ingénierie | Mend Stone / Reinforce | 40 points de réparation ou 100 points de protection par bâtiment avant bonus. |
| Ingénierie | Turn the Vanes | Puissance nominale des éoliennes pendant 120 s avant bonus. |
| Sève curative | Healing Sap | 10 % de nourriture × puissance totale, sans plafond supplémentaire. Les Sproutlings héritent de la puissance du sort d’invocation. Le soin direct garde sa base de 5 PV. |
| Vie quotidienne | Cheer / Firework | 5 % ou 10 % de loisirs × puissance totale par colon avant tolérance. Les souvenirs restent inchangés. |
| Vie quotidienne | Stanch / Mend | Retire 0,050 ou 0,025 de perte de sang × puissance avant bonus de soin. Curseurs en millièmes. Les soins des blessures et les pansements restent inchangés. |
| Combat | Dégâts et traversée | Les sept multiplicateurs commencent à 100 %. Stone Fangs traverse au plus 2 cibles supplémentaires avant la maîtrise et 8 ensuite. Crescent Wave en traverse 1, 2 ou 3 selon le rang. La limite facultative de Mana Bomb est désactivée par défaut. |

Au rang 5 avec une puissance doublée, Timber Harvest donne 18 bois avant le bonus de Blossom, Smelt donne 15 aciers par débris et Healing Sap remplit 36 % de la jauge de faim.

Deux options de la sève sont désactivées par défaut. La première limite les soins de tous les Sproutlings à 3 PV par patient toutes les 20 secondes pour une blessure récente et temporaire, sans guérison des maladies ni pansement. La deuxième réserve la guérison de l’intoxication alimentaire à un ordre manuel payé en mana ou avec un artefact.

## Multijoueur et essais

Utilisez les mêmes versions, réglages et ordre de chargement sur chaque poste. Avec ColonyTogether 0.63, installez [MPCompat Mana Odyssey OwnClocks 1.3.3](https://github.com/Manaether/ColonyTogether-MPCompat/tree/main/MPCompat_ManaOdysseyOwnClocks). Les correctifs d’horloge, d’autorité de l’hôte et de sélection des patients restent dans MPCompat. La validation en vraie partie multijoueur reste à faire.

Comparez le même mage avec et sans équipement de puissance. Essayez un champ fraîchement semé et des aliments déjà entamés par la dégradation. Vérifiez après sauvegarde, rechargement, transfert entre colonies à des vitesses différentes et reconnexion. Un ordre invité doit produire un seul effet et un seul délai.

Pour une installation manuelle, copiez About, Assemblies, Languages et compat.json dans RimWorld/Mods/ManaOdysseyNutrition. Depuis le dépôt complet, lancez `pwsh -File Tests/Run.ps1` dans le dossier du module avec .NET 10. Les tests utilisent les chemins Steam habituels ou RW_GAME et RW_WS. Gardez les DLL de test hors du jeu.
