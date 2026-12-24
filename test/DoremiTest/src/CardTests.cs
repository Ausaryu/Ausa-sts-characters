using System.Reflection;

namespace DoremiTest;

/// <summary>Joue chaque carte, de base et améliorée, et écrit ce qui a changé. Variantes : rich (toutes les piles garnies), bare (tout vide), lethal (ennemis à 1 PV).</summary>
public static class CardTests
{
    private static readonly double Timeout = 20;

    public static async Task Run(string shard, string variant)
    {
        int index = int.Parse(shard.Split('/')[0]), count = int.Parse(shard.Split('/')[1]);
        List<CardModel> cards = AllCards().Where((_, i) => i % count == index).ToList();
        if (variant == "lethal")
        {
            cards = cards.Where(c => c.Type == CardType.Attack || c is WakingNightmare or WakeUpCall).ToList();
        }
        await Bench.StartRun();
        await Bench.Fight();
        Report.TakeErrors();
        foreach (CardModel card in cards)
        {
            foreach (bool upgraded in new[] { false, true })
            {
                await One(card, upgraded, variant);
            }
        }
    }

    public static List<CardModel> AllCards() =>
        ModelDb.CardPool<DoremiCardPool>().AllCards.Append(ModelDb.Card<Sheep>()).OrderBy(c => c.Id.Entry, StringComparer.Ordinal).ToList();

    private static async Task One(CardModel canonical, bool upgraded, string variant)
    {
        string name = $"card {variant} {canonical.Id.Entry.Replace(DoremiMod.Prefix, "")}{(upgraded ? "+" : "")}";
        try
        {
            if (!CombatManager.Instance.IsInProgress || Bench.Enemies.Count < 2)
            {
                await Bench.Fight();
            }
            await Bench.Clear();
            CardModel card = await Setup(canonical, upgraded, variant);
            await Bench.Settle();
            foreach (string error in Report.TakeErrors())
            {
                Report.Info($"{name}: error during setup: {First(error)}");
            }
            string text = card.GetDescriptionForPile(PileType.Hand, Bench.Enemies[0]);
            Dictionary<string, string> before = Snapshot();
            int cost = card.EnergyCost.GetAmountToSpend();
            bool played;
            if (card.TargetType == TargetType.AnyAlly)
            {
                // Aucun allié en solo : on appelle l'effet directement, avec Doremy pour cible.
                await PlayOn(card, Bench.Doremy).WaitAsync(TimeSpan.FromSeconds(Timeout));
                played = true;
            }
            else
            {
                played = await Bench.Play(card).WaitAsync(TimeSpan.FromSeconds(Timeout));
            }
            List<string> errors = Report.TakeErrors();
            if (!CombatManager.Instance.IsInProgress)
            {
                await Task.Delay(300);
                errors.AddRange(Report.TakeErrors());
                Report.Check(name, played && errors.Count == 0 && variant == "lethal", $"combat ended {string.Join(" || ", errors)}");
                return;
            }
            Dictionary<string, string> after = Snapshot();
            string diff = string.Join(", ", after.Keys.Union(before.Keys).Where(k => before.GetValueOrDefault(k) != after.GetValueOrDefault(k))
                .Select(k => $"{k}:{before.GetValueOrDefault(k, "-")}>{after.GetValueOrDefault(k, "-")}"));
            string pile = card.Pile?.Type.ToString() ?? "none";
            string expected = card.TargetType == TargetType.AnyAlly ? pile : ExpectedPile(card);
            bool ok = played && errors.Count == 0 && pile == expected;
            Report.Check(name, ok, $"cost {cost}{(played ? "" : " NOT PLAYABLE")} pile {pile}{(pile == expected ? "" : $" (expected {expected})")} [{diff}] text \"{text}\" {string.Join(" || ", errors)}");
        }
        catch (Exception e)
        {
            Report.Check(name, false, $"{e} {string.Join(" || ", Report.TakeErrors())}");
        }
    }

