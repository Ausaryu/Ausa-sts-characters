# Kasen, mod Slay the Spire 2

- **Sans BaseLib** : `dependencies` reste vide. Le socle est dans `mod/src/Core` et `mod/src/Compat`.
- **Versionnage obligatoire** (`docs/versionnage.md`) : toute installation dans le jeu et tout envoi à quelqu'un est une version.
  - MINEUR+1 pour une nouveauté, CORRECTIF+1 pour une correction ou un équilibrage.
  - Étapes : `scripts/version.sh set X.Y.Z`, entrée dans `CHANGELOG.md` (en anglais), tests, `scripts/install.sh`, commit
    « Kasen vX.Y.Z : … », puis `scripts/version.sh tag`.
  - Un numéro publié ne change plus. Ne pas installer pendant que le jeu tourne.
- L'utilisateur ne teste en jeu qu'à la toute fin : vérifier soi-même tout ce qui peut l'être avec
  `scripts/test_game.sh` (vrai jeu en bac à sable ; `SHOTS=1` et relire les captures pour tout changement visuel).
- Une nouvelle carte = sa ligne chiffrée dans `tests/GameTests/src/EffectTests.cs` ; un effet particulier = un cas dans `MechanicsTests.cs`.
- Règles : `mod/src/Rules/Arm.cs` (le bras), `Pack.cs` (les animaux et les Ordres), `Vows.cs` (les Vœux et les Écarts).
  Un animal est une relique : c'est ce qui le sauvegarde et le synchronise.
- `mod/src/Visuals` montre les animaux, le bras et le Vœu en combat. Il lit l'état à chaque image et ne le change jamais : les règles
  ne l'attendent pas, sinon deux joueurs divergeraient.
- Textes : `mod/pck/Kasen/localization`. Images fournies : `tools/card_art.py`. Ne jamais dessiner Kasen à la place de l'illustrateur.
- `reference/` contient du code et des ressources propriétaires : ne jamais le commiter ni le publier.
