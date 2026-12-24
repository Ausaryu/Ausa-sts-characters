using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace Momiji;

[ModInitializer(nameof(Initialize))]
public static class MomijiMod
{
    public const string Id = "Momiji";

    /// <summary>Préfixe ajouté par BaseLib à tous nos identifiants (espace de noms racine).</summary>
    public const string Prefix = "MOMIJI-";

    public static void Initialize()
    {
        new Harmony(Id).PatchAll(Assembly.GetExecutingAssembly());
        Log.Info($"[{Id}] loaded");
    }
}
