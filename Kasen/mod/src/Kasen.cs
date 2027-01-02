using Godot;
using KasenIbaraki.Cards;
using KasenIbaraki.Core;
using KasenIbaraki.Relics;
using KasenIbaraki.Visuals;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace KasenIbaraki;

public sealed class Kasen : CharacterModel, IVisualFallback
{
    /// <summary>Until she has her own: the energy counter and the sounds are borrowed.</summary>
    public string FallbackVisualEntry => "IRONCLAD";

    public override CharacterGender Gender => CharacterGender.Feminine;

    protected override CharacterModel? UnlocksAfterRunAs => null;

    public override Color NameColor => new("e58fa5");

    public override int StartingHp => 74;

    public override int StartingGold => 99;

    public override CardPoolModel CardPool => ModelDb.CardPool<KasenCardPool>();

    public override PotionPoolModel PotionPool => ModelDb.PotionPool<KasenPotionPool>();

    public override RelicPoolModel RelicPool => ModelDb.RelicPool<KasenRelicPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeKasen>(), ModelDb.Card<StrikeKasen>(), ModelDb.Card<StrikeKasen>(), ModelDb.Card<StrikeKasen>(),
        ModelDb.Card<DefendKasen>(), ModelDb.Card<DefendKasen>(), ModelDb.Card<DefendKasen>(), ModelDb.Card<DefendKasen>(),
        ModelDb.Card<KasenArmLaunch>(), ModelDb.Card<KasenWhistle>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<KasenHermitFlute>()];

    protected override IEnumerable<string> ExtraAssetPaths => FightView.AssetPaths;

    public override float AttackAnimDelay => 0.25f;

    public override float CastAnimDelay => 0.3f;

    public override Color EnergyLabelOutlineColor => new("4a1a2c");

    public override Color DialogueColor => new("4a1a2c");

    public override VfxColor SpeechBubbleColor => VfxColor.Green;

    public override Color MapDrawingColor => new("b0566f");

    public override Color RemoteTargetingLineColor => new("E58FA5FF");

    public override Color RemoteTargetingLineOutline => new("4A1A2CFF");

    public override List<string> GetArchitectAttackVfx() =>
        ["vfx/vfx_attack_blunt", "vfx/vfx_heavy_blunt", "vfx/vfx_attack_slash", "vfx/vfx_bloody_impact", "vfx/vfx_rock_shatter"];
}
