using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Core;
using KoishiKomeiji.Relics;

namespace KoishiKomeiji;

public sealed class Koishi : CharacterModel, IVisualFallback
{
    /// <summary>Until she has her own: the combat sprite, the energy counter and the sounds are borrowed.</summary>
    public string FallbackVisualEntry => "IRONCLAD";

    public override CharacterGender Gender => CharacterGender.Feminine;

    protected override CharacterModel? UnlocksAfterRunAs => null;

    public override Color NameColor => new("8fd18a");

    public override int StartingHp => 70;

    public override int StartingGold => 99;

    public override CardPoolModel CardPool => ModelDb.CardPool<KoishiCardPool>();

    public override PotionPoolModel PotionPool => ModelDb.PotionPool<KoishiPotionPool>();

    public override RelicPoolModel RelicPool => ModelDb.RelicPool<KoishiRelicPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeKoishi>(), ModelDb.Card<StrikeKoishi>(), ModelDb.Card<StrikeKoishi>(), ModelDb.Card<StrikeKoishi>(),
        ModelDb.Card<DefendKoishi>(), ModelDb.Card<DefendKoishi>(), ModelDb.Card<DefendKoishi>(),
        ModelDb.Card<KoishiImpulse>(), ModelDb.Card<KoishiImpulse>(),
        ModelDb.Card<KoishiWandering>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<KoishiClosedThirdEye>()];

    public override float AttackAnimDelay => 0.25f;

    public override float CastAnimDelay => 0.3f;

    public override Color EnergyLabelOutlineColor => new("1f4a2c");

    public override Color DialogueColor => new("1f4a2c");

    public override VfxColor SpeechBubbleColor => VfxColor.Green;

    public override Color MapDrawingColor => new("3f7d4a");

    public override Color RemoteTargetingLineColor => new("8FD18AFF");

    public override Color RemoteTargetingLineOutline => new("1F4A2CFF");

    public override List<string> GetArchitectAttackVfx() =>
        ["vfx/vfx_attack_blunt", "vfx/vfx_heavy_blunt", "vfx/vfx_attack_slash", "vfx/vfx_bloody_impact", "vfx/vfx_rock_shatter"];
}
