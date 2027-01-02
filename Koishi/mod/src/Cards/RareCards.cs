using MegaCrit.Sts2.Core.Saves.Runs;
using KoishiKomeiji.Powers;
using KoishiKomeiji.Rules;

namespace KoishiKomeiji.Cards;

public sealed class KoishiHatedPhilosophy() : UnconsciousCard(4, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override int InstinctCostNow(int instinct, int played) => Math.Max(0, InstinctCost - played);

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(24)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(8);
}

public sealed class KoishiAncestorsBedside() : UnconsciousCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, hits: Instinct.PlayedBefore(cardPlay) + 1);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class KoishiRoseHell() : UnconsciousCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override bool HasInstinctCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Instinct.XOf(this) is > 0 and int x)
        {
            await Attack(choiceContext, cardPlay, hits: x);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Grows for the rest of the run, as TheScythe does.</summary>
public sealed class KoishiSubconsciousGenetics() : UnconsciousCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const int BaseDamage = 10;

    private int _currentDamage = BaseDamage;

    private int _increasedDamage;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, CardKeyword.Exhaust];

    [SavedProperty]
    public int CurrentDamage
    {
        get => _currentDamage;
        set
        {
            AssertMutable();
            _currentDamage = value;
            DynamicVars.Damage.BaseValue = value;
        }
    }

    [SavedProperty]
    public int IncreasedDamage
    {
        get => _increasedDamage;
        set
        {
            AssertMutable();
            _increasedDamage = value;
        }
    }

    private DynamicVar Increase => DynamicVars[nameof(Increase)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(CurrentDamage), new DynamicVar(nameof(Increase), 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        int increase = Increase.IntValue;
        Grow(increase);
        (DeckVersion as KoishiSubconsciousGenetics)?.Grow(increase);
    }

    protected override void OnUpgrade() => Increase.UpgradeValueBy(1);

    protected override void AfterDowngraded() => CurrentDamage = BaseDamage + IncreasedDamage;

    private void Grow(int amount)
    {
        IncreasedDamage += amount;
        CurrentDamage = BaseDamage + IncreasedDamage;
    }
}

public sealed class KoishiPerfectMindControl() : UnconsciousCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private DynamicVar StrengthLoss => DynamicVars[nameof(StrengthLoss)];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(20), new DynamicVar(nameof(StrengthLoss), 8)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        await PowerCmd.Apply<KoishiPerfectMindControlPower>(
            choiceContext, cardPlay.Target!, StrengthLoss.BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        StrengthLoss.UpgradeValueBy(3);
    }
}

public sealed class KoishiActingOut() : KoishiCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(10)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Attack(choiceContext, cardPlay);
        if (PileType.Hand.GetPile(Owner).Cards.FirstOrDefault(Instinct.IsUnconscious) is not { } card)
        {
            return;
        }

        Creature? target = card.TargetType != TargetType.AnyEnemy ? null
            : CombatState!.HittableEnemies.Contains(cardPlay.Target) ? cardPlay.Target
            : Instinct.Target(Owner);
        await CardCmd.AutoPlay(choiceContext, card, target);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class KoishiBlindSpot() : KoishiCard(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(15)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override bool IsPlayable => PileType.Hand.GetPile(Owner).Cards.All(card => card == this || Instinct.IsUnconscious(card));

    protected override bool ShouldGlowGoldInternal => IsPlayable;

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Attack(choiceContext, cardPlay);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

public sealed class KoishiConfinedInnocent() : UnconsciousCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(10)];

    // As the hand was at the start of the sequence: to play it last is not enough.
    private bool IsOnlyUnconscious => Instinct.CurrentSequence(Owner) is { } sequence
        ? sequence.IsOnlyUnconscious(this)
        : !PileType.Hand.GetPile(Owner).Cards.Any(card => card != this && Instinct.IsUnconscious(card));

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        Attack(choiceContext, cardPlay, hits: IsOnlyUnconscious ? 3 : 1);

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class KoishiStreamOfUnconsciousness() : KoishiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(4)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        for (int i = 0; i < DynamicVars.Cards.IntValue && Instinct.RandomInDrawPile(Owner) is { } card; i++)
        {
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(2);
}

public sealed class KoishiImaginaryDouble() : KoishiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (await HandOrder.Choose(choiceContext, Owner, SelectionScreenPrompt, Instinct.IsUnconscious) is not { } card)
        {
            return;
        }

        CardModel copy = card.CreateClone();
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
        // With a full hand, the game discards it.
        if (copy.Pile?.Type == PileType.Hand)
        {
            await HandOrder.Move(copy, PileType.Hand.GetPile(Owner).Cards.ToList().IndexOf(card) + 1);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KoishiSecondNature() : KoishiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [UnconsciousTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (await HandOrder.Choose(choiceContext, Owner, SelectionScreenPrompt, CanBecomeUnconscious) is { } card)
        {
            CardCmd.ApplyKeyword(card, Instinct.Unconscious);
            PileType.Hand.GetPile(Owner).InvokeContentsChanged();
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    /// <summary>Only the cards which make sense played by themselves, without energy, at the end of the turn.</summary>
    private static bool CanBecomeUnconscious(CardModel card) =>
        card is { Type: CardType.Attack or CardType.Skill, EnergyCost.CostsX: false, HasStarCostX: false }
            and not KoishiCard { EndsTurn: true }
        && card.TargetType is not (TargetType.AnyAlly or TargetType.AnyPlayer)
        && !card.Keywords.Contains(CardKeyword.Unplayable)
        && !Instinct.IsUnconscious(card);
}

public sealed class KoishiBlankOut() : KoishiCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool EndsTurn => true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [EnergyHoverTip];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Instinct.UnspentEnergy(Owner) is > 0 and int energy)
        {
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, energy, Owner.Creature, this);
        }

        PlayerCmd.EndTurn(Owner, canBackOut: false);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

public sealed class KoishiErasedPresence() : UnconsciousCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override int InstinctCost => IsUpgraded ? 2 : 3;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<IntangiblePower>(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<IntangiblePower>()];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PowerCmd.Apply<IntangiblePower>(
            choiceContext, Owner.Creature, DynamicVars[nameof(IntangiblePower)].BaseValue, Owner.Creature, this);
}

public sealed class KoishiSealedHeart() : UnconsciousCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(15)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        if (LeftWasPlayed)
        {
            await PowerCmd.Apply<BlurPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5);
}

public sealed class KoishiRekindledHeart() : UnconsciousCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [InstinctVar(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        GainInstinct();
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => DynamicVars[InstinctKey].UpgradeValueBy(1);
}

public sealed class KoishiShikigamiOfTheId() : KoishiCard(1, CardType.Skill, CardRarity.Rare, TargetType.AnyAlly)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await PowerCmd.Apply<DuplicationPower>(choiceContext, cardPlay.Target, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class KoishiFreeAssociation() : UnconsciousCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Draw(choiceContext, DynamicVars.Cards.IntValue);

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}
