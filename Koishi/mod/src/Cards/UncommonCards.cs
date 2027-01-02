using KoishiKomeiji.Powers;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Cards;

public sealed class KoishiSubterraneanRose() : UnconsciousCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(10), ExtraVar(10)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, LeftWasPlayed ? Extra.IntValue : 0);

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        Extra.UpgradeValueBy(3);
    }
}

public sealed class KoishiReleaseOfTheId() : UnconsciousCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private decimal _gainedDamage;

    private DynamicVar Increase => DynamicVars[nameof(Increase)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8), new DynamicVar(nameof(Increase), 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        DynamicVars.Damage.BaseValue += Increase.BaseValue;
        _gainedDamage += Increase.BaseValue;
    }

    protected override void AfterDowngraded()
    {
        base.AfterDowngraded();
        DynamicVars.Damage.BaseValue += _gainedDamage;
    }

    protected override void OnUpgrade() => Increase.UpgradeValueBy(2);
}

public sealed class KoishiYoukaiPolygraph() : UnconsciousCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7), Block(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        if (cardPlay.Target!.Monster!.IntendsToAttack)
        {
            await GainBlock(cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

public sealed class KoishiRorschach() : UnconsciousCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6), ExtraVar(6), Block(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardType? left = Instinct.CurrentSequence(Owner)?.LeftOf(this)?.Type;
        await Attack(choiceContext, cardPlay, left == CardType.Attack ? Extra.IntValue : 0);
        if (left == CardType.Skill)
        {
            await GainBlock(cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        Extra.UpgradeValueBy(2);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

public sealed class KoishiClimbingBramble() : UnconsciousCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, hits: Instinct.PlayedBefore(cardPlay) + 1);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class KoishiBramblyRoseGarden() : UnconsciousCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(11), new PowerVar<VulnerablePower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        if (Instinct.IsFirstOfTurn(cardPlay))
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext, CombatState!.HittableEnemies, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars.Vulnerable.UpgradeValueBy(1);
    }
}

public sealed class KoishiCursedRing() : UnconsciousCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6), new PowerVar<VulnerablePower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await PowerCmd.Apply<VulnerablePower>(
            choiceContext, cardPlay.Target!, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Vulnerable.UpgradeValueBy(1);
    }
}

public sealed class KoishiSpontaneousStrike() : KoishiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(10)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        bool free = card == this && PileType.Hand.GetPile(Owner).Cards.FirstOrDefault() == this;
        modifiedCost = free ? 0 : originalCost;
        return free;
    }

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class KoishiRoseCapriccio() : KoishiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(14), InstinctVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        GainInstinct();
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

public sealed class KoishiStarAndHeart() : KoishiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await Draw(choiceContext, 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class KoishiDanmakuParanoia() : UnconsciousCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private DynamicVar Hits => DynamicVars[nameof(Hits)];

    private DynamicVar HitsMore => DynamicVars[nameof(HitsMore)];

    private bool IsBetweenUnconscious =>
        Instinct.CurrentSequence(Owner) is { } sequence
        && sequence.LeftOf(this) is { } left && Instinct.IsUnconscious(left)
        && sequence.RightOf(this) is { } right && Instinct.IsUnconscious(right);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [Damage(3), new DynamicVar(nameof(Hits), 3), new DynamicVar(nameof(HitsMore), 5)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, hits: (IsBetweenUnconscious ? HitsMore : Hits).IntValue);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class KoishiSelflessLove() : UnconsciousCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(11), Block(9)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        if (Instinct.UnspentEnergy(Owner) >= 2)
        {
            await GainBlock(cardPlay);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars.Block.UpgradeValueBy(3);
    }
}

public sealed class KoishiHomingPebble() : UnconsciousCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        // A replay must not bring it back twice.
        if (!Owner.Creature.GetPowerInstances<KoishiHomingPebblePower>().Any(power => power.Card == this)
            && await PowerCmd.Apply<KoishiHomingPebblePower>(choiceContext, Owner.Creature, 1, Owner.Creature, this) is { } power)
        {
            power.Card = this;
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class KoishiSuperEgo() : UnconsciousCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool HoldsBackRightCard => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(13)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => GainBlock(cardPlay);

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

public sealed class KoishiMindEcho() : UnconsciousCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private CardModel? _echoed;

    public override bool GainsBlock => IsUpgraded;

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(0)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (IsUpgraded)
        {
            await GainBlock(cardPlay);
        }

        _echoed = Instinct.CurrentSequence(Owner)?.RightOf(this);
    }

    // Only when that card has its turn, right after this one: if it costs too much, the echo is lost.
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == _echoed
        && Instinct.IsUnconscious(card)
        && Instinct.CurrentSequence(Owner) is { } sequence
        && sequence.LeftOf(card) == this
        && sequence.LeftWasPlayed(card)
            ? playCount + 1
            : playCount;

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5);
}

