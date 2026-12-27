# Momiji, personnage pour Slay the Spire 2

Mod de fan non officiel, écrit de zéro : mécaniques et cartes ne reprennent aucun autre personnage.
Il requiert **BaseLib** (Workshop, 3.4.9 ou plus) et le jeu en 0.115.0 ou plus.

## Mécaniques

| Mécanique | Effet |
|---|---|
| **Guetter N** | Regarder les N cartes du dessus de la pioche et défausser celles qu'on veut. Les autres deviennent **Repérées** : certaines cartes y gagnent un bonus, jusqu'à ce qu'elles quittent la main. |
| **Flair** | Affliction : le premier coup de chaque Attaque fait autant de dégâts en plus à cet ennemi, puis le Flair baisse de 1. |
| **Riposte** | Un coup ennemi bloqué, même en partie, est rendu. Dure jusqu'au tour suivant. |
| **Promotion** | Jouée assez de fois (une fois pour la plupart), une Pièce de shogi devient une forme plus forte pour le reste du combat. *Avancer* réduit le nombre de coups restants, et chaque *Écho* (Replay) compte comme un coup. |

## Contenu

91 cartes (4 de base, 20 communes, 38 peu communes, 27 rares, 2 anciennes) dont 5 réservées au multijoueur,
10 formes promues, 9 reliques et 3 potions. Textes en français et en anglais.

## Visuels et sons

| Élément | Source | Script |
|---|---|---|
| Modèle animé | `mod/art/momiji_poses.png` | `model_layers.py`, `model_rig.py` |
| Portrait, fond de sélection, mains, icône, Rondache laquée | `mod/art/pack/` | `character_art.py` |
| Compteur d'énergie, traînée, transition, images d'effets | feuille et bouclier de `mod/art/pack/` | `interface.py` |
| Illustrations de cartes | `mod/art/cards/codex/`, puis `generated/` | `card_art.py` |
| Icônes de pouvoirs, reliques, potions | `mod/art/icons/src/` | `icons.py` |
| Sons (échantillons mixés) | banque Sonniss GDC, hors dépôt | `sounds.py`, `../scripts/sfx.py` |

L'effet de chaque carte est choisi dans `mod/src/Core/CardEffects.cs`, avec les briques de `MapleVfx.cs`.
Une image absente est remplacée par une ressource du jeu (`mod/src/Core/Art.cs`).

## Commandes

```sh
bash scripts/build.sh      # vérifie les textes, compile, assemble build/Momiji
bash scripts/install.sh    # compile et installe dans le dossier mods/ du jeu (jeu fermé)
bash scripts/uninstall.sh
bash scripts/test_game.sh  # tests dans une copie isolée du jeu
```

Les chemins se règlent dans `scripts/common.sh`, ou par `STS2_DIR`, `BASELIB_DIR` et `TOOLS_DIR`.
