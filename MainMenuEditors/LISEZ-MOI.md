# [Aetherion] Main Menu Editors

**RimWorld 1.7 · Prototype 0.1.1 · Harmony requis**

Ouvre **Éditeurs** dans le menu principal du jeu. Les boutons dépendent des extensions actives.

| Éditeur | Prérequis | Fichier natif |
| --- | --- | --- |
| Xénotypes | Biotech | `Xenotypes/*.xtp` |
| Idéoligions | Ideology | `Ideos/*.rid` |
| Androïdes | Biotech, VRE Android et ses dépendances | `AndroidProjects/*.xtp` |
| Scénarios | Jeu de base | `Scenarios/*.rsc` |

## Installation manuelle

1. Ferme RimWorld. Extrais l’archive dans le dossier local `Mods`. Si tu utilises directement le dépôt, copie uniquement `About`, `Assemblies` et `Languages` depuis `MainMenuEditors` dans `Mods/MainMenuEditors`. Vérifie que le chemin obtenu se termine par `Mods/MainMenuEditors/About/About.xml`.
2. Active le mod après Harmony, le jeu de base, les DLC et VRE Android si tu l’utilises. ColonyTogether n’est pas requis.
3. Utilise d’abord un profil jetable. Donne un nom inédit à chaque création pour conserver tes anciens fichiers.

Si Weather Reimagined prépare ses textures au démarrage, sa fenêtre peut masquer tout le menu principal. Attends sa fermeture pour accéder à **Éditeurs**.

## Thème LFS des idéoligions

Si tu utilises [LFS] UI Rethemed – Core et Ideology, place Main Menu Editors après ces deux mods. Dans les réglages de LFS Ideology, active **Themed ideoligion windows** et **Themed when starting a game**. Les pages de choix et de configuration reprennent alors le thème de la création de colonie. La liste des raccourcis **Éditeurs** conserve sa présentation.

Le thème est facultatif. Si LFS est absent ou désactivé, le jeu garde son rendu classique. Le mod respecte tes réglages. Une mise à jour des interfaces internes de LFS peut nécessiter une adaptation.

## Utilisation

- **Xénotypes et androïdes** — Choisis les gènes ou composants, puis enregistre. Tu pourras recharger la création dans l’éditeur correspondant lors d’une autre partie. Les androïdes ont leur propre dossier.
- **Scénarios** — L’éditeur démarre sur une proposition aléatoire. Charge ton scénario, passe en mode édition, sauvegarde sous un nouveau nom, puis fais Retour. Le raccourci s’arrête avant le choix du narrateur.
- **Idéoligions** — Choisis une base, charge un fichier ou crée une idéoligion personnalisée. Utilise le bouton de sauvegarde avant de revenir aux préréglages, puis au menu principal. Certains thèmes peuvent encore afficher Suivant.
- **Compatibilité des idéoligions** — Laisse cette case décochée, sauf si un mod exige des tuiles de planète. Elle autorise une planète temporaire à 5 % de couverture pour cette ouverture uniquement. Cette opération peut être lente.

Les autres éditeurs n’ont pas besoin de planète. Les fichiers restent dans le profil RimWorld utilisé pour les créer. Garde les mods qui fournissent les gènes, mèmes et règles de scénario.

Un xénotype personnalisé sauvegardé en `.xtp` ne remplace pas automatiquement un ancien `XenotypeDef`. Si un scénario utilisait une définition fournie par un mod retiré, il faut adapter ce scénario avant de le réutiliser.

Les [résultats et la procédure de test](Tests/README.md) et les [instructions de compilation](README.md) sont en anglais. Le code et les tests ont été préparés avec l’aide d’agents IA.
