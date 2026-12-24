using BaseLib.Patches.UI;
using Doremi.Cards;
using Doremi.Relics;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Doremi;

/// <summary>
/// Doremy Sweet. Tout ce qu'elle affiche ou fait entendre lui est propre : squelette animé (scripts/model_rig.py), interface
/// « ciel étoilé » (scripts/night.py) et sons (scripts/sounds.py), dans mod/Doremi.
/// </summary>
public sealed class DoremySweet : CustomCharacterModel
{
    public static readonly Color Indigo = new("6A5BC8");

    /// <summary>Bleu nuit : traits dessinés sur la carte, contour du chiffre d'énergie.</summary>
    public static readonly Color Midnight = new("1B2A78");

    public const string EnergyIcon = "res://Doremi/images/night/energy_big.png";
    public const string EnergyTextIcon = "res://Doremi/images/night/energy_text.png";

    private const string Scenes = "res://Doremi/scenes/";
    private const string Images = "res://Doremi/images/character/";
    private const string Sounds = "res://Doremi/sounds/";
    private const string Cookie = "res://Doremi/images/relics/";

    public override string CustomVisualPath => Scenes + "doremy_visuals.tscn";
    public override string CustomMerchantAnimPath => Scenes + "doremy_merchant.tscn";
    public override string CustomRestSiteAnimPath => Scenes + "doremy_rest_site.tscn";
    public override string CustomCharacterSelectBg => Scenes + "doremy_select_bg.tscn";
    public override string CustomIconPath => Scenes + "doremy_icon.tscn";
    public override string CustomIconTexturePath => Images + "icon.png";
    public override string CustomIconOutlineTexturePath => Images + "icon_outline.png";
    public override string CustomMapMarkerPath => Images + "map_marker.png";
    public override string CustomCharacterSelectIconPath => Images + "select.png";
    public override string CustomCharacterSelectLockedIconPath => Images + "select_locked.png";
    public override string CustomArmPointingTexturePath => Images + "hand_point.png";
    public override string CustomArmRockTexturePath => Images + "hand_rock.png";
    public override string CustomArmPaperTexturePath => Images + "hand_paper.png";
    public override string CustomArmScissorsTexturePath => Images + "hand_scissors.png";

    public override string CustomEnergyCounterPath => Scenes + "doremy_energy_counter.tscn";
    public override string CustomTrailPath => Scenes + "doremy_card_trail.tscn";
    public override string CustomCharacterSelectTransitionPath => "res://Doremi/materials/doremy_transition.tres";
    public override RelicIconData CustomYummyCookie =>
        new(Cookie + "big/yummy_cookie.png", Cookie + "yummy_cookie.png", Cookie + "yummy_cookie_outline.png");

    public override string CharacterSelectSfx => Sounds + "select.tres";
    public override string CharacterTransitionSfx => Sounds + "transition.tres";
    public override string CustomAttackSfx => Sounds + "attack.tres";
    public override string CustomCastSfx => Sounds + "cast.tres";
    public override string CustomDeathSfx => Sounds + "die.tres";
    public override List<string> GetArchitectAttackVfx() =>
        ["vfx/vfx_attack_blunt", "vfx/vfx_heavy_blunt", "vfx/vfx_attack_slash", "vfx/vfx_rock_shatter"];

    public override Color NameColor => Indigo;
    public override Color MapDrawingColor => Midnight;
    public override Color DialogueColor => new("232A5C");
    public override VfxColor SpeechBubbleColor => VfxColor.Blue;
    public override Color RemoteTargetingLineColor => new("5B6FE0");
    public override Color RemoteTargetingLineOutline => Midnight;
    public override Color EnergyLabelOutlineColor => new("121545");
    public override CharacterGender Gender => CharacterGender.Feminine;

    public override int StartingHp => 75;
    public override int StartingGold => 99;

    public override CardPoolModel CardPool => ModelDb.CardPool<DoremiCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<DoremiRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<DoremiPotionPool>();

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeDoremi>(), ModelDb.Card<StrikeDoremi>(), ModelDb.Card<StrikeDoremi>(), ModelDb.Card<StrikeDoremi>(),
        ModelDb.Card<DefendDoremi>(), ModelDb.Card<DefendDoremi>(), ModelDb.Card<DefendDoremi>(), ModelDb.Card<DefendDoremi>(),
        ModelDb.Card<SweetDreams>(), ModelDb.Card<BakuBite>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<Nightcap>()];
}

public sealed class DoremiCardPool : CustomCardPoolModel
{
    public override string Title => "doremi";
    public override float H => 0.70f;
    public override float S => 0.55f;
    public override float V => 0.95f;
    public override Color DeckEntryCardColor => DoremySweet.Indigo;
    public override Color EnergyOutlineColor => new("121545");
    public override string BigEnergyIconPath => DoremySweet.EnergyIcon;
    public override string TextEnergyIconPath => DoremySweet.EnergyTextIcon;
    public override bool IsColorless => false;
}

public sealed class DoremiRelicPool : CustomRelicPoolModel
{
    public override string BigEnergyIconPath => DoremySweet.EnergyIcon;
    public override string TextEnergyIconPath => DoremySweet.EnergyTextIcon;
    public override Color LabOutlineColor => DoremySweet.Indigo;
}

public sealed class DoremiPotionPool : CustomPotionPoolModel
{
    public override string BigEnergyIconPath => DoremySweet.EnergyIcon;
    public override string TextEnergyIconPath => DoremySweet.EnergyTextIcon;
    public override Color LabOutlineColor => DoremySweet.Indigo;
}
