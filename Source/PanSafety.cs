using RimWorld;
using Verse;

namespace PEMC;

// Survival Tools выбирает самый большой множитель, и любой положительный бонус перебьёт ноль.
// Поэтому для сковороды обнуляем шанс отравления отдельно.
public class PanSafety : StatPart
{
    static bool HasPan(StatRequest req)
    {
        if (!req.HasThing || req.Thing is not Pawn pawn) return false;
        if (pawn.equipment?.Primary?.def.defName == "PEMC_Tool_Pan") return true;
        if (pawn.inventory == null) return false;
        foreach (var item in pawn.inventory.innerContainer)
            if (item.def.defName == "PEMC_Tool_Pan") return true;
        return false;
    }

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (HasPan(req)) val = 0;
    }
    public override string ExplanationPart(StatRequest req) =>
        HasPan(req) ? DefDatabase<ThingDef>.GetNamed("PEMC_Tool_Pan").LabelCap + " ×0%" : null;
}
