# Seija, mod Slay the Spire 2

- **Sans BaseLib** : `dependencies` reste vide. Le socle est dans `mod/src/Core` et `mod/src/Compat`.
- **Versionnage obligatoire** (`docs/versionnage.md`) : toute installation dans le jeu et tout envoi à quelqu'un est une version.
  - MINEUR+1 pour une nouveauté, CORRECTIF+1 pour une correction ou un équilibrage.
  - Étapes : `scripts/version.sh set X.Y.Z`, entrée dans `CHANGELOG.md` (en anglais), tests, `scripts/install.sh`, commit
    « Seija vX.Y.Z : … », puis `scripts/version.sh tag`.
  - Un numéro publié ne change plus. Ne pas installer pendant que le jeu tourne.
- L'utilisateur ne teste en jeu qu'à la toute fin : vérifier soi-même tout ce qui peut l'être avec
  `scripts/test_game.sh` (vrai jeu en bac à sable ; `SHOTS=1` et relire les captures pour tout changement visuel).
- Une nouvelle carte = sa ligne chiffrée dans `tests/GameTests/src/EffectTests.cs` ; un effet particulier = un cas dans `MechanicsTests.cs`.
- Règle des deux faces : `mod/src/Rules/Sense.cs` et `mod/src/Cards/TwoFacedCard.cs`. Le sens change toujours après l'effet.
  Un tiers des cartes au plus a deux faces, de préférence de nature différente.
- `reference/` contient du code et des ressources propriétaires : ne jamais le commiter ni le publier.
