using System.Collections.Generic;
using System.Linq;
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
    const float ShockThreshold = .4f;
    static readonly Dictionary<ThingDef, ElementalWeaponExtension> weapons = new();

    internal static void Setup()
    {
        weapons.Clear();
        foreach (var def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            var ext = def.GetModExtension<ElementalWeaponExtension>();
            if (ext != null && !ext.ConfigErrors().Any()) weapons[def] = ext;
        }
    }

    internal static ElementalWeaponExtension ForWeapon(ThingDef def) =>
        def != null && weapons.TryGetValue(def, out var ext) ? ext : null;

    static void Prefix(ref DamageInfo dinfo, Thing thing, out ElementalWeaponExtension __state)
    {
        __state = null;
        if (thing is not Pawn pawn || !pawn.RaceProps.IsFlesh) return;
        if (dinfo.Def != DamageDefOf.Cut && dinfo.Def != DamageDefOf.Stab &&
            dinfo.Def.defName != "FireBurn" && dinfo.Def.defName != "FrostBurn") return;

        var ext = ForWeapon(dinfo.Weapon ?? (dinfo.Instigator as Pawn)?.equipment?.Primary?.def);
        if (ext == null) return;
        __state = ext;
        // Бонус к урону зависит от состояния цели до удара.
        float factor = ext.Multiplier(ext.burningDamageMultiplier != 1f && pawn.IsBurning(),
            ext.frozenDamageMultiplier != 1f ? Severity(pawn, Effects.FrostBurn) : 0f);
        if (factor != 1f) dinfo.SetAmount(dinfo.Amount * factor);
    }

    static float Severity(Pawn p, HediffDef def) => p.health.hediffSet.GetFirstHediffOfDef(def)?.Severity ?? 0f;

    static void Postfix(DamageInfo dinfo, Thing thing, DamageWorker.DamageResult __result, ElementalWeaponExtension __state)
    {
        if (__state == null || thing is not Pawn p || p.Dead || !p.Spawned || __result.totalDamageDealt <= 0) return;
        bool cold = __state.element == Element.Frost;
        var own = cold ? Effects.FrostBurn : Effects.FireBurn;
        var other = cold ? Effects.FireBurn : Effects.FrostBurn;
        float damage = __result.totalDamageDealt;
        float gain = damage * (.01f * __state.buildupMultiplier);
        HealthUtility.AdjustSeverity(p, own, gain);
        if (cold && Severity(p, own) >= __state.effectThreshold)
            HealthUtility.AdjustSeverity(p, HediffDefOf.Hypothermia, .025f);
        if (__state.igniteMinDamage >= 0f && damage >= __state.igniteMinDamage)
            p.TryAttachFire(__state.igniteSize, dinfo.Instigator);
        if (__state.disarmChance > 0f && Severity(p, own) >= __state.effectThreshold && !p.Downed &&
            p.equipment?.Primary is ThingWithComps primary && !primary.def.destroyOnDrop && Rand.Chance(__state.disarmChance))
            p.equipment.TryDropEquipment(primary, out _, p.Position, false);

        if (Severity(p, other) < ShockThreshold) return;
        HealthUtility.AdjustSeverity(p, other, -ShockThreshold);
        HealthUtility.AdjustSeverity(p, own, -gain * .5f);
        p.stances?.stunner.StunFor(90, dinfo.Instigator);
        // Шок наносит дробящий урон, поэтому сам себя повторно не вызовет.
        p.TakeDamage(new DamageInfo(DamageDefOf.Blunt, 10f, 0f, -1f, dinfo.Instigator));
    }
}
