using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PEMC.Workers;

public abstract class SummonWorker : RitualAttachableOutcomeEffectWorker
{
    protected abstract string IncidentName { get; }
    protected abstract string FailureKey { get; }

    public override void Apply(Dictionary<Pawn, int> totalPresence, LordJob_Ritual jobRitual,
        RitualOutcomePossibility outcome, out string extraOutcomeDesc, ref LookTargets letterLookTargets)
    {
        var map = jobRitual?.Map;
        var incident = DefDatabase<IncidentDef>.GetNamedSilentFail(IncidentName);
        if (map == null || incident == null || outcome == null ||
            !Find.Storyteller.TryFire(new FiringIncident(incident, null, new IncidentParms { target = map }), false))
        {
            extraOutcomeDesc = FailureKey.Translate();
            return;
        }
        extraOutcomeDesc = def.letterInfoText;
    }
}
