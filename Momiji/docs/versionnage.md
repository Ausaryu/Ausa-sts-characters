# Règles de versionnage du mod Momiji

Adoptées le 2026-12-24, reprises du mod ClassicMode. Elles s'appliquent au **mod** (`mod/`).

## 1. Format
Versionnage sémantique `MAJEUR.MINEUR.CORRECTIF` (ex. `0.3.1`), sans suffixe.

## 2. Quel numéro augmenter
### Avant la 1.0.0
| Changement | Version |
|---|---|
| Nouveauté visible en jeu : cartes, reliques, mécanique, animations | `0.MINEUR+1.0` |
| Correction ou ajustement sans nouveauté : bug, texte, image, équilibrage | `0.MINEUR.CORRECTIF+1` |

### La 1.0.0
Première version complète, validée par l'utilisateur en solo et en multijoueur.

### Après la 1.0.0
| Changement | Version |
|---|---|
| Sauvegardes ou parties multijoueur incompatibles avec la version précédente | MAJEUR |
| Nouveau contenu compatible | MINEUR |
| Corrections | CORRECTIF |

## 3. Une source unique
- Le numéro est défini **uniquement** par `<Version>` dans `mod/Momiji.csproj`.
- `bash scripts/version.sh set X.Y.Z` le modifie et le recopie dans le manifeste `mod/Momiji.json`.
- `scripts/build.sh` refuse de compiler si les deux diffèrent.

## 4. Publier une version (toute installation dans le jeu, ou tout envoi à quelqu'un)
1. `bash scripts/version.sh set X.Y.Z` selon la section 2.
2. Ajouter une entrée en tête de `CHANGELOG.md`, datée, avec les rubriques utiles : Added, Changed, Fixed, Removed.
   On décrit ce que le joueur voit, en anglais simple. `install.sh` refuse une version sans entrée.
3. Lancer les tests : `bash scripts/test_game.sh`.
4. Installer, jeu fermé : `bash scripts/install.sh`.
5. Commiter avec le message `Momiji vX.Y.Z : <résumé>`.
6. Poser le tag annoté `momiji-vX.Y.Z` : `bash scripts/version.sh tag`. Il n'est poussé que s'il existe un dépôt distant `origin`.

Règles associées :
- **Un numéro publié ne change plus.** Toute modification ultérieure, même d'une ligne, prend un nouveau numéro.
- Un travail pas encore installé est noté dans la rubrique « Unreleased » de `CHANGELOG.md`.
- En multijoueur, tous les joueurs doivent avoir la même version.
- `min_game_version`, dans le manifeste, est la version de STS2 sur laquelle le mod a été vérifié.