    private static async Task<CardModel> Setup(CardModel canonical, bool upgraded, string variant)
    {
        Creature enemy = Bench.Enemies[0];
        if (variant != "bare")
        {
            foreach (CardModel filler in new CardModel[] { ModelDb.Card<DefendDoremi>(), ModelDb.Card<Sheep>(), ModelDb.Card<StrikeDoremi>(), ModelDb.Card<Sheep>() })
            {
                await Bench.Give(filler, DreamPile.Dream);
            }
            for (int i = 0; i < 6; i++)
            {
                await Bench.Give<StrikeDoremi>(PileType.Draw);
            }
            await Bench.Give<StrikeDoremi>(PileType.Discard);
            await Bench.Give<DefendDoremi>(PileType.Discard);
            await Bench.Give<DefendDoremi>(PileType.Hand);
            await Bench.Give<DefendDoremi>(PileType.Hand);
            await Bench.Power<NightTerrorPower>(enemy, 6);
            await Bench.Power<DrowsyPower>(enemy, 3);
            await SleepCmd.DozeOff(Bench.Ctx, enemy, Bench.Doremy, null);
        }
        CardModel card = await Bench.Give(canonical, PileType.Hand, upgraded);
        await PlayerCmd.SetEnergy(3, Bench.Me);
        if (variant == "lethal")
        {
            foreach (Creature creature in Bench.Enemies)
            {
                await CreatureCmd.SetCurrentHp(creature, 1);
            }
        }
        return card;
    }

    private static string ExpectedPile(CardModel card) =>
        card.Type == CardType.Power ? "none"
        : card.Keywords.Contains(CardKeyword.Exhaust) ? nameof(PileType.Exhaust)
        : card is ButterflyNeedle or RecurringDream ? DreamPile.Dream.ToString()
        : nameof(PileType.Discard);

    /// <summary>Appelle l'effet de la carte sans passer par la file du jeu ; <paramref name="effects"/> joue aussi pose et effet visuel.</summary>
    public static async Task PlayOn(CardModel card, Creature target, bool effects = false)
    {
        MethodInfo onPlay = card.GetType().GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!;
        CardPlay play = new() { Card = card, Player = Bench.Me, Target = target, ResultPile = PileType.Exhaust, Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1 };
        if (effects)
        {
            await CardEffects.BeforePlay(play);
        }
        await (Task)onPlay.Invoke(card, [Bench.Ctx, play])!;
    }

    private static Dictionary<string, string> Snapshot()
    {
        Dictionary<string, string> state = new()
        {
            ["energy"] = Bench.Me.PlayerCombatState!.Energy.ToString(),
            ["block"] = Bench.Doremy.Block.ToString(),
            ["hp"] = Bench.Doremy.CurrentHp.ToString(),
            ["hand"] = Bench.Pile(PileType.Hand).ToString(),
            ["draw"] = Bench.Pile(PileType.Draw).ToString(),
            ["discard"] = Bench.Pile(PileType.Discard).ToString(),
            ["exhaust"] = Bench.Pile(PileType.Exhaust).ToString(),
            ["dream"] = $"{DreamCmd.Count(Bench.Me)}({DreamCmd.CountSheep(Bench.Me)}sheep)",
        };
        List<Creature> enemies = Bench.Combat.Enemies.ToList();
        for (int i = 0; i < enemies.Count; i++)
        {
            state[$"e{i}.hp"] = enemies[i].CurrentHp.ToString();
            Powers(state, $"e{i}", enemies[i]);
        }
        Powers(state, "me", Bench.Doremy);
        return state;
    }

    private static void Powers(Dictionary<string, string> state, string who, Creature creature)
    {
        foreach (PowerModel power in creature.Powers.Where(p => p is not DreamscapePower))
        {
            state[$"{who}.{power.Id.Entry.Replace(DoremiMod.Prefix, "").Replace("_POWER", "")}"] = power.Amount.ToString();
        }
    }

    private static string First(string text) => text.Split('\n')[0];
}
