# Momiji changelog

Rules: `docs/versionnage.md` (in French). Version numbers follow semantic versioning. Entries describe what the
player sees.

## [0.2.1] — 2026-12-27
### Changed
- Every card has new art, repainted in the style of Slay the Spire 2.
- Cliff Dive costs 0 and Ambush costs 1 less for as long as they are Spotted, however they reach your hand, instead of
  only when drawn while Spotted.
### Fixed
- Weak no longer reduces Scent: its bonus damage is now added after every other damage modifier. Vulnerable no longer
  increases it either.

## [0.2.0] — 2026-12-25
### Changed
- Promotion is much faster: Pawn, Lance, Silver General, Copper General, Kirin and Drunk Elephant Promote on their
  first play; Phoenix needs 2 plays instead of 3. A Piece played again by Replay counts each play, and turns into its
  Promoted form only after its last one.
- Riposte now strikes back whenever an enemy hit is Blocked, even in part, not only when it is fully Blocked.
- Read the Board is now Uncommon and costs 1: the next Attack or Skill you play this turn is played twice. Upgraded, it is Retained.
  Its buff now has its own icon.
- Promotion Zone costs 1 instead of 2, and the Promoted Piece costs 0 this turn.
- General Assault Promotes every Piece in your hand, draw pile and discard pile.
- Grand Shogi offers Promoted Pieces, free to play this turn.
- Grandmaster: your Pieces, Promoted or not, have Replay 1.
- Retaliation: at the end of your turn, deal damage equal to your Riposte to ALL enemies.
- Shogi Treatise: at the start of each combat, Promote a random Piece in your draw pile.
- Tokin deals 8 damage and gives 3 Block instead of drawing a card. Crown Prince gives 14 Block and draws 2, without energy.
- Piece Drop now Exhausts.
- First Blood deals 7 damage, Shield Bash 7 damage and 5 Riposte, Honed Blade starts at 3, Hunting Instinct at 4,
  Yagura Castle at 5, and Apex Predator costs 1 instead of 2.
- Overall, Momiji is noticeably stronger and now as strong as the strongest original characters.

## [0.1.2] — 2026-12-24
### Changed
- Momiji's sounds are remade to blend in with the game's own characters: each one is now a single short gesture, with no melody
  (one clean blade stroke, a short gust of wind, a single drum and timpani hit).
### Fixed
- Her sounds were much louder than the rest of the game. They now have the same loudness as the original characters' and
  follow the effects volume slider the same way.

## [0.1.1] — 2026-12-24
### Changed
- All of Momiji's sounds are new, mixed in stereo from real recordings: blades, timpani, gong, rustling leaves, shogi pieces
  and wolves. They replace the synthetic beeps and sit closer to the game's own characters.
- Her attack and cast sounds now have four variations each, picked at random.

## [0.1.0] — 2026-12-24
### Added
- New character: Momiji Inubashiri (Touhou Project), with her own cards, relics, potions and powers. Her mechanics:
  Scout, Scent, Riposte and shogi Pieces that Promote.
