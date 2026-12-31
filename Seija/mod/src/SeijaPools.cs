using Godot;
using SeijaKijin.Cards;
using SeijaKijin.Potions;
using SeijaKijin.Relics;

namespace SeijaKijin;

public sealed class SeijaCardPool : CardPoolModel
{
    public const string PoolName = "seija";

    public override string Title => PoolName;

    public override string EnergyColorName => PoolName;

    public override string CardFrameMaterialPath => "card_frame_seija";

    public override Color DeckEntryCardColor => new("a83242");

    public override Color EnergyOutlineColor => new("4a1220");

    public override bool IsColorless => false;

    // Every card class of the assembly, by rarity then name: the order must be the same on every computer.
    protected override CardModel[] GenerateAllCards() =>
        typeof(SeijaCard).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(SeijaCard)) && !type.IsAbstract)
            .Select(type => ModelDb.GetById<CardModel>(ModelDb.GetId(type)))
            .OrderBy(card => card.Rarity)
            .ThenBy(card => card.Id.Entry, StringComparer.Ordinal)
            .ToArray();
}

public sealed class SeijaRelicPool : RelicPoolModel
{
    public override string EnergyColorName => SeijaCardPool.PoolName;

    public override Color LabOutlineColor => new("d9534a");

    protected override IEnumerable<RelicModel> GenerateAllRelics() =>
    [
        ModelDb.Relic<SeijaCrackedMirror>(),
        ModelDb.Relic<SeijaUpsideDownSandals>(),
        ModelDb.Relic<SeijaMalletReplica>(),
        ModelDb.Relic<SeijaWantedPoster>(),
        ModelDb.Relic<SeijaPaperCrown>(),
        ModelDb.Relic<SeijaStolenDrum>(),
        ModelDb.Relic<SeijaTwoSidedSeal>(),
        ModelDb.Relic<SeijaFalseBottom>(),
    ];
}

public sealed class SeijaPotionPool : PotionPoolModel
{
    public override string EnergyColorName => SeijaCardPool.PoolName;

    public override Color LabOutlineColor => new("d9534a");

    protected override IEnumerable<PotionModel> GenerateAllPotions() => 
        [ModelDb.Potion<SeijaUpsideDownBottle>(), ModelDb.Potion<SeijaDuplicitySerum>(), ModelDb.Potion<SeijaInversionElixir>()];
}
