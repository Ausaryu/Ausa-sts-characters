using Godot;
using Momiji.Cards;
using Fx = System.Func<Momiji.Core.MapleVfx, float>;

namespace Momiji.Core;

/// <summary>
/// L'effet visuel de chaque carte. Attaques : <c>Hits</c> se joue à chaque coup, sur la créature touchée, et <c>Windups</c> avant le premier.
/// Compétences et pouvoirs : l'effet part juste avant que la carte agisse. Une carte absente reçoit l'effet par défaut de son type.
/// </summary>
public static class CardEffects
{
    private static readonly Color Red = MapleVfx.Red, Gold = MapleVfx.Gold, Moon = MapleVfx.Moon, Silver = MapleVfx.Silver, Copper = MapleVfx.Copper, Ember = MapleVfx.Ember;

    private static readonly Dictionary<Type, Fx> Hits = new()
    {
        [typeof(FirstBlood)] = fx => fx.Slash(1f, 1.1f, Red),
        [typeof(QuickJab)] = fx => fx.Thrust(.8f),
        [typeof(WideSweep)] = fx => fx.Sweep(),
        [typeof(Pounce)] = fx => fx.Claws(),
        [typeof(ShieldBash)] = fx => fx.Bash(),
        [typeof(Pawn)] = fx => fx.Slash(.8f, .8f, Gold),
        [typeof(Tokin)] = fx => fx.Cross(.9f, 1.4f, Gold),
        [typeof(Lance)] = fx => fx.Thrust(1.3f, Gold),
        [typeof(WhiteHorse)] = fx => fx.Sweep(1.4f, 1.4f, Moon),
        [typeof(HailOfBlows)] = fx => fx.Slash(.8f, .7f),
        [typeof(Ambush)] = fx => fx.Claws(1.3f, 1.8f),
        [typeof(BlindTiger)] = fx => fx.Claws(1.3f, 1.6f, Gold),
        [typeof(FlyingStag)] = fx => fx.Cross(1.3f, 2f, Moon),
        [typeof(Bishop)] = fx => fx.Slash(1.3f, 1.1f, Gold, 45f),
        [typeof(DragonHorse)] = fx => fx.Cross(1.3f, 1.6f, Moon),
        [typeof(Rook)] = fx => fx.Slash(1.3f, 1.7f, Gold, 0f),
        [typeof(DragonKing)] = fx => fx.Blaze(1.4f, 2.2f),
        [typeof(GoForTheThroat)] = fx => fx.Claws(1.4f, 2f),
        [typeof(CounterSlash)] = fx => fx.Slash(1.1f, 1.3f, Gold),
        [typeof(RunDown)] = fx => fx.Claws(1f, 1f),
        [typeof(RelentlessHunt)] = fx => fx.Claws(.9f, .9f),
        [typeof(CliffDive)] = fx => fx.Slash(1.6f, 2.3f, null, 70f),
        [typeof(CleanCut)] = fx => fx.Slash(1.5f, 1.3f, Moon, 0f),
        [typeof(Check)] = fx => fx.Thrust(1.2f, Gold),
        [typeof(RendingCuts)] = fx => fx.Claws(1.2f, 1.3f),
        [typeof(Kirin)] = fx => fx.Slash(1.2f, 1.3f, Gold),
        [typeof(Lion)] = fx => fx.Claws(1.4f, 1.8f, Gold),
        [typeof(Phoenix)] = fx => fx.Blaze(1.1f, 1.5f),
        [typeof(FreeKing)] = fx => fx.Cross(1.6f, 2.2f, Gold),
        [typeof(DeepWound)] = fx => fx.Slash(1.3f, 1.8f, Red, 60f),
        [typeof(SevenCuts)] = fx => fx.Slash(1f, .9f),
        [typeof(Checkmate)] = fx => fx.Cross(1.5f, 2.4f, Gold),
        [typeof(HuntersPatience)] = fx => fx.Thrust(1.1f, Moon),
        [typeof(ReapingArc)] = fx => fx.Sweep(1.5f, 1.2f, Red),
        [typeof(JointHunt)] = fx => fx.Cross(1.3f, 1.7f, Ember),
        [typeof(RavineHunt)] = fx => fx.Claws(1.5f, 2f),
    };

