using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Factories;
using KoishiKomeiji.Cards;
using KoishiKomeiji.Powers;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Potions;

/// <summary>A potion for its owner only: another character has no Instinct.</summary>
public abstract class KoishiPotion : PotionModel
{
    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;
}

public sealed class KoishiRoseWater : KoishiPotion
{
    private const string InstinctKey = "Instinct";

    public override PotionRarity Rarity => PotionRarity.Common;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(InstinctKey, 3)];

    protected override Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        Instinct.Gain(Owner, DynamicVars[InstinctKey].IntValue);
        return Task.CompletedTask;
    }
}

public sealed class KoishiOblivionDrops : KoishiPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;

    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        // From the pool of Koishi, whoever drinks it: no other pool has such cards.
        IEnumerable<CardModel> pool = ModelDb.CardPool<KoishiCardPool>()
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(card => card is UnconsciousCard);
        List<CardModel> cards = CardFactory
            .GetDistinctForCombat(Owner, pool, DynamicVars.Cards.IntValue, Owner.RunState.Rng.CombatCardGeneration)
            .ToList();
        if (await CardSelectCmd.FromChooseACardScreen(choiceContext, cards, Owner, canSkip: true) is UnconsciousCard chosen)
        {
            chosen.MakeFreeThisTurn();
            await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, Owner);
        }
    }
}

public sealed class KoishiIdElixir : KoishiPotion
{
    private const string PlaysKey = "Plays";

    public override PotionRarity Rarity => PotionRarity.Rare;

    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Instinct.Unconscious)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar(PlaysKey, 2)];

    protected override Task OnUse(PlayerChoiceContext choiceContext, Creature? target) =>
        PowerCmd.Apply<KoishiIdElixirPower>(
            choiceContext, Owner.Creature, DynamicVars[PlaysKey].BaseValue, Owner.Creature, null);
}
