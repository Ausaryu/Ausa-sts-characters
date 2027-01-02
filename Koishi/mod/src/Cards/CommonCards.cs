using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Cards;

public sealed class KoishiStrayThorn() : UnconsciousCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7), ExtraVar(4)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, LeftWasPlayed ? Extra.IntValue : 0);

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        Extra.UpgradeValueBy(2);
    }
}

public sealed class KoishiPebbles() : UnconsciousCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(3), ExtraVar(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Extra.IntValue * Instinct.PlayedBefore(cardPlay));

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);

    /// <summary>Creates copies with Exhaust, for the effects which give some.</summary>
    public static async Task AddToHand(Player player, int count, bool upgraded)
    {
        List<CardModel> pebbles = [];
        for (int i = 0; i < count; i++)
        {
            CardModel pebble = player.Creature.CombatState!.CreateCard<KoishiPebbles>(player);
            if (upgraded)
            {
                CardCmd.Upgrade(pebble);
            }

            pebble.AddKeyword(CardKeyword.Exhaust);
            pebbles.Add(pebble);
        }

        await CardPileCmd.AddGeneratedCardsToCombat(pebbles, PileType.Hand, player);
    }
}

public sealed class KoishiAbsentSwing() : UnconsciousCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class KoishiRightBehindYou() : UnconsciousCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, hits: Instinct.CurrentSequence(Owner)?.Rightmost == this ? 2 : 1);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class KoishiUnknownCaller() : UnconsciousCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7), new PowerVar<WeakPower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await PowerCmd.Apply<WeakPower>(choiceContext, cardPlay.Target!, DynamicVars.Weak.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Weak.UpgradeValueBy(1);
    }
}

public sealed class KoishiHatToss() : KoishiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        if (await HandOrder.Choose(choiceContext, Owner, SelectionScreenPrompt) is { } card)
        {
            await HandOrder.MoveToFarLeft(card);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class KoishiDriftingPetal() : KoishiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        if (Instinct.RandomInDrawPile(Owner) is { } card)
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class KoishiIdleGesture() : KoishiCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await Draw(choiceContext, 1);
        await Discard(choiceContext, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class KoishiDriftingBlow() : UnconsciousCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4), ExtraVar(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Extra.IntValue * Instinct.UnspentEnergy(Owner));

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        Extra.UpgradeValueBy(1);
    }
}

public sealed class KoishiBrambleLash() : KoishiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(5), ExtraVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, Extra.IntValue * PileType.Hand.GetPile(Owner).Cards.Count(Instinct.IsUnconscious));

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1);
        Extra.UpgradeValueBy(1);
    }
}

public sealed class KoishiSkippingStone() : UnconsciousCard(0, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(3)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class KoishiMindElsewhere() : UnconsciousCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6), ExtraVar(4)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        GainBlock(cardPlay, LeftWasPlayed ? Extra.IntValue : 0);

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        Extra.UpgradeValueBy(2);
    }
}

public sealed class KoishiSmoothPebble() : UnconsciousCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(3), ExtraVar(1)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        GainBlock(cardPlay, Extra.IntValue * Instinct.PlayedBefore(cardPlay));

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

public sealed class KoishiSoftSteps() : UnconsciousCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class KoishiOnAWhim() : KoishiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private DynamicVar Moves => DynamicVars[nameof(Moves)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1), new DynamicVar(nameof(Moves), 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Draw(choiceContext, DynamicVars.Cards.IntValue);
        await HandOrder.ChooseToFarLeft(choiceContext, Owner, SelectionScreenPrompt, Moves.IntValue);
    }

    protected override void OnUpgrade() => Moves.UpgradeValueBy(1);
}

public sealed class KoishiStroll() : KoishiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await Draw(choiceContext, 2);
        await Discard(choiceContext, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class KoishiThreeTwirls() : KoishiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Discard(choiceContext, 2);
        await Draw(choiceContext, DynamicVars.Cards.IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class KoishiClearOut() : KoishiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardSelectorPrefs prefs = new(SelectionScreenPrompt, 0, DynamicVars.Cards.IntValue);
        List<CardModel> cards =
            (await CardSelectCmd.FromHandForDiscard(choiceContext, Owner, prefs, card => !Instinct.IsUnconscious(card), this)).ToList();
        await CardCmd.DiscardAndDraw(choiceContext, cards, cards.Count);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class KoishiCarefree() : UnconsciousCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4), ExtraVar(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        GainBlock(cardPlay, Extra.IntValue * Instinct.UnspentEnergy(Owner));

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        Extra.UpgradeValueBy(1);
    }
}

public sealed class KoishiHatPulledLow() : KoishiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (await HandOrder.Choose(choiceContext, Owner, SelectionScreenPrompt) is { } card)
        {
            await HandOrder.MoveToFarRight(card);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
