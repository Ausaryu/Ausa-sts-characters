# Koishi Komeiji, personnage pour Slay the Spire 2

Mod de fan non officiel, d'après Touhou Project. Il demande le jeu en 0.115.0 ou plus, et **pas BaseLib**.
C'est un prototype : il tourne dans le vrai jeu, mais son équilibrage n'est pas encore mesuré.

## Mécanique

| Terme | Effet |
|---|---|
| **Inconsciente** | La carte ne se joue pas à la main. Elle se joue seule à la fin du tour, de gauche à droite, pour de l'Instinct. |
| **Instinct** | 1 à la fin de chaque tour, plus 1 par énergie non dépensée, plus les gains du tour. Le reste est perdu. |
| **Trop chère** | Une carte que l'Instinct restant ne paie pas est sautée, et la suivante est tentée. |
| **Cible** | Le dernier ennemi visé par une Attaque du joueur, sinon le plus à gauche. |

L'ordre de la main compte donc, et seuls des effets de cartes le changent.
Pendant le tour, l'Instinct à venir s'affiche au-dessus de l'énergie, et les cartes qui se joueraient brillent en or.

Trois façons de jouer : l'**Enchaînement** (peu de cartes, bien placées), la **Foule** (une main pleine de cartes Inconscientes
peu chères), **Lâcher prise** (garder son énergie et en être récompensé).

## Contenu

91 cartes (4 de base, 20 communes, 38 peu communes, 27 rares, 2 anciennes), dont 3 réservées au multijoueur, 9 reliques et 3 potions.
Textes en français et en anglais. Crème glacée est retirée des reliques que Koishi peut trouver, car elle ne lui servirait à rien.

## Visuels et sons

| Élément | Script |
|---|---|
| Cartes, pouvoirs, reliques, potions, icônes, mains, écran de sélection | `images.py <dossier source>` |
| Modèle animé, marchand, feu de camp, orbe d'énergie, traînée de carte | `model_layers.py <dossier source>`, puis `model_rig.py` |

Les images sources sont hors dépôt. Elles sont générées avec le LoRA `sts_style_qwen_image_2_1`, à usage non commercial.
Les sons sont empruntés au Soldat de fer.

## Commandes

```sh
bash scripts/build.sh       # compile contre le jeu, assemble build/KoishiKomeiji
bash scripts/test_game.sh   # tests dans le vrai jeu, en bac à sable, sous Linux
pwsh scripts/test_game.ps1  # les mêmes sous Windows, dans une copie isolée du jeu ; -Window : captures
bash scripts/install.sh     # assemble et installe dans le dossier mods/ du jeu (jeu fermé)
bash scripts/uninstall.sh
```

Le dossier du jeu se règle dans `scripts/common.sh` ou par `STS2_DIR`, le SDK .NET 9 par `TOOLS_DIR`.

## Crédits

Le socle sans BaseLib (`mod/src/Core`, `mod/src/Compat`, `tools/PckBuilder`) vient de
[The Drowned](https://github.com/fabien5525/STS2_TheDrowned) de fabien5525, en partie adapté de ClassicMode d'Ausaryu.
Les scripts et le banc de test viennent de Seija, la méthode du modèle animé de Momiji.
Touhou Project et Koishi Komeiji appartiennent à Team Shanghai Alice.
