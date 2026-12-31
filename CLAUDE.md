# Ausa STS characters

- Un dossier par personnage, chacun avec son `CLAUDE.md`, son `CHANGELOG.md` détaillé et sa version (`docs/versionnage.md`).
- Le `CHANGELOG.md` racine ne reçoit qu'une ligne par personnage ajouté (`- AAAA-MM-JJ: added <nom>`), en anglais,
  la plus récente en haut. Les mises à jour d'un personnage vont uniquement dans son propre changelog.
- Tags préfixés par le personnage : `doremi-vX.Y.Z`, `momiji-vX.Y.Z`.
- Après la release GitHub d'un personnage : `bash scripts/latest.sh` refait la release `latest`, qui réunit le dernier zip de chacun.
- Pour créer ou refaire les illustrations des cartes d’un personnage, lire [le guide commun](docs/illustrations-cartes.md). Générer chaque guide avec ImageGen dans ChatGPT, puis appliquer le LoRA STS en mode guidé et vérifier les couleurs avant export.
