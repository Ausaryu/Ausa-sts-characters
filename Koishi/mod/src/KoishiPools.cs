using Godot;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Unlocks;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Relics;

namespace KoishiKomeiji;

public sealed class KoishiCardPool : CardPoolModel
{
    public const string PoolName = "koishi";

    public override string Title => PoolName;

    public override string EnergyColorName => PoolName;

    public override string CardFrameMaterialPath => "card_frame_koishi";

    public override Color DeckEntryCardColor => new("4f9a5c");

    public override Color EnergyOutlineColor => new("1f4a2c");

    public override bool IsColorless => false;

    protected override CardModel[] GenerateAllCards() =>
    [
        ModelDb.Card<StrikeKoishi>(),
        ModelDb.Card<DefendKoishi>(),
        ModelDb.Card<KoishiImpulse>(),
        ModelDb.Card<KoishiWandering>(),

        ModelDb.Card<KoishiStrayThorn>(),
        ModelDb.Card<KoishiPebbles>(),
        ModelDb.Card<KoishiAbsentSwing>(),
        ModelDb.Card<KoishiRightBehindYou>(),
        ModelDb.Card<KoishiUnknownCaller>(),
        ModelDb.Card<KoishiHatToss>(),
        ModelDb.Card<KoishiDriftingPetal>(),
        ModelDb.Card<KoishiIdleGesture>(),
        ModelDb.Card<KoishiDriftingBlow>(),
        ModelDb.Card<KoishiBrambleLash>(),
        ModelDb.Card<KoishiSkippingStone>(),
        ModelDb.Card<KoishiMindElsewhere>(),
        ModelDb.Card<KoishiSmoothPebble>(),
        ModelDb.Card<KoishiSoftSteps>(),
        ModelDb.Card<KoishiOnAWhim>(),
        ModelDb.Card<KoishiStroll>(),
        ModelDb.Card<KoishiThreeTwirls>(),
        ModelDb.Card<KoishiClearOut>(),
        ModelDb.Card<KoishiCarefree>(),
        ModelDb.Card<KoishiHatPulledLow>(),

        ModelDb.Card<KoishiSubterraneanRose>(),
        ModelDb.Card<KoishiReleaseOfTheId>(),
        ModelDb.Card<KoishiYoukaiPolygraph>(),
        ModelDb.Card<KoishiRorschach>(),
        ModelDb.Card<KoishiClimbingBramble>(),
        ModelDb.Card<KoishiBramblyRoseGarden>(),
        ModelDb.Card<KoishiCursedRing>(),
        ModelDb.Card<KoishiSpontaneousStrike>(),
        ModelDb.Card<KoishiRoseCapriccio>(),
        ModelDb.Card<KoishiStarAndHeart>(),
        ModelDb.Card<KoishiDanmakuParanoia>(),
        ModelDb.Card<KoishiSelflessLove>(),
        ModelDb.Card<KoishiHomingPebble>(),
        ModelDb.Card<KoishiSuperEgo>(),
        ModelDb.Card<KoishiMindEcho>(),
        ModelDb.Card<KoishiClosedEye>(),
        ModelDb.Card<KoishiHyperPerception>(),
        ModelDb.Card<KoishiTidyThoughts>(),
        ModelDb.Card<KoishiDigDeep>(),
        ModelDb.Card<KoishiRecollection>(),
        ModelDb.Card<KoishiDoNothing>(),
        ModelDb.Card<KoishiLetItFlow>(),
        ModelDb.Card<KoishiBedOfRoses>(),
        ModelDb.Card<KoishiHandfulOfPebbles>(),
        ModelDb.Card<KoishiEyesShut>(),
        ModelDb.Card<KoishiForgottenPresence>(),
        ModelDb.Card<KoishiConferenceCall>(),
        ModelDb.Card<KoishiImCallingYou>(),
        ModelDb.Card<KoishiSelectiveAmnesia>(),
        ModelDb.Card<KoishiEmptyMind>(),
        ModelDb.Card<KoishiEarthSpiritsPalace>(),
        ModelDb.Card<KoishiSecretGarden>(),
        ModelDb.Card<KoishiButterflyMind>(),
        ModelDb.Card<KoishiTrainOfThought>(),
        ModelDb.Card<KoishiEmbersOfLove>(),
        ModelDb.Card<KoishiNonchalance>(),
        ModelDb.Card<KoishiOutOfSight>(),
        ModelDb.Card<KoishiMaryCalls>(),
    ];

    // Provisional, until Koishi has rare cards: what only offers rare cards, such as Arcane Scroll, throws without any.
    protected override IEnumerable<CardModel> FilterThroughEpochs(UnlockState unlockState, IEnumerable<CardModel> cards) =>
        cards.Concat(ModelDb.CardPool<IroncladCardPool>().GetUnlockedCards(unlockState, CardMultiplayerConstraint.None)
            .Where(card => card.Rarity != CardRarity.Basic));
}

public sealed class KoishiRelicPool : RelicPoolModel
{
    public override string EnergyColorName => KoishiCardPool.PoolName;

    public override Color LabOutlineColor => new("8fd18a");

    protected override IEnumerable<RelicModel> GenerateAllRelics() => [ModelDb.Relic<KoishiClosedThirdEye>()];
}

public sealed class KoishiPotionPool : PotionPoolModel
{
    public override string EnergyColorName => KoishiCardPool.PoolName;

    public override Color LabOutlineColor => new("8fd18a");

    protected override IEnumerable<PotionModel> GenerateAllPotions() => [];
}
