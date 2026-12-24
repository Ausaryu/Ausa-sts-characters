using Doremi.Cards;
using Godot;
using Fx = System.Func<Doremi.Core.DreamVfx, float>;

namespace Doremi.Core;

/// <summary>L'effet visuel de chaque carte. Une carte absente de la table reçoit l'effet par défaut de son type.</summary>
public static class CardEffects
{
    private static readonly Color Violet = DreamVfx.Violet, Blue = DreamVfx.Blue, Gold = DreamVfx.Gold, Crimson = DreamVfx.Crimson, Azure = DreamVfx.Azure, Ochre = DreamVfx.Ochre;

    /// <summary>Pose de Doremy (animation de scripts/sprites.py) et effet de chaque carte.</summary>
    private static readonly Dictionary<Type, (string Pose, Fx Effect)> Table = new()
    {
        // Attaques
        [typeof(StrikeDoremi)] = ("Fling", fx => fx.Orbs()),
        [typeof(BakuBite)] = ("Beast", fx => fx.Ride("beast", "BeastEnd", 1.1f, 1.3f)),
        [typeof(Nibble)] = ("Point", fx => fx.Sheep(1, 1.3f)),
        [typeof(BakuCrunch)] = ("Beast", fx => fx.Ride("beast", "BeastEnd", 1.35f, 1.8f)),
        [typeof(BakuFeast)] = ("Beast", fx => fx.In(DreamVfx.Midnight, f => f.Ride("beast", "BeastEnd", 1.7f, 2.4f), .8f)),
        [typeof(DreamEating)] = ("Beast", fx => fx.In(DreamVfx.Dread, f => f.Ride("beast", "BeastEnd", 1.5f, 2f))),
        [typeof(PillowThrow)] = ("Throw", fx => fx.Throw("pillow", 1.6f, debris: "wool")),
        [typeof(ButterflyNeedle)] = ("Point", fx => fx.Throw("dot", 1.8f, 30f, 0f, 3, .8f)),
        [typeof(DreamShard)] = ("Page", fx => fx.Throw("page", 1.8f, 30f, 720f, 3)),
        [typeof(HalfAsleep)] = ("Fling", fx => fx.Throw("ball", 1f, 70f, 90f)),
        [typeof(DreamBarrage)] = ("Fling", fx => fx.Orbs(2, .8f, 1f, Violet)),
        [typeof(RecurringDream)] = ("Page", fx => fx.Orbs(3, .8f, 1f, Blue)),
        [typeof(RudeAwakening)] = ("Attack3", fx => fx.Trumpet()),
        [typeof(Tiptoe)] = ("Balloon", fx => fx.Balloons(1)),
        [typeof(KissGoodnight)] = ("LastWord", fx => fx.Orbs(1, 2f, 1.6f)),
        [typeof(ScarletNightmare)] = ("Attack", fx => fx.Blades(Crimson)),
        [typeof(AzureNightmare)] = ("Attack", fx => fx.Blades(Azure, 3)),
        [typeof(SleepParalysis)] = ("Point", fx => fx.In(DreamVfx.Dread, f => f.Blades(Violet, 3, 1.1f, 1.4f))),
        [typeof(NightmareUnleashed)] = ("LastWord", fx => fx.In(DreamVfx.Dread, f => f.Blades(Crimson, 4, 1.4f, 2f), .8f)),
        [typeof(SharedNightmare)] = ("LastWord", fx => fx.In(DreamVfx.Dread, f => f.Blades(null, 3, 1.2f, 1.6f))),
        [typeof(OchreConfusion)] = ("Cast2", fx => fx.Wave(Ochre)),
        [typeof(IndigoWave)] = ("Cast2", fx => fx.Wave(Blue, 1.4f)),
        [typeof(DreamCollapse)] = ("LastWord", fx => fx.In(DreamVfx.Midnight, f => f.Drop("orb", 3f, 2f))),
        [typeof(UltramarineLunatic)] = ("Cast2", fx => fx.Ride("moon_ride", "MoonEnd", 1.6f, 1.6f, through: true, tint: Blue)),
        [typeof(MoonlitLance)] = ("Throw", fx => fx.Throw("blade", 1.2f, 10f, 900f, power: 1.5f, tint: Azure)),
        [typeof(ShatteredSleep)] = ("Attack2", fx => fx.Drop("ball", 2f, 1.6f, fall: .22f)),
        [typeof(FallingDream)] = ("Cast2", fx => fx.Drop("pillow", 4f, 2.2f, 25f, .36f, "wool")),
        [typeof(DreamExpress)] = ("Beast", fx => fx.In(DreamVfx.Midnight, f => f.Ride("beast", "BeastEnd", 1.9f, 2.2f, through: true))),
        [typeof(RamCharge)] = ("Cast2", fx => fx.Ride("ram_ride", "RamEnd", 1.3f, 1.6f)),
        [typeof(ThunderingHerd)] = ("Point", fx => fx.Stampede(2, 1.4f, 2)),
        [typeof(BlackSheep)] = ("Point", fx => fx.Sheep(1, 2.6f, shade: new Color(.42f, .34f, .5f), power: 1.5f)),

        // Compétences
        [typeof(Sheep)] = ("Cast2", fx => fx.Sheep(1, land: true)),
        [typeof(Flock)] = ("Cast2", fx => fx.Sheep(2, land: true)),
        [typeof(SharedFlock)] = ("Cast2", fx => fx.Sheep(3, land: true)),
        [typeof(CountSheep)] = ("Nap", fx => fx.Sheep(2, 1.4f, land: true)),
        [typeof(WoolGathering)] = ("Cast", fx => fx.Sheep(2, 1.3f, land: true)),
        [typeof(HundredSheep)] = ("LastWord", fx => fx.Stampede(3, 0f, 14)),
        [typeof(Shearing)] = ("Attack2", fx => fx.Bubble("wool", 9, 1.8f)),
        [typeof(DefendDoremi)] = ("Guard", fx => fx.Bubble()),
        [typeof(WarmBlanket)] = ("Guard", fx => fx.Bubble("wool", 6)),
        [typeof(PillowFort)] = ("Guard", fx => fx.Bubble("pillow", 5, 1.2f)),
        [typeof(MidnightSnack)] = ("Guard", fx => fx.Bubble("ball", 4, .5f)),
        [typeof(Nap)] = ("Nap", fx => fx.Bubble("dot", 5)),
        [typeof(PowerNap)] = ("Nap", fx => fx.Bubble("dot", 8)),
        [typeof(DeepSleep)] = ("Nap", fx => fx.In(DreamVfx.Midnight, f => f.Bubble("dot", 10))),
        [typeof(Hibernate)] = ("Nap", fx => fx.In(DreamVfx.Midnight, f => f.Bubble("sheep", 6, 1.2f), .9f)),
        [typeof(SweetDreams)] = ("Page", fx => fx.Drowse()),
        [typeof(Lullaby)] = ("Attack3", fx => fx.Drowse(2)),
        [typeof(SleepyPowder)] = ("Point", fx => fx.Drowse(6)),
        [typeof(SleepingPills)] = ("Fling", fx => fx.Drowse(4, tint: Blue)),
        [typeof(TuckIn)] = ("Throw", fx => fx.Drowse(2, "pillow")),
        [typeof(BedtimeStory)] = ("Cast", fx => fx.Drowse(2, "page")),
        [typeof(Yawn)] = ("Cast2", fx => fx.Drowse(1, tint: Ochre)),
        [typeof(SlumberParty)] = ("Balloon", fx => fx.Drowse(1, "pillow")),
        [typeof(InsomniaCure)] = ("LastWord", fx => fx.In(DreamVfx.Midnight, f => f.Drowse(6), .8f)),
        [typeof(EternalSleep)] = ("LastWord", fx => fx.In(DreamVfx.Midnight, f => f.Drop("ball", 2.6f, 1.6f, fall: .4f), .8f)),
        [typeof(BadDream)] = ("Point", fx => fx.Blades(Violet, 1)),
        [typeof(WakingNightmare)] = ("Point", fx => fx.In(DreamVfx.Dread, f => f.Blades(Crimson, 3, 1.1f, 1.4f))),
        [typeof(ButterflySupplantation)] = ("LastWord", fx => fx.In(DreamVfx.Dread, f => f.Orbs(6, .8f, 1.3f, Violet))),
        [typeof(WakeUpCall)] = ("Attack3", fx => fx.Trumpet()),
        [typeof(BridgeOfDreams)] = ("Balloon", fx => fx.Balloons(3)),
        [typeof(MorningLight)] = ("Cast2", fx => fx.Dawn()),
        [typeof(DreamWithinADream)] = ("LastWord", fx => fx.In(DreamVfx.Midnight, f => f.Portal(9))),
        [typeof(WishfulThinking)] = ("Balloon", fx => fx.Portal(6, Gold)),
        [typeof(Lucidity)] = ("Cast", fx => fx.Portal(3, Azure)),
        [typeof(DreamJournal)] = ("Cast", fx => fx.Portal(7)),
        [typeof(Daydream)] = ("Nap", fx => fx.Portal(4)),
        [typeof(Digestion)] = ("Cast2", fx => fx.Ground(size: 1.4f)),
    };

