# Doremi changelog

Rules: `docs/versionnage.md` (in French). Version numbers follow semantic versioning. Entries describe what the
player sees.

## [0.4.2] — 2026-12-28
### Changed
- Bridge of Dreams: upgrading it now lowers its cost to 0 instead of drawing 1 more card (still 2 cards).

## [0.4.1] — 2026-12-27
### Changed
- Every card has new art, repainted in the style of Slay the Spire 2.
### Fixed
- Multiplayer: winning a fight with a card that goes to the Dreamscape (Recurring Dream, Butterfly Needle, or any card under Dream World)
  could disconnect a player with a state divergence. The winning card now stays out of the Dreamscape for everyone.

## [0.4.0] — 2026-12-25
### Added
- New rare power, Sound Sleep (3 energy, 2 upgraded): Attacks no longer wake up enemies. A Dozing enemy takes double
  damage from every Attack until it wakes up at the end of its turn.
- New death animation: Doremy drops her book, sinks to her knees, then fades back into the world of dreams as glowing
  dream dust, from her feet up, before she reaches the ground. Only her nightcap and her book are left lying on the floor.
  If she is revived, the dust gathers back into her under her nightcap and the book floats back to her hand.
### Changed
- Dreamweaver does something new: cards you Devour go to your discard pile instead of being Exhausted (upgrade: Innate).
- Sheep never Awaken any more. They stay in the Dreamscape until you Devour them, so they no longer hold back the
  cards you Dream. Nightcap's Sheep now wait there from turn 1, ready for Baku Bite.
- Tiptoe: 7 damage, twice if the enemy is Dozing, still without waking it.
- Wake-Up Call: sets off the enemy's Night Terror, then wakes it, which sets it off again; then draw 2.
- Creeping Bullet: each hit also applies 1 Drowsy to the enemy it hits.
- Golden Fleece also deals its damage when you Devour a Sheep.
- Hundred Sheep: X Sheep into your hand and X into the Dreamscape, instead of 2X into the Dreamscape.
- Lullaby applies 6 Drowsy instead of 5.
- Cheaper rare powers: Dream Form and Dream Self cost 2 instead of 3, Lucid Dream and Heavy Eyelids 1 instead of 2.
- Overall, Doremy is slightly weaker than before and now as strong as the strongest original characters.

## [0.3.1] — 2026-12-24
### Changed
- Doremy's sounds are remade to blend in with the game's own characters: each one is now a single short gesture, with no melody
  (soft pillow hits, a breath of dream wind, and only a hint of music box).
### Fixed
- Her sounds were much louder than the rest of the game. They now have the same loudness as the original characters' and
  follow the effects volume slider the same way.

## [0.3.0] — 2026-12-24
### Added
- Dreamscape button on the left, above your energy: it shows how many cards are in the Dreamscape. Click it to see them all,
  in the order they will Awaken.
### Changed
- Enemies now start Dozing at 10 Drowsy in multiplayer too. It no longer goes up with the number of players.

## [0.2.0] — 2026-12-24
### Changed
- Doremy wears a long pink skirt with purple and white pompoms and a flowing cape in combat, at the merchant and at rest sites.
- All her animations are new. She is now a fully rigged character: her nightcap, cape, tail, hair and skirt follow her
  movements, her face changes expression, and she keeps the same size in every pose.
- She floats and nods off between turns, starts fights asleep in a dream bubble, naps on a cushion, and falls to her knees when defeated.
- Ram Charge and Ultramarine Lunatic: Doremy herself rides the ram and the crescent moon.

## [0.1.2] — 2026-12-24
### Changed
- All of Doremy's sounds are new, mixed in stereo from real recordings: soft pillow hits, music box, harp, dream winds and a
  deep nightmare rumble. They replace the synthetic beeps and sit closer to the game's own characters.
- Her attack and cast sounds now have four variations each, picked at random.

## [0.1.1] — 2026-12-24
### Fixed
- Doremy Sweet: fights got stuck on the first turn (no cards drawn, no End Turn button) when another mod, such as
  Newcomer, replaced the list of card piles. The Dreamscape is now put back when it is missing.

## [0.1.0] — 2026-12-24
### Added
- New character: Doremy Sweet (Touhou Project), with her own cards, relics, potions, powers and animations. Her
  mechanics: the Dreamscape pile, Devour, Sheep, Drowsy and Night Terror.
### Changed
- Strong balance pass: 75 HP instead of 72, Nightcap gives 3 Sheep instead of 2, Sheep give 4 Block instead of 3, and
  most Common and many Uncommon cards have higher numbers.
