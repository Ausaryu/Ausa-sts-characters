using BaseLib.Patches.UI;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Helpers;
using Momiji.Cards;
using Momiji.Relics;

namespace Momiji;

/// <summary>Momiji Inubashiri, sentinelle de la montagne. Modèle animé : scripts/model_layers.py et model_rig.py.</summary>
public sealed class MomijiInubashiri : PlaceholderCharacterModel
{
    public static readonly Color Maple = new("C8452E");

    public const string EnergyIcon = "res://Momiji/images/maple/energy_big.png";
    public const string EnergyTextIcon = "res://Momiji/images/maple/energy_text.png";

    private const string Scenes = "res://Momiji/scenes/";

    public override string CustomVisualPath => Scenes + "momiji_visuals.tscn";
    public override string CustomMerchantAnimPath => Scenes + "momiji_merchant.tscn";
    public override string CustomRestSiteAnimPath => Scenes + "momiji_rest_site.tscn";

    // Images fournies, préparées par scripts/character_art.py.
    private const string Images = "res://Momiji/images/character/";
    public override string CustomCharacterSelectBg => Scenes + "momiji_select_bg.tscn";
    public override string CustomIconPath => Scenes + "momiji_icon.tscn";
    public override string CustomIconTexturePath => Images + "icon.png";
    public override string CustomIconOutlineTexturePath => Images + "icon_outline.png";
    public override string CustomMapMarkerPath => Images + "map_marker.png";
    public override RelicIconData CustomYummyCookie => new("res://Momiji/images/relics/big/yummy_cookie.png",
        "res://Momiji/images/relics/yummy_cookie.png", "res://Momiji/images/relics/yummy_cookie_outline.png");
    public override string CustomCharacterSelectIconPath => Images + "select.png";
    public override string CustomCharacterSelectLockedIconPath => Images + "select_locked.png";
    public override string CustomArmPointingTexturePath => Images + "hand_point.png";
    public override string CustomArmRockTexturePath => Images + "hand_rock.png";
    public override string CustomArmPaperTexturePath => Images + "hand_paper.png";
    public override string CustomArmScissorsTexturePath => Images + "hand_scissors.png";

    // Interface « feuille d'érable » (scripts/interface.py) et sons (scripts/sounds.py).
    private const string Sounds = "res://Momiji/sounds/";
    public override string CustomEnergyCounterPath => Scenes + "momiji_energy_counter.tscn";
    public override string CustomTrailPath => Scenes + "momiji_card_trail.tscn";
    public override string CustomCharacterSelectTransitionPath => "res://Momiji/materials/momiji_transition.tres";
    public override string CharacterSelectSfx => Sounds + "select.tres";
    public override string CharacterTransitionSfx => Sounds + "transition.tres";
    public override string CustomAttackSfx => Sounds + "attack.tres";
    public override string CustomCastSfx => Sounds + "cast.tres";
    public override string CustomDeathSfx => Sounds + "die.tres";
    public override List<string> GetArchitectAttackVfx() =>
        ["vfx/vfx_attack_slash", "vfx/vfx_giant_horizontal_slash", "vfx/vfx_attack_blunt", "vfx/vfx_heavy_blunt"];

    // Calés sur scripts/model_rig.py : instant où la lame touche, durée de la chute.
    public override float AttackAnimDelay => .3f;
    public override float DeathAnimTime => 2.6f;

    public override Color NameColor => Maple;
    public override Color MapDrawingColor => new("8E2A1C");
    public override Color DialogueColor => new("5A1D16");
    public override Color RemoteTargetingLineColor => new("E0563C");
    public override Color RemoteTargetingLineOutline => new("4A140C");
    public override Color EnergyLabelOutlineColor => new("4A140C");
    public override CharacterGender Gender => CharacterGender.Feminine;

    public override int StartingHp => 74;
    public override int StartingGold => 99;

    public override CardPoolModel CardPool => ModelDb.CardPool<MomijiCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<MomijiRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<MomijiPotionPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeMomiji>(), ModelDb.Card<StrikeMomiji>(), ModelDb.Card<StrikeMomiji>(), ModelDb.Card<StrikeMomiji>(),
        ModelDb.Card<DefendMomiji>(), ModelDb.Card<DefendMomiji>(), ModelDb.Card<DefendMomiji>(), ModelDb.Card<DefendMomiji>(),
        ModelDb.Card<MountainPatrol>(), ModelDb.Card<FirstBlood>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<WatchBell>()];
}

public sealed class MomijiCardPool : CustomCardPoolModel
{
    public override string Title => "momiji";
    public override float H => 0.03f;
    public override float S => 0.70f;
    public override float V => 0.85f;
    public override Color DeckEntryCardColor => MomijiInubashiri.Maple;
    public override Color EnergyOutlineColor => new("4A140C");
    public override bool IsColorless => false;
    public override string BigEnergyIconPath => MomijiInubashiri.EnergyIcon;
    public override string TextEnergyIconPath => MomijiInubashiri.EnergyTextIcon;
}

public sealed class MomijiRelicPool : CustomRelicPoolModel
{
    public override string BigEnergyIconPath => MomijiInubashiri.EnergyIcon;
    public override string TextEnergyIconPath => MomijiInubashiri.EnergyTextIcon;
    public override Color LabOutlineColor => MomijiInubashiri.Maple;
}

public sealed class MomijiPotionPool : CustomPotionPoolModel
{
    public override string BigEnergyIconPath => MomijiInubashiri.EnergyIcon;
    public override string TextEnergyIconPath => MomijiInubashiri.EnergyTextIcon;
    public override Color LabOutlineColor => MomijiInubashiri.Maple;
}
