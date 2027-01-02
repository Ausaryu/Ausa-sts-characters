using KasenIbaraki.Relics;

namespace KasenIbaraki.Rules;

/// <summary>
/// The animals of a player. Each adopted one is a relic, so the game saves and synchronizes them.
/// <see cref="KasenFourthPlacePower"/> adds guests for one fight.
/// </summary>
public static class Pack
{
    private const int ArmOrderDamage = 5;

    public static IEnumerable<KasenAnimal> Of(Player player) =>
        player.Relics.OfType<KasenAnimal>().Concat(player.Creature.GetPower<KasenFourthPlacePower>()?.Guests ?? []);

    /// <summary>Zero for a card shown outside a run.</summary>
    public static int Count(CardModel card) => card.IsMutable && card.Owner is { } owner ? Of(owner).Count() : 0;

    public static int Tired(CardModel card) => card.IsMutable && card.Owner is { } owner ? Of(owner).Count(animal => animal.IsTired) : 0;

    public static int TotalLevel(CardModel card) =>
        card.IsMutable && card.Owner is { } owner ? Of(owner).Sum(animal => animal.ActingLevel) : 0;

    public static List<KasenAnimal> Ready(Player player) => Of(player).Where(animal => !animal.IsTired).ToList();

    /// <summary>
    /// The player picks a ready animal, which acts then is Tired until their next turn.
    /// Without any animal the arm obeys instead. With only tired ones, nothing happens.
    /// </summary>
    public static async Task Order(PlayerChoiceContext context, Player player, CardModel? source)
    {
        if (!Of(player).Any())
        {
            if (Arm.Prey(player) is { } prey)
            {
                await CreatureCmd.Damage(
                    context, prey, ArmOrderDamage + 2 * KasenBandagedArm.LevelOf(player), ValueProp.Unpowered, player.Creature, source, null);
                await Acted(context, player);
            }

            return;
        }

        if (await Choose(context, player, Ready(player)) is not { } animal)
        {
            return;
        }

        bool tireless = player.Creature.HasPower<KasenTirelessPower>();
        if (tireless)
        {
            await PowerCmd.ModifyAmount(context, player.Creature.GetPower<KasenTirelessPower>()!, -1, player.Creature, source);
        }

        await Act(context, player, animal, source, tires: !tireless);
    }

    public static async Task OrderAll(PlayerChoiceContext context, Player player, CardModel? source)
    {
        if (!Of(player).Any())
        {
            await Order(context, player, source);
            return;
        }

        foreach (KasenAnimal animal in Ready(player))
        {
            await Act(context, player, animal, source, tires: true);
        }
    }

    public static void Rest(Player player)
    {
        foreach (KasenAnimal animal in Of(player))
        {
            animal.IsTired = false;
        }
    }

    /// <summary>An animal the player has not adopted joins them for this fight.</summary>
    public static async Task Invite(PlayerChoiceContext context, Player player, int level, CardModel source)
    {
        List<KasenAnimal> strangers = KasenHermitFlute.Animals.Where(animal => Of(player).All(known => known.Id != animal.Id))
            .Select(animal => (KasenAnimal)animal.ToMutable()).ToList();
        foreach (KasenAnimal stranger in strangers)
        {
            stranger.Owner = player;
            stranger.KasenLevel = level;
        }

        if (await Choose(context, player, strangers) is not { } guest)
        {
            return;
        }

        await PowerCmd.Apply<KasenFourthPlacePower>(context, player.Creature, 1, player.Creature, source);
        player.Creature.GetPower<KasenFourthPlacePower>()?.Guests.Add(guest);
    }

    private static async Task Act(PlayerChoiceContext context, Player player, KasenAnimal animal, CardModel? source, bool tires)
    {
        animal.IsTired = tires;
        animal.Acts++;
        await animal.Act(context, source);
        await Acted(context, player);
    }

    private static async Task Acted(PlayerChoiceContext context, Player player)
    {
        foreach (KasenPower listener in player.Creature.Powers.OfType<KasenPower>().ToList())
        {
            await listener.OnAnimalActed(context);
        }
    }

    private static async Task<KasenAnimal?> Choose(PlayerChoiceContext context, Player player, List<KasenAnimal> animals)
    {
        if (animals.Count <= 1)
        {
            return animals.FirstOrDefault();
        }

        // The game only offers choices between cards during a fight: each animal is shown as one, in no pile.
        ICombatState combat = player.Creature.CombatState!;
        List<CardModel> cards = animals.Select(animal => combat.CreateCard(animal.ChoiceCard, player)).ToList();
        CardSelectorPrefs prefs = new(new LocString("card_selection", "KASEN_ORDER"), 1);
        CardModel? picked = (await CardSelectCmd.FromSimpleGrid(context, cards, player, prefs)).FirstOrDefault();
        int index = picked is null ? -1 : cards.IndexOf(picked);
        cards.ForEach(combat.RemoveCard);
        return index < 0 ? null : animals[index];
    }
}
