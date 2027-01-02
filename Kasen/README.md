# Kasen Ibaraki, personnage pour Slay the Spire 2

Mod de fan non officiel, d'après Touhou Project. Il demande le jeu en 0.115.0 ou plus, et **pas BaseLib**.
C'est un prototype : il tourne dans le vrai jeu, avec une partie des images provisoires.

## Mécanique

| Terme | Effet |
|---|---|
| **Ordre** | Un animal de ton choix agit, puis il est **Fatigué** jusqu'au tour suivant. Sans animal, c'est le bras qui obéit : 5 dégâts. |
| **Infatigable** | Le prochain Ordre ne fatigue pas l'animal. |
| **Empoigner** | Le bras part tenir un ennemi, la **proie**, et lui applique 1 de Faiblesse. Sa **Prise** (10 au plus) réduit le premier coup de cet ennemi à chaque tour. Chaque affaiblissement posé sur la proie en ajoute 1. Pendant l'absence du bras, les Attaques de Kasen infligent 2 dégâts de moins. |
| **Rappeler** | Le bras revient et inflige 3 dégâts par point de Prise. |
| **Vœu** | Une contrainte pour le tour, une seule à la fois. Tenu, il donne sa récompense et 1 d'Infatigable. |
| **Écart** | Rompre un Vœu. D'autres cartes en profitent. |

Au début de chaque acte, la relique de départ propose d'**adopter** un animal, d'en **améliorer** un (3 niveaux), ou de
**refuser** pour renforcer le bras.

| Animal | Action, aux niveaux 1, 2 et 3 |
|---|---|
| Tigre | 7, 11, 15 dégâts à la proie |
| Aigle | 6, 9, 12 d'Armure |
| Raiju | 4, 7, 10 dégâts à tous les ennemis |
| Jeune dragon | 1, 2, 3 de Faiblesse et de Vulnérabilité à la proie |

Trois façons de jouer : la **Meute** (beaucoup d'animaux), le **Bras** (Prise et Rappels), l'**Ascèse** (Vœux tenus ou rompus).

## Contenu

91 cartes (4 de base, 20 communes, 36 peu communes, 29 rares, 2 anciennes), 9 reliques, 4 animaux, le bras bandé et 3 potions.
Textes en français et en anglais.

Les illustrations des cartes, l'écran de sélection et l'image de Kasen sont fournis, et rangés dans le mod par `tools/card_art.py`.
En combat, chez le marchand et au feu de camp, Kasen est une image fixe, sans geste.

Provisoire : les icônes des reliques, des potions, des pouvoirs, de l'énergie et de la carte, dessinées par `tools/placeholders.py`.
Le compteur d'énergie et les sons sont empruntés au Soldat de fer. Le bras détaché et les animaux ne se voient pas en combat.

## Commandes

```sh
bash scripts/build.sh       # compile contre le jeu, assemble build/Kasen
bash scripts/test_game.sh   # tests dans le vrai jeu, en bac à sable, sous Linux ; SHOTS=1 : captures
pwsh scripts/test_game.ps1  # les mêmes sous Windows, dans une copie isolée du jeu
bash scripts/install.sh     # assemble et installe dans le dossier mods/ du jeu (jeu fermé)
bash scripts/uninstall.sh
```

Le dossier du jeu se règle dans `scripts/common.sh` ou par `STS2_DIR`, le SDK .NET 9 par `TOOLS_DIR`.

## Crédits

Le socle sans BaseLib (`mod/src/Core`, `mod/src/Compat`, `tools/PckBuilder`) vient de
[The Drowned](https://github.com/fabien5525/STS2_TheDrowned) de fabien5525, en partie adapté de ClassicMode d'Ausaryu.
Les scripts et le banc de test viennent de Seija.
Touhou Project et Kasen Ibaraki appartiennent à Team Shanghai Alice.
