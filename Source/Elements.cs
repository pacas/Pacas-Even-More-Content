using HarmonyLib;
using RimWorld;
using Verse;

namespace PEMC;

[DefOf]
public static class Effects
{
    public static HediffDef FrostBurn, FireBurn, LubricantSoaked;
}

// CE может выбрать обычный укол или порез вместо стихийной атаки тем же оружием.
// Эффект считаем по урону, который прошёл через броню. Отдельно проверять пешек каждый тик не нужно.
[HarmonyPatch(typeof(DamageWorker_AddInjury), nameof(DamageWorker_AddInjury.Apply))]
static class Elements
{
    internal static float Multiplier(string weapon, bool burning, float frost)
    {
        if (weapon == "PEMC_FlameKatana" && burning) return 1.35f;
        if (weapon == "PEMC_FrostGreataxe" && frost >= .4f) return 1.35f;
        return 1f;
    }

    static string Weapon(DamageInfo hit)
    {
        if (hit.Def != DamageDefOf.Cut && hit.Def != DamageDefOf.Stab &&
            hit.Def.defName != "FireBurn" && hit.Def.defName != "FrostBurn") return null;
        return hit.Weapon?.defName ?? (hit.Instigator as Pawn)?.equipment?.Primary?.def.defName;
    }

    static void Prefix(ref DamageInfo __0, Thing __1, out string __state)
    {
        __state = null;
        if (__1 is not Pawn pawn || !pawn.RaceProps.IsFlesh) return;
        string id = Weapon(__0);
        if (id is not ("PEMC_FlameGreatSword" or "PEMC_FlameKatana" or "PEMC_FlameSpear"
            or "PEMC_FrostGreataxe" or "PEMC_FrostDagger" or "PEMC_FrostRapier")) return;
        __state = id;
        float factor = Multiplier(id, id == "PEMC_FlameKatana" && pawn.IsBurning(),
            id == "PEMC_FrostGreataxe" ? Severity(pawn, Effects.FrostBurn) : 0f);
        if (factor != 1f) __0.SetAmount(__0.Amount * factor);
    }

    static float Severity(Pawn p, HediffDef def) => p.health.hediffSet.GetFirstHediffOfDef(def)?.Severity ?? 0f;

    static void Postfix(DamageInfo __0, Thing __1, DamageWorker.DamageResult __result, string __state)
    {
        if (__state == null || __1 is not Pawn p || p.Dead || !p.Spawned || __result.totalDamageDealt <= 0) return;
        bool cold = __state.StartsWith("PEMC_Frost", System.StringComparison.Ordinal);
        var own = cold ? Effects.FrostBurn : Effects.FireBurn;
        var other = cold ? Effects.FireBurn : Effects.FrostBurn;
        float damage = __result.totalDamageDealt;
        float gain = damage * (__state == "PEMC_FrostDagger" ? .02f : .01f);
        HealthUtility.AdjustSeverity(p, own, gain);
        if (cold && Severity(p, own) >= .4f)
            HealthUtility.AdjustSeverity(p, HediffDefOf.Hypothermia, .025f);
        if (__state == "PEMC_FlameGreatSword" && damage >= 20f)
            p.TryAttachFire(.3f, __0.Instigator);
        if (__state == "PEMC_FrostRapier" && Severity(p, own) >= .4f && !p.Downed &&
            p.equipment?.Primary is ThingWithComps primary && !primary.def.destroyOnDrop && Rand.Chance(.2f))
            p.equipment.TryDropEquipment(primary, out _, p.Position, false);

        if (Severity(p, other) < .4f) return;
        HealthUtility.AdjustSeverity(p, other, -.4f);
        HealthUtility.AdjustSeverity(p, own, -gain * .5f);
        p.stances?.stunner.StunFor(90, __0.Instigator);
        // Шок наносит дробящий урон, поэтому сам себя повторно не вызовет.
        p.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 10f, 0f, -1f, __0.Instigator));
    }
}