public sealed class KoishiClosedEye() : UnconsciousCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5), new PowerVar<WeakPower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await PowerCmd.Apply<WeakPower>(choiceContext, CombatState!.HittableEnemies, DynamicVars.Weak.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class KoishiHyperPerception() : KoishiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [InstinctVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        GainInstinct();
        return Discard(choiceContext, 1);
    }

    protected override void OnUpgrade() => DynamicVars[InstinctKey].UpgradeValueBy(1);
}

public sealed class KoishiTidyThoughts() : KoishiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Draw(choiceContext, DynamicVars.Cards.IntValue);
        if (await HandOrder.Choose(choiceContext, Owner, SelectionScreenPrompt) is not { } first)
        {
            return;
        }

        await HandOrder.MoveToFarLeft(first);
        LocString prompt = new("cards", Id.Entry + ".secondSelectionScreenPrompt");
        if (await HandOrder.Choose(choiceContext, Owner, prompt, card => card != first) is { } second)
        {
            await HandOrder.MoveToFarRight(second);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class KoishiDigDeep() : KoishiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(4)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        IEnumerable<CardModel> drawn = await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.IntValue, Owner);
        await CardCmd.Discard(choiceContext, drawn.Where(card => card.Pile?.Type == PileType.Hand && !Instinct.IsUnconscious(card)));
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class KoishiRecollection() : KoishiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int count = Math.Min(DynamicVars.Cards.IntValue, CardPile.MaxCardsInHand - PileType.Hand.GetPile(Owner).Cards.Count);
        if (count > 0)
        {
            CardSelectorPrefs prefs = new(SelectionScreenPrompt, 0, count);
            await CardPileCmd.Add(
                await CardSelectCmd.FromCombatPile(choiceContext, PileType.Discard.GetPile(Owner), Owner, prefs, Instinct.IsUnconscious),
                PileType.Hand);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class KoishiDoNothing() : KoishiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool EndsTurn => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // One gain for each energy, so that Dexterity counts as often as the card says.
        for (int energy = Instinct.UnspentEnergy(Owner); energy > 0; energy--)
        {
            await GainBlock(cardPlay);
        }

        PlayerCmd.EndTurn(Owner, canBackOut: false);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(1);
}

public sealed class KoishiLetItFlow() : UnconsciousCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5), new EnergyVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [EnergyHoverTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, DynamicVars.Energy.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class KoishiBedOfRoses() : UnconsciousCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4), ExtraVar(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        GainBlock(cardPlay, Extra.IntValue * (Instinct.CurrentSequence(Owner)?.AllRightOf(this).Count(Instinct.IsUnconscious) ?? 0));

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(1);
        Extra.UpgradeValueBy(1);
    }
}

public sealed class KoishiHandfulOfPebbles() : KoishiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(3)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromCard<KoishiPebbles>(IsUpgraded), HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        KoishiPebbles.AddToHand(Owner, DynamicVars.Cards.IntValue, IsUpgraded);
}

public sealed class KoishiEyesShut() : KoishiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5), ExtraVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        GainBlock(cardPlay, Extra.IntValue * PileType.Hand.GetPile(Owner).Cards.Count(Instinct.IsUnconscious));

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(1);
        Extra.UpgradeValueBy(1);
    }
}

public sealed class KoishiForgottenPresence() : KoishiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(9)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await CreatureCmd.GainBlock(cardPlay.Target, DynamicVars.Block, cardPlay);
        await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, cardPlay.Target, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

public sealed class KoishiConferenceCall() : KoishiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (Creature ally in CombatState!.GetTeammatesOf(Owner.Creature).Where(ally => ally is { IsAlive: true, IsPlayer: true }).ToList())
        {
            await CreatureCmd.GainBlock(ally, DynamicVars.Block, cardPlay);
            await CardPileCmd.DrawWithoutBlockingOnOtherPlayers(choiceContext, 1, ally.Player!, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class KoishiImCallingYou() : UnconsciousCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(1), new PowerVar<VulnerablePower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<WeakPower>(choiceContext, cardPlay.Target!, DynamicVars.Weak.BaseValue, Owner.Creature, this);
        if (Instinct.IsFirstOfTurn(cardPlay))
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext, cardPlay.Target!, DynamicVars.Vulnerable.BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Weak.UpgradeValueBy(1);
        DynamicVars.Vulnerable.UpgradeValueBy(1);
    }
}

public sealed class KoishiSelectiveAmnesia() : KoishiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        CardSelectorPrefs prefs = new(CardSelectorPrefs.ExhaustSelectionPrompt, 1);
        if ((await CardSelectCmd.FromHand(choiceContext, Owner, prefs, null, this)).FirstOrDefault() is { } card)
        {
            await CardCmd.Exhaust(choiceContext, card);
        }

        await Draw(choiceContext, DynamicVars.Cards.IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}
