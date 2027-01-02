using Godot;
using KasenIbaraki.Cards;
using KasenIbaraki.Potions;
using KasenIbaraki.Relics;

namespace KasenIbaraki;

public sealed class KasenCardPool : CardPoolModel
{
    public const string PoolName = "kasen";

    public override string Title => PoolName;

    public override string EnergyColorName => PoolName;

    public override string CardFrameMaterialPath => "card_frame_kasen";

    public override Color DeckEntryCardColor => new("c76a84");

    public override Color EnergyOutlineColor => new("4a1a2c");

    public override bool IsColorless => false;

    // Every card class of the assembly, by rarity then name: the order must be the same on every computer.
    protected override CardModel[] GenerateAllCards() =>
        typeof(KasenCard).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(KasenCard)) && !type.IsAbstract && !type.IsSubclassOf(typeof(AnimalChoice)))
            .Select(type => ModelDb.GetById<CardModel>(ModelDb.GetId(type)))
            .OrderBy(card => card.Rarity)
            .ThenBy(card => card.Id.Entry, StringComparer.Ordinal)
            .ToArray();
}

public sealed class KasenRelicPool : RelicPoolModel
{
    public override string EnergyColorName => KasenCardPool.PoolName;

    public override Color LabOutlineColor => new("e58fa5");

    protected override IEnumerable<RelicModel> GenerateAllRelics() =>
    [
        ModelDb.Relic<KasenHermitFlute>(),
        ModelDb.Relic<KasenRiceBall>(),
        ModelDb.Relic<KasenSpareBandage>(),
        ModelDb.Relic<KasenStrawBell>(),
        ModelDb.Relic<KasenTrainingWeights>(),
        ModelDb.Relic<KasenMeasuringBox>(),
        ModelDb.Relic<KasenShedScale>(),
        ModelDb.Relic<KasenSweetsBag>(),
    ];
}

public sealed class KasenPotionPool : PotionPoolModel
{
    public override string EnergyColorName => KasenCardPool.PoolName;

    public override Color LabOutlineColor => new("e58fa5");

    protected override IEnumerable<PotionModel> GenerateAllPotions() =>
        [ModelDb.Potion<KasenBeastTonic>(), ModelDb.Potion<KasenGrippingBalm>(), ModelDb.Potion<KasenHundredRemedies>()];
}
