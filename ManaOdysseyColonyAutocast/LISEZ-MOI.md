# [Aetherion] Mana Odyssey Rebalance – Sorts automatiques de colonie

[English](README.md) · Version expérimentale **0.2.1** pour RimWorld 1.7 et Mana Odyssey 1.0.5.1

Extrayez `ManaOdysseyColonyAutocast` dans RimWorld/Mods. Activez Harmony, Core, Royalty et MANA ODYSSEY avant ce module. Aucun autre mod Aetherion n’est requis. Faites le premier essai sur une copie de la sauvegarde.

Ouvrez **Options → Paramètres des mods → [Aetherion] MO · Sorts automatiques de colonie**. Redémarrez RimWorld après modification. Le bouton des valeurs par défaut ne réinitialise que cette page.

Les cinq profils sont désactivés par défaut et se règlent indépendamment des sorts de combat. Survolez chaque sort pour lire sa règle. Seuls les sorts de base vérifiés sont admis. Les variantes, sorts forgés et artefacts restent manuels.

- **Stanch** donne la priorité aux saignements pouvant être pansés. Il peut aussi restaurer le sang à partir de 10 % de perte.
- **Mend** panse les saignements, même sur une petite blessure. Il soigne aussi dès 10 % de perte de sang ou cinq points de blessures admissibles.
- **Healing Sap** exige cinq points de blessures admissibles. La faim seule ne suffit jamais. L’onglet Sève curative du module Équilibrage des sorts règle l’apport alimentaire.
- **Quicken** cible les chercheurs, bâtisseurs et artisans immobiles après 180 ticks de travail. Le bonus ne se cumule pas.
- **Cheer** exige deux colons éveillés, non mobilisés, à 50 % de loisirs ou moins et sans souvenir récent du sort. Le lanceur peut compter. Le contrôle de propriété couvre toute la zone d’effet, y compris les autres bénéficiaires.

Les mages inoccupés peuvent lancer un sort pendant une attente ou une promenade. Les tâches en cours, les ordres en file, les objets transportés et les combats sont préservés. Le rayon de recherche par défaut est de 12 cases. La réserve après paiement vaut 40 % en temps normal et 15 % pour Stanch en cas de saignement actif. La tâche d’origine gère le paiement et le délai. Les sorts automatiques ne rapportent aucun point. Les conditions sont revérifiées avant paiement et lors des effets différés.

La [description de SmartAutoCast sur le Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856532344) a inspiré le triage, les explications et le soutien des loisirs. Utilisez un seul système automatique hors combat à la fois. Leur utilisation conjointe reste à tester.

Pour ColonyTogether, installez aussi **MPCompat Mana Odyssey OwnClocks 1.3.3** sur chaque poste avant les essais. L’hôte vérifie que tous les bénéficiaires ont le même propriétaire connu, y compris dans la zone de Cheer. Les soins manuels entre alliés gardent leurs permissions distinctes. Sans le correctif, seule la faction est vérifiée.

En multijoueur, utilisez les mêmes versions, le même ordre de chargement et les mêmes réglages sur chaque machine. Ces paramètres sont locaux. La synchronisation relève de MPCompat. Les essais multijoueurs restent à faire.
