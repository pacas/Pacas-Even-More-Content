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
        Elements.Setup();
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

    // У всего стихийного оружия одна подсказка. Popup Framework запоминает, что игрок её уже видел.
    static void OnCraft(Thing product, Pawn worker)
    {
        if (worker?.Faction != Faction.OfPlayer || Elements.ForWeapon(product?.def) == null) return;
        TryShowTutorial(product.def);
    }

    internal static void TryShowTutorial(Def source)
    {
        try { show?.Invoke(source); }
        catch (Exception e) { Log.ErrorOnce("[PEMC] Tutorial failed: " + e, 714630); }
    }
}
