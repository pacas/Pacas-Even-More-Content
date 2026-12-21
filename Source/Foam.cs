using RimWorld;
using Verse;

namespace PEMC;

public class FoamProperties : CompProperties
{
    public FoamProperties() => compClass = typeof(Foam);
}

public class Foam : ThingComp
{
    const float Cost = 5f;
    CompRefuelable Tank => parent.GetComp<CompRefuelable>();
    public bool Ready => parent.Spawned && Tank.Fuel >= Cost;

    public override void CompTick()
    {
        if (!parent.IsHashIntervalTick(60) || !Ready) return;
        var map = parent.Map;
        foreach (var cell in GenRadial.RadialCellsAround(parent.Position, 3f, true))
        {
            if (!cell.InBounds(map) || cell.GetFirstThing(map, ThingDefOf.Fire) == null ||
                !GenSight.LineOfSight(parent.Position, cell, map, true)) continue;
            Spray();
            break;
        }
    }

    public void Spray()
    {
        if (!Ready) return;
        Tank.ConsumeFuel(Cost);
        GenExplosion.DoExplosion(parent.Position, parent.Map, 4f, DamageDefOf.Extinguish, parent,
            postExplosionSpawnThingDef: ThingDefOf.Filth_FireFoam, postExplosionSpawnChance: 1f,
            postExplosionSpawnThingCount: 1);
    }
}

public class TriggerFoam : CompUseEffect
{
    public override AcceptanceReport CanBeUsedBy(Pawn p) =>
        parent.GetComp<Foam>().Ready ? AcceptanceReport.WasAccepted : new AcceptanceReport("PEMC_NoFoam".Translate());
    public override void DoEffect(Pawn p) => parent.GetComp<Foam>().Spray();
}
