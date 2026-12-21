using RimWorld;
using Verse;
using System.Collections.Generic;

namespace PEMC;

// Храним ID двери и срок действия смазки, чтобы не проверять все двери каждый тик.
public class OilTimers : MapComponent
{
    Dictionary<int,int> until = new();
    public OilTimers(Map map) : base(map) { }
    public override void ExposeData()
    {
        Scribe_Collections.Look(ref until, "pemcOilTimers", LookMode.Value, LookMode.Value);
        until ??= new();
    }
    public void Oil(Thing t) => until[t.thingIDNumber] = Find.TickManager.TicksGame + 30000;
    public bool Active(Thing t) => until.TryGetValue(t.thingIDNumber, out int end) && end > Find.TickManager.TicksGame;
    public override void MapComponentTick()
    {
        if (until.Count == 0 || Find.TickManager.TicksGame % 60000 != 0) return;
        foreach (var id in new List<int>(until.Keys))
            if (until[id] <= Find.TickManager.TicksGame) until.Remove(id);
    }
}

public class OilSpeed : StatPart
{
    static bool Active(StatRequest req) => req.HasThing && req.Thing.Spawned &&
        req.Thing.Map.GetComponent<OilTimers>()?.Active(req.Thing) == true;
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (Active(req)) val *= 1.25f;
    }
    public override string ExplanationPart(StatRequest req) => Active(req) ? "WD-400 ×125%" : null;
}

public class OilSpray : DamageWorker_Extinguish
{
    public override DamageResult Apply(DamageInfo dinfo, Thing victim)
    {
        if (victim.Destroyed) return new DamageResult();
        if (victim.Spawned && victim is Building_Door)
            victim.Map.GetComponent<OilTimers>().Oil(victim);
        if (victim is not Pawn p) return base.Apply(dinfo, victim);
        if (p.Dead) return new DamageResult();
        if (p.GetAttachment(ThingDefOf.Fire) is Fire fire)
            base.Apply(dinfo, fire);
        HealthUtility.AdjustSeverity(p, Effects.LubricantSoaked, .85f);
        if (p.Spawned && !p.Downed && Rand.Chance(.25f)) p.stances?.stunner.StunFor(60, dinfo.Instigator);
        return new DamageResult();
    }
}
