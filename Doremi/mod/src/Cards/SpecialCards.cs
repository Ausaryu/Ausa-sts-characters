using MegaCrit.Sts2.Core.Models.CardPools;

namespace Doremi.Cards;

/// <summary>Festin du Baku (Ancienne) : version transcendée de Morsure du Baku.</summary>
public sealed class BakuFeast() : DoremiCard(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy, Tip.Dream | Tip.Devour)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Dmg(14), Devour(3), new CardsVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await Hit(choiceContext, cardPlay);
        int eaten = (await DreamCmd.Devour(choiceContext, Owner, Value("Devour"))).Count;
        if (eaten > 0)
        {
            await CardPileCmd.Draw(choiceContext, eaten * DynamicVars.Cards.BaseValue, Owner);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);
}

/// <summary>Monde des rêves (Ancienne) : proposée par le Tome poussiéreux.</summary>
public sealed class DreamWorld() : DoremiPowerCard<DreamWorldPower>(3, CardRarity.Ancient, 2m, upgrade: 1m, tips: Tip.Dream), ITomeCard;

/// <summary>Mouton : jeton gratuit. Encombre la file du Songe, mais nourrit le Baku.</summary>
[Pool(typeof(TokenCardPool))]
public sealed class Sheep() : DoremiCard(0, CardType.Skill, CardRarity.Token, TargetType.Self, Tip.Devour | Tip.Drowsy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [Blk(4), Drowsy(1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBlock(cardPlay);
        await ApplyTo<DrowsyPower>(choiceContext, Owner.RunState.Rng.CombatTargets.NextItem(CombatState!.HittableEnemies));
    }

    /// <summary>Dévoré : donne son Armure.</summary>
    public override Task OnDevoured(PlayerChoiceContext ctx) => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null, fast: true);

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(1m);
        Up("DrowsyPower", 1);
    }
}
