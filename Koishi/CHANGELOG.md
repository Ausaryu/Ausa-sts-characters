# Koishi changelog

Rules: `docs/versionnage.md` (in French). Version numbers follow semantic versioning. Entries describe what the
player sees.

## [0.5.3] (2027-01-02)
### Changed
- The mod's id is now `KoishiKomeiji`, so that it can be installed next to the Workshop's Komeiji Koishi, whose id is
  `Koishi`. Delete the old folder `mods/Koishi` before installing this version.

## [0.5.2] (2027-01-02)
### Changed
- Selective Amnesia now Exhausts. It could empty the deck for free and set up endless turns.

## [0.5.1] (2027-01-02)
### Added
- New character: Koishi Komeiji (Touhou Project), with 91 cards, 9 relics and 3 potions, in English and French.
- Her Unconscious cards cannot be played by hand. At the end of the turn they play themselves from left to right, paid with
  Instinct: 1, plus 1 for each energy left. The order of the hand matters, and some cards change it.
- The Instinct to come shows above the energy, and the cards that would play themselves glow in gold.
- Animated model in combat and at the merchant, rest site, energy counter and card trail of her own. Her sounds are
  the Ironclad's for now.
- She does not need BaseLib.
