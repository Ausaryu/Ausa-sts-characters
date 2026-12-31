# Seija Kijin, personnage pour Slay the Spire 2

Mod de fan non officiel, d'après Touhou Project. Il demande le jeu en 0.115.0 ou plus, et **pas BaseLib**.
C'est un prototype : il tourne dans le vrai jeu, avec des images provisoires et un équilibrage à affiner.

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

91 cartes, dont 22 à deux faces (4 de base, 20 communes, 36 peu communes, 29 rares, 2 anciennes), 9 reliques et 3 potions.
Textes en français et en anglais.

Provisoire : les images des reliques, potions, pouvoirs et icônes (`tools/art.py`). Les illustrations des cartes sont rangées par `tools/card_art.py` ; celles qui montrent Seija seront refaites, sauf Pillarde. Le compteur d'énergie et les sons sont empruntés au Soldat de fer.

## Commandes

```sh
bash scripts/build.sh       # compile contre le jeu, assemble build/Seija
bash scripts/test_game.sh   # tests dans le vrai jeu, en bac à sable (rien d'installé, sauvegardes intactes) ; SHOTS=1 : captures
bash scripts/install.sh     # assemble et installe dans le dossier mods/ du jeu (jeu fermé)
bash scripts/uninstall.sh
```

Le dossier du jeu se règle dans `scripts/common.sh` ou par `STS2_DIR`, le SDK .NET 9 par `TOOLS_DIR`.

## Crédits

Le socle sans BaseLib (`mod/src/Core`, `mod/src/Compat`, `tools/PckBuilder`) vient de
[The Drowned](https://github.com/fabien5525/STS2_TheDrowned) de fabien5525, en partie adapté de ClassicMode d'Ausaryu.
Touhou Project et Seija Kijin appartiennent à Team Shanghai Alice.

## Modèle de combat

Seija a son propre squelette Godot (45 os, sans Spine ni BaseLib) : `mod/pck/scenes/seija/seija_rig.tscn`, avec ses scènes de combat,
du marchand et du feu de camp. `uv run --with numpy --with pillow tools/model_rig.py` les réécrit à partir des calques
`mod/pck/images/seija/model/` ; les gestes sont des poses clés (`ANIMS`), cheveux, jupe et rubans sont simulés (`CHAINS`).
`mod/src/Visuals/SeijaModel.cs` relie les déclencheurs du jeu aux gestes et la retourne quand son sens change.
