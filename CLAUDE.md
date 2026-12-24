# Momiji, mod Slay the Spire 2

- **Versionnage obligatoire** (`docs/versionnage.md`) : toute installation dans le jeu et tout envoi à quelqu'un est une version.
  - MINEUR+1 pour une nouveauté, CORRECTIF+1 pour une correction ou un équilibrage.
  - Étapes : `scripts/version.sh set X.Y.Z`, entrée dans `CHANGELOG.md` (en anglais), tests, `scripts/install.sh`, commit
    « Momiji vX.Y.Z : … », puis `scripts/version.sh tag`.
  - Un numéro publié ne change plus. Ne pas installer pendant que le jeu tourne.
- `reference/` contient du code et des ressources propriétaires : ne jamais le commiter ni le publier.