    /// <summary>Pouvoirs dont l'entrée en jeu change tout le décor.</summary>
    private static readonly HashSet<Type> Grand = [typeof(DreamWorld), typeof(DreamForm), typeof(DreamSelf), typeof(LucidDream), typeof(HauntedNights)];

    public static bool HasOwn(DoremiCard card) => card.Type == CardType.Power || Table.ContainsKey(card.GetType());

    private static (string Pose, Fx Effect) For(DoremiCard card)
    {
        if (Table.TryGetValue(card.GetType(), out (string, Fx) own))
        {
            return own;
        }
        bool grand = Grand.Contains(card.GetType());
        return card.Type switch
        {
            CardType.Attack => ("Fling", fx => fx.Orbs()),
            CardType.Power => (grand ? "LastWord" : "Cast2", fx => fx.Emblem(PowerIcon(card), grand)),
            _ => ("Cast", fx => fx.Portal()),
        };
    }

    /// <summary>La grande icône du pouvoir que la carte applique, lue dans son type de base DoremiPowerCard&lt;T&gt;.</summary>
    private static string PowerIcon(DoremiCard card)
    {
        Type? power = card.GetType().BaseType?.GenericTypeArguments.FirstOrDefault();
        return power == null ? "" : $"res://Doremi/images/powers/big/{ModelDb.GetId(power).Entry.Replace(DoremiMod.Prefix, "").ToLowerInvariant()}.png";
    }

