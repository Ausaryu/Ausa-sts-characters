using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace Doremi;

[ModInitializer(nameof(Initialize))]
public static class DoremiMod
{
    public const string Id = "Doremi";

    /// <summary>Préfixe ajouté par BaseLib à tous nos identifiants (espace de noms racine).</summary>
    public const string Prefix = "DOREMI-";

    public static void Initialize()
    {
        new Harmony(Id).PatchAll(Assembly.GetExecutingAssembly());
        Core.DreamPileButton.Register();
        Log.Info($"[{Id}] loaded");
    }
}
