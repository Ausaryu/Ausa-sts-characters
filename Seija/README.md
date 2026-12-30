# Seija Kijin, personnage pour Slay the Spire 2

Mod de fan non officiel, d'après Touhou Project. Il demande le jeu en 0.115.0 ou plus, et **pas BaseLib**.
C'est un prototype : il n'a pas encore tourné dans le vrai jeu.

## Mécanique

| Terme | Effet |
|---|---|
| **Endroit, Envers** | Le côté de Seija. Chaque combat commence à l'Endroit, et le côté se garde entre les tours. |
| **Carte à deux faces** | Applique la face du côté actuel, puis fait basculer Seija. Rejouée par un Écho, elle applique l'autre face. |
| **Basculer** | Changer de côté. D'autres cartes, des pouvoirs et des reliques comptent les bascules du tour. |

Une flèche sur chaque carte à deux faces montre la face active, et l'icône « Envers » s'affiche sous Seija. L'ordre dans lequel on
joue sa main décide donc de ce que font les cartes suivantes. Quelques cartes trichent avec la règle : *Étiquette à contresens*
retourne une seule carte pour tout le combat, *Les deux visages* applique les deux faces, *Échange des rangs* échange deux coûts.

## Contenu

30 cartes, dont 9 à deux faces (4 de base, 10 communes, 8 peu communes, 6 rares, 2 anciennes), 5 reliques et 1 potion.
Textes en français et en anglais.

Provisoire : toutes les images (`tools/art.py`). Le modèle, le compteur d'énergie et les sons sont empruntés au Soldat de fer.

## Commandes

```sh
bash scripts/test_rules.sh  # tests sans le jeu, contre une maquette du moteur (tests/Stub)
bash scripts/build.sh       # teste, compile contre le jeu, assemble build/Seija
bash scripts/install.sh     # assemble et installe dans le dossier mods/ du jeu (jeu fermé)
bash scripts/uninstall.sh
```

Le dossier du jeu se règle dans `scripts/common.sh` ou par `STS2_DIR`, le SDK .NET 9 par `TOOLS_DIR`.

## Crédits

Le socle sans BaseLib (`mod/src/Core`, `mod/src/Compat`, `tools/PckBuilder`) vient de
[The Drowned](https://github.com/fabien5525/STS2_TheDrowned) de fabien5525, en partie adapté de ClassicMode d'Ausaryu.
Touhou Project et Seija Kijin appartiennent à Team Shanghai Alice.
