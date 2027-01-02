# Koishi, mod Slay the Spire 2

- **Sans BaseLib** : `dependencies` reste vide. Le socle est dans `mod/src/Core` et `mod/src/Compat`.
- **Versionnage obligatoire** (`docs/versionnage.md`) : toute installation dans le jeu et tout envoi à quelqu'un est une version.
  - MINEUR+1 pour une nouveauté, CORRECTIF+1 pour une correction ou un équilibrage.
  - Étapes : `scripts/version.sh set X.Y.Z`, entrée dans `CHANGELOG.md` (en anglais), tests, `scripts/install.sh`, commit
    « Koishi vX.Y.Z : … », puis `scripts/version.sh tag`.
  - Un numéro publié ne change plus. Ne pas installer pendant que le jeu tourne.
- Règles : `mod/src/Rules/Instinct.cs` (Instinct, séquence de fin de tour, cible) et `HandOrder.cs` (déplacements dans la main).
  - Seul un effet de carte réordonne la main. Un gain permanent d'Instinct n'existe qu'en relique.
  - Tester `Instinct.IsUnconscious(card)`, jamais la classe `UnconsciousCard` : Seconde nature rend Inconsciente une carte ordinaire.
  - Une carte quitte la main avant son effet : les voisines se lisent par `Instinct.CurrentSequence(player)`.
  - Chaque exemplaire n'est tenté qu'une fois par tour : c'est ce qui empêche les boucles.
- Une nouvelle carte = son effet de base et amélioré testé dans `tests/GameTests/src` (`EffectTests.cs`, `UncommonTests.cs` ou
  `RareTests.cs`), et le total de `BootTests.cs` ajusté. Reliques et potions : `RelicTests.cs`.
- Tout changement visuel se vérifie sur les captures de la suite `visuals`, et de la suite `rig` pour le modèle.
- Textes : `mod/pck/KoishiKomeiji/localization`. Images : `scripts/images.py`. Modèle : `scripts/model_layers.py`, puis `model_rig.py`,
  qui écrit toutes les scènes du personnage : ne pas les retoucher à la main.
- Les patchs d'animation reconnaissent le squelette de Koishi à sa scène : ceux de Doremy et de Momiji ont les mêmes noms de nœuds.
- `reference/` contient du code et des ressources propriétaires : ne jamais le commiter ni le publier.