    /// <summary>Élan avant le premier coup : on voit venir les attaques marquantes.</summary>
    private static readonly Dictionary<Type, Fx> Windups = new()
    {
        [typeof(Rook)] = fx => fx.Slam(1.2f, 1.6f),
        [typeof(DragonKing)] = fx => fx.In(MapleVfx.Dusk, f => f.Slam(1.5f, 2f, true, Red)),
        [typeof(FreeKing)] = fx => fx.In(MapleVfx.Dusk, f => f.Board(5, true)),
        [typeof(Checkmate)] = fx => fx.In(MapleVfx.Night, f => f.Slam(1.7f, 2.2f, true)),
        [typeof(Check)] = fx => fx.Slam(.9f, 1f),
        [typeof(Phoenix)] = fx => fx.Gust(12, Red),
        [typeof(GoForTheThroat)] = fx => fx.Track(4),
        [typeof(RunDown)] = fx => fx.Track(4),
        [typeof(RelentlessHunt)] = fx => fx.Track(5),
        [typeof(SevenCuts)] = fx => fx.In(MapleVfx.Night, f => f.Watch(Red), .9f),
        [typeof(RavineHunt)] = fx => fx.In(MapleVfx.Dusk, f => f.Howl(Red), .8f),
        [typeof(JointHunt)] = fx => fx.Howl(),
    };

    private static readonly Dictionary<Type, Fx> Skills = new()
    {
        [typeof(MountainPatrol)] = fx => { fx.Watch(); return fx.Shield(); },
        [typeof(HighPerch)] = fx => fx.Watch(),
        [typeof(FarSight)] = fx => fx.Watch(null, 1.3f),
        [typeof(LookoutPost)] = fx => fx.Watch(Gold, 1.2f),
        [typeof(TakeAim)] = fx => fx.Watch(Red),
        [typeof(ThinkAhead)] = fx => fx.Watch(Moon),
        [typeof(SignalFire)] = fx => fx.Gust(14, Red),
        [typeof(Clairvoyance)] = fx => fx.In(MapleVfx.Night, f => f.Watch(Moon, 1.6f)),
        [typeof(StandVigil)] = fx => fx.In(MapleVfx.Night, f => f.Watch(Gold, 1.4f)),
        [typeof(PickUpTheTrail)] = fx => fx.Track(),
        [typeof(FreshTrail)] = fx => fx.Track(6),
        [typeof(MarkThePrey)] = fx => fx.Track(4, Gold),
        [typeof(Encircle)] = fx => fx.Track(4),
        [typeof(Quarry)] = fx => fx.In(MapleVfx.Dusk, f => f.Track(7)),
        [typeof(SoundTheHorn)] = fx => fx.Howl(),
        [typeof(MapleWall)] = fx => { fx.Gust(12); return fx.Shield(1.3f); },
        [typeof(FallBack)] = fx => { fx.Gust(8); return fx.Shield(.9f); },
        [typeof(MirrorGuard)] = fx => fx.Shield(1.1f, Moon, 1),
        [typeof(DigIn)] = fx => fx.Shield(1.4f, Gold),
        [typeof(HoldThePass)] = fx => fx.In(MapleVfx.Dusk, f => f.Shield(1.5f, Red, 2)),
        [typeof(SharedWatch)] = fx => fx.Shield(1.1f, Gold, 1),
        [typeof(CoverAlly)] = fx => fx.Shield(1.2f, Gold, 1),
        [typeof(Feint)] = fx => fx.Slash(.8f, .5f, Moon),
        [typeof(FieldDressing)] = fx => fx.Gust(8, Gold),
        [typeof(SilverGeneral)] = fx => { fx.Board(1, false, Silver, .9f); return fx.Shield(1f, Silver); },
        [typeof(VerticalMover)] = fx => { fx.Board(1, true, Silver, 1.1f); return fx.Shield(1.3f, Silver); },
        [typeof(CopperGeneral)] = fx => { fx.Board(1, false, Copper, .9f); return fx.Shield(1f, Copper); },
        [typeof(SideMover)] = fx => { fx.Board(1, true, Copper, 1.1f); return fx.Shield(1.2f, Copper); },
        [typeof(DrunkElephant)] = fx => fx.Board(1, false, Gold, 1.1f),
        [typeof(CrownPrince)] = fx => fx.In(MapleVfx.Dusk, f => f.Board(1, true, Gold, 1.4f)),
        [typeof(ReadTheBoard)] = fx => fx.Board(),
        [typeof(Sacrifice)] = fx => fx.Board(1, false, Red, .9f),
        [typeof(PieceDrop)] = fx => fx.Slam(1f, .8f),
        [typeof(OpeningMoves)] = fx => fx.Board(2),
        [typeof(PromotionZone)] = fx => fx.Board(4, true),
        [typeof(GeneralAssault)] = fx => fx.In(MapleVfx.Dusk, f => f.Board(6, false, Red)),
        [typeof(GrandShogi)] = fx => fx.In(MapleVfx.Night, f => f.Board(7)),
        [typeof(Perimeter)] = fx => fx.Shield(1.2f, Red),
    };

