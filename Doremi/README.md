# Doremy Sweet, personnage pour Slay the Spire 2

Mod non officiel, écrit de zéro. Aucun code, carte ou mécanique d'un autre personnage n'est repris.
Il requiert **BaseLib** (Workshop, 3.4.9 ou plus) et le jeu en 0.115.0 ou plus.

## Mécaniques

| Mécanique | Effet |
|---|---|
| **Songe** | Une pile de cartes en file d'attente. *Rêver* une carte l'y place. Au début du tour, la plus ancienne se *Réveille* : elle va en main et coûte 1 de moins ce tour. |
| **Dévorer N** | Épuise jusqu'à N cartes du Songe, au choix, pour déclencher un bonus. |
| **Mouton** | Jeton gratuit (Armure et Somnolence). Il ralentit la file du Songe, mais se Dévore bien. |
| **Somnolence** | À 10 (+5 par joueur supplémentaire), l'ennemi s'**Assoupit** : il inflige 50 % de dégâts en moins, et la prochaine Attaque reçue fait le double puis le réveille. |
| **Terreur nocturne** | Quand l'ennemi se réveille, il perd autant de PV, puis la Terreur diminue de moitié. |

## Contenu

91 cartes (4 de base, 20 communes, 38 peu communes, 27 rares, 2 anciennes), comme un personnage du jeu,
plus le jeton Mouton, 9 reliques et 3 potions. Textes en français et en anglais.

## Visuels

Doremy est un squelette Godot (50 os, maillages déformés), comme Momiji. Le dessin vient de `mod/art/doremy_ming.png`
(Ming-Image 0.2 Design, seed 59105, 768 × 1152, 12 étapes ; le PNG conserve le prompt et le graphe ComfyUI).

1. `uv run --with numpy --with opencv-python-headless --with pillow scripts/model_layers.py` découpe le dessin en calques
   `rig_*.png`, passe cheveux et yeux au bleu, peint les zones cachées, les expressions, le coussin et le croissant de lune.
2. `uv run --with numpy --with pillow scripts/model_rig.py` écrit `doremy_rig.tscn` et les scènes de combat, du marchand et du
   feu de camp : 28 animations en poses clés (`ANIMS`) ; bonnet, cape, queue, cheveux et jupe sont simulés (`CHAINS`).

Relancer ensuite `bash scripts/build.sh`. Les contours et pivots correspondent à ce dessin précis.

La planche `mod/art/doremy_sheet.png` (Touhou Hyouibana, © Twilight Frontier / ZUN, extraite par Random Talking Bush
pour The Spriters Resource) fournit les effets de combat (`scripts/vfx.py`), dont le bélier et la chimère.
`scripts/sprites.py` produit les images d'interface.

L'écran de sélection utilise `mod/art/select_background.png` et
`mod/art/select_button.png`, les mains du multijoueur `hand_*.png` et l'icône `character_icon.png`. Vérifier les droits avant toute publication du mod.

Les 92 cartes sont illustrées par `python3 scripts/card_art.py` : 37 images fournies (`images/`, recadrées selon la table
du script) et 55 générées (`mod/art/cards/generated/`, descriptions dans `mod/art/cards/prompts.json`). Les images fournies
appartiennent à leurs artistes, dont plusieurs signent : demander leur accord avant toute publication.

Les icônes des 26 pouvoirs, 9 reliques et 3 potions sont générées : `python3 scripts/icons.py` les découpe dans les
planches de `mod/art/icons/`.

Rien n'est emprunté à un autre personnage : `python3 scripts/night.py` crée le compteur d'énergie étoilé, les icônes
d'énergie, la traînée des cartes et la transition ; `scripts/sounds.py` mixe les sons depuis la banque Sonniss GDC
(`../scripts/sfx.py` : numpy, scipy et ffmpeg requis, `SONNISS_DIR` pour l'emplacement de la banque).

Les effets de combat viennent tous de la planche : `python3 scripts/vfx.py` la découpe en bandes, `DreamVfx.cs` les anime
et `CardEffects.cs` donne à chaque carte sa pose et son effet. Ils suivent la vitesse du jeu et disparaissent en mode instantané.

## Commandes

```sh
python3 scripts/sprites.py # régénère les sprites (Pillow requis)
python3 scripts/card_art.py # régénère les illustrations de cartes (Pillow requis)
python3 scripts/icons.py   # redécoupe les icônes (Pillow requis)
python3 scripts/night.py   # régénère compteur, traînée et transition (Pillow requis)
python3 scripts/sounds.py  # régénère les sons
python3 scripts/vfx.py     # redécoupe les effets de combat (Pillow requis)
bash scripts/build.sh      # vérifie les textes, compile, assemble build/Doremi
bash scripts/install.sh    # compile et installe dans le dossier mods/ du jeu (jeu fermé)
bash scripts/uninstall.sh
bash scripts/test_game.sh  # tests dans une copie isolée du jeu
SHOTS=1 bash scripts/test_game.sh effects visuals   # avec captures d'écran
```

Les chemins se règlent dans `scripts/common.sh`, ou par `STS2_DIR`, `BASELIB_DIR` et `TOOLS_DIR`.

`reference/` contient des sources décompilées pour consultation locale : ne jamais les publier (ignoré par git).
