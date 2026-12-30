using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using SeijaKijin.Cards;
using SeijaKijin.Core;
using SeijaKijin.Relics;

namespace SeijaKijin;

public sealed class Seija : CharacterModel, IVisualFallback
{
    /// <summary>Until she has her own: the model, the animations, the energy counter and the sounds are borrowed.</summary>
    public string FallbackVisualEntry => "IRONCLAD";

    public override CharacterGender Gender => CharacterGender.Feminine;

    protected override CharacterModel? UnlocksAfterRunAs => null;

    public override Color NameColor => new("d9534a");

    public override int StartingHp => 72;

    public override int StartingGold => 99;

    public override CardPoolModel CardPool => ModelDb.CardPool<SeijaCardPool>();

    public override PotionPoolModel PotionPool => ModelDb.PotionPool<SeijaPotionPool>();

    public override RelicPoolModel RelicPool => ModelDb.RelicPool<SeijaRelicPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeSeija>(), ModelDb.Card<StrikeSeija>(), ModelDb.Card<StrikeSeija>(),
        ModelDb.Card<DefendSeija>(), ModelDb.Card<DefendSeija>(), ModelDb.Card<DefendSeija>(),
        ModelDb.Card<SeijaReverseNeedle>(), ModelDb.Card<SeijaReverseNeedle>(),
        ModelDb.Card<SeijaElusiveCloth>(), ModelDb.Card<SeijaElusiveCloth>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<SeijaCrackedMirror>()];

    public override float AttackAnimDelay => 0.15f;

    public override float CastAnimDelay => 0.25f;

    public override Color EnergyLabelOutlineColor => new("4a1220");

    public override Color DialogueColor => new("4a1220");

    public override VfxColor SpeechBubbleColor => VfxColor.Blue;

    public override Color MapDrawingColor => new("8e2430");

    public override Color RemoteTargetingLineColor => new("D9534AFF");

    public override Color RemoteTargetingLineOutline => new("4A1220FF");

    public override List<string> GetArchitectAttackVfx() =>
        ["vfx/vfx_attack_blunt", "vfx/vfx_heavy_blunt", "vfx/vfx_attack_slash", "vfx/vfx_bloody_impact", "vfx/vfx_rock_shatter"];
}