    /// <summary>Pouvoirs dont l'entrée en jeu change tout le décor.</summary>
    private static readonly HashSet<Type> Grand = [typeof(WhiteWolfForm), typeof(FarseeingEyes), typeof(ApexPredator), typeof(EchoingStep), typeof(MountainPass)];

    /// <summary>La grande icône du pouvoir que la carte applique, lue dans son type de base MomijiPowerCard&lt;T&gt;.</summary>
    private static string PowerIcon(MomijiCard card)
    {
        Type? power = card.GetType().BaseType?.GenericTypeArguments.FirstOrDefault();
        return power == null ? "" : $"res://Momiji/images/powers/big/{ModelDb.GetId(power).Entry.Replace(MomijiMod.Prefix, "").ToLowerInvariant()}.png";
    }

    private static IEnumerable<Creature> TargetsOf(MomijiCard card, CardPlay play) =>
        play.Target != null ? [play.Target] : card.TargetType == TargetType.AllEnemies ? card.CombatState?.HittableEnemies.ToList() ?? [] : [];

    /// <summary>Compétence ou pouvoir : l'effet part juste avant que la carte agisse.</summary>
    public static Task BeforePlay(CardPlay play)
    {
        if (play.Card is not MomijiCard card || card.Type is not (CardType.Skill or CardType.Power))
        {
            return Task.CompletedTask;
        }
        Fx effect = Skills.GetValueOrDefault(card.GetType())
            ?? (card.Type == CardType.Power ? fx => fx.Emblem(PowerIcon(card), Grand.Contains(card.GetType())) : card.GainsBlock ? fx => fx.Shield() : fx => fx.Gust(8));
        return MapleVfx.Play(card.Owner.Creature, TargetsOf(card, play), effect);
    }

    /// <summary>Attaque : l'élan après le geste de Momiji, puis l'effet sur chaque créature à chaque coup.</summary>
    public static AttackCommand WithEffect(this AttackCommand attack, MomijiCard card, CardPlay play)
    {
        Creature hero = card.Owner.Creature;
        Fx hit = Hits.GetValueOrDefault(card.GetType()) ?? (fx => fx.Slash());
        if (Windups.TryGetValue(card.GetType(), out Fx? windup))
        {
            bool done = false;
            attack.AfterAttackerAnim(() =>
            {
                if (done)
                {
                    return Task.CompletedTask;
                }
                done = true;
                return MapleVfx.Play(hero, TargetsOf(card, play), windup);
            });
        }
        return attack.WithHitVfxNode(target =>
        {
            MapleVfx.Start(hero, [target], hit);
            return null;
        });
    }
}