    private static IEnumerable<Creature> TargetsOf(DoremiCard card, CardPlay play) =>
        play.Target != null ? [play.Target]
        : card.TargetType is TargetType.AllEnemies or TargetType.RandomEnemy or TargetType.AllAllies ? card.CombatState?.HittableEnemies.ToList() ?? []
        : [];

    private static Task Play(DoremiCard card, CardPlay play) => DreamVfx.Play(card.Owner.Creature, TargetsOf(card, play), For(card).Effect);

    /// <summary>Juste avant qu'une carte agisse : pose et effet d'une compétence ou d'un pouvoir ; pour une attaque, seulement le choix de la pose.</summary>
    public static Task BeforePlay(CardPlay play)
    {
        Creature creature = play.Card.Owner.Creature;
        if (play.Card is not DoremiCard card)
        {
            SpriteAnimations.SetPose(creature, null);
            return Task.CompletedTask;
        }
        string pose = For(card).Pose;
        SpriteAnimations.SetPose(creature, pose);
        if (card.Type == CardType.Attack)
        {
            return Task.CompletedTask;
        }
        SpriteAnimations.PlayNow(creature, pose);
        return Play(card, play);
    }

    /// <summary>Attaque : l'effet part après le geste de Doremy, et les dégâts tombent à l'impact.</summary>
    public static AttackCommand WithEffect(this AttackCommand attack, DoremiCard card, CardPlay play) =>
        attack.AfterAttackerAnim(() => Play(card, play));

    /// <summary>Cibles au hasard : l'effet s'affiche sur l'ennemi réellement touché.</summary>
    public static AttackCommand WithRandomEffect(this AttackCommand attack, DoremiCard card) => attack.WithHitVfxNode(target =>
    {
        _ = DreamVfx.Play(card.Owner.Creature, [target], card is FeverDream ? fx => fx.Drop("ball", .9f, 1f, fall: .1f) : fx => fx.Blades(null, 1, .8f));
        return null;
    });
}
