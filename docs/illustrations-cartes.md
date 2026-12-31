# Illustrations de cartes pour un nouveau personnage

**ImageGen dans ChatGPT → Qwen Image 2.1 guidé par l’image avec le LoRA STS → correction des couleurs → exports.** Garder chaque étape séparément pour pouvoir reprendre une carte sans refaire tout le lot.

Ce guide reprend les essais de Seija. Les réglages de génération ont été testés. La passe couleur décrit la méthode retenue pour la suite, encore à valider sur le jeu complet.

## 1. Répartir les sujets avant de générer

Pour chaque identifiant de carte, noter l’effet à faire comprendre, le sujet, le mouvement et la couleur de fond. Regarder la liste entière pour repérer les scènes qui risquent de se confondre.

- Viser environ deux tiers de cartes sans le héros. Sur Seija, la répartition prévue était de 63 sur 91. Un objet, un geste, un effet ou un paysage suffit souvent.
- Réserver le personnage aux cartes où sa pose ou son expression raconte l’effet. Fixer ses signes distinctifs dans une fiche de référence. Pour Seija, vérifier notamment les deux petites cornes et les mèches rouge et blanche.
- Tester d’abord un petit lot varié, par exemple une aiguille en diagonale, un tissu en mouvement, un château renversé et une expression du personnage. Vérifier la lisibilité à 250 × 190 avant de généraliser.

## 2. Composer chaque guide dans ChatGPT avec ImageGen

Générer une illustration originale par carte. Sauvegarder le PNG dans `references/<id>.png` avec le prompt associé. Exemple à adapter pour une carte sans personnage, en remplaçant le sujet et la palette à chaque fois.

> Paint one original landscape 4:3 full-bleed illustration for a Slay the Spire 2 fan deck. Art only, no card frame, UI, text, logo or signature. Readable at 250 × 190. Keep the key action in the middle 70% with room for cropped corners. One oversized silhouette, one strong gesture, tapered ink contours, broad opaque gouache shapes, two or three decisive shadow values, sharp rim highlights, quiet background. A tilted brass hourglass with golden sand streaming upwards into the upper bulb. Midnight teal background. No people, faces or hands.

Pour une carte avec personnage, remplacer l’exclusion finale par sa description et la pose voulue. Si le sujet ou le cadrage est mauvais, refaire le guide. Le LoRA a tendance à conserver la composition, y compris un personnage indésirable.

## 3. Appliquer le style STS dans ComfyUI

Partir du [workflow API du sablier](sablier.api.json). Il contient les noms exacts des modèles et les paramètres de tuilage. Pour chaque carte, conserver une copie du JSON dans `workflows/<id>.json`.

1. Copier le guide dans `ComfyUI/input/<lot>/<id>.png`. Renseigner le chemin relatif `<lot>/<id>.png` dans le nœud 11.
2. Adapter le prompt court du nœud 5 en gardant le début `sts card art, slay the spire 2 style.`. Décrire le même sujet que le guide. Changer la graine du nœud 8 et le préfixe de sortie du nœud 10 pour isoler chaque carte et chaque version.
3. Vérifier la chaîne `LoadImage → ImageScale → VAEEncodeTiled → KSampler`. Si le guide manque, laisser la carte en attente. Un latent vide relancerait une génération texte seul.
4. Conserver le PNG original de ComfyUI dans `sources/<id>.png`. Vérifier dans ses métadonnées le guide chargé, le LoRA et le débruitage. Comparer les deux images côte à côte.

| Réglage | Point de départ |
|---|---|
| Modèle et LoRA | Qwen Image 2.1 et STS V1 |
| Résolution | 1024 × 768, recadrage centré |
| Échantillonnage | Euler, simple, 16 étapes, CFG 1 |
| Objet ou paysage | Force 1, débruitage 0,66 |
| Visage ou pose à préserver | Force 0,92, débruitage 0,53 à 0,59 |

## 4. Harmoniser les couleurs après le LoRA

Comparer une planche des rendus à des illustrations vanilla sans cadres, à la même taille. Comparer aussi les cartes d’un même personnage entre elles. Sur le PC de travail, les sources sont recensées dans `/run/media/ausa/Nvme/IA/lora_spire/sources.tsv`. Filtrer sur `kind=card`, séparer les deux jeux et exclure les variantes bêta.

Sur les 635 illustrations STS2 étudiées, la luminosité moyenne était proche de celle des 60 guides Seija (L* de 34,6 contre 35,3). Le bleu occupait environ 16 % de la surface contre 9 % chez Seija, et le vert et le turquoise 11 % contre 5 %. Ces mesures portent sur les guides avant LoRA et donnent des repères, sans imposer de quotas aux prochains personnages.

- Garder les couleurs propres au personnage. Si trop de cartes se ressemblent, varier d’abord les fonds et les effets secondaires avec du cyan, du bleu, du vert ou du jaune.
- Sur les cartes ternes, renforcer sélectivement la saturation et les hautes lumières. Garder des ombres profondes et vérifier que les détails clairs restent visibles. Éviter d’éclaircir ou de refroidir tout le paquet uniformément.
- Comparer avant et après à taille de jeu. Enregistrer les versions retenues dans `couleurs/<id>.png` et noter les ajustements. Conserver le rendu LoRA tel quel quand il fonctionne déjà.

## 5. Exporter et contrôler

Depuis la version retenue, recadrer au centre sans étirer et produire les PNG `card_art/<id>.png` en 1000 × 760 et `card_art_small/<id>.png` en 250 × 190. Vérifier que les deux dossiers couvrent les mêmes identifiants que le personnage. Relire la planche en miniature pour repérer doublons, silhouettes ambiguës, visages déformés et séries de fonds trop proches avant intégration au mod.
