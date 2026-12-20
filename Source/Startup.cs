using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PEMC;

[StaticConstructorOnStartup]
public static class Startup
{
    static readonly Action<Def> show;
    static Startup()
    {
        Gym.Setup();
        var harmony = new Harmony("hmc.pacas.evenmorecontent");
        harmony.PatchAll(typeof(Startup).Assembly);
        if (!ModsConfig.IsActive("ferny.PopupFramework")) return;
        var type = AccessTools.TypeByName("PopupFramework.PopupUtility");
        var method = type == null ? null : AccessTools.Method(type, "TryShowPopup", new[] { typeof(Def) });
        if (method == null)
        {
            Log.Warning("[PEMC] Popup Framework tutorial unavailable.");
            return;
        }
        show = (Action<Def>)method.CreateDelegate(typeof(Action<Def>));
        harmony.Patch(AccessTools.Method(typeof(GenRecipe), "PostProcessProduct"),
            postfix: new HarmonyMethod(typeof(Startup), nameof(OnCraft)));
    }

    // У всех шести видов оружия одна подсказка. Popup Framework запоминает, что игрок её уже видел.
    static void OnCraft(Thing __0, Pawn __2)
    {
        if (__2?.Faction != Faction.OfPlayer || __0?.def.defName is not
            ("PEMC_FlameGreatSword" or "PEMC_FlameKatana" or "PEMC_FlameSpear" or
             "PEMC_FrostGreataxe" or "PEMC_FrostDagger" or "PEMC_FrostRapier")) return;
        TryShowTutorial(__0.def);
    }

    internal static void TryShowTutorial(Def source)
    {
        try { show?.Invoke(source); }
        catch (Exception e) { Log.ErrorOnce("[PEMC] Tutorial failed: " + e, 714630); }
    }
}
