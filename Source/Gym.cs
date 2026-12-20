using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PEMC;

// Дни считаем с начала партии. Загрузка сохранения и смена сложности цикл не сбивают.
[HarmonyPatch(typeof(Storyteller), "MakeIncidentsForInterval", new[] { typeof(StorytellerComp), typeof(List<IIncidentTarget>) })]
static class Gym
{
    internal const int Day = 60000;
    internal static int Phase(int ticks) => (ticks % (7 * Day)) / (3 * Day);
    static readonly Dictionary<StorytellerCompProperties,int> phases = new();
    static StorytellerDef gym;

    internal static void Setup()
    {
        gym = DefDatabase<StorytellerDef>.GetNamed("PEMC_Gym");
        // Вступление, задания, болезни, события фракций и триггеры у обоих ведущих общие.
        // По очереди включаем только основные генераторы событий. Свой RandomMain у Gym работает на седьмой день.
        foreach (var prop in gym.comps.OfType<StorytellerCompProperties_RandomMain>())
            phases[prop] = 2;
        foreach (var id in new[] { "PEMC_Billy", "PEMC_Van" })
        {
            var def = DefDatabase<StorytellerDef>.GetNamed(id);
            foreach (var prop in def.comps)
            {
                if (prop is not (StorytellerCompProperties_OnOffCycle or StorytellerCompProperties_ThreatsGenerator
                    or StorytellerCompProperties_RandomMain or StorytellerCompProperties_ShipChunkDrop)) continue;
                phases[prop] = id == "PEMC_Billy" ? 0 : 1;
                gym.comps.Add(prop);
            }
        }
    }

    static bool Prefix(Storyteller __instance, StorytellerComp comp, ref IEnumerable<FiringIncident> __result)
    {
        if (__instance.def != gym || !phases.TryGetValue(comp.props, out int group)) return true;
        int phase = Phase(Find.TickManager.TicksGame);
        // В финале Билли работает по расписанию. Вместо обычного генератора Вана включаем ускоренный RandomMain из Gym.
        if (group == phase || phase == 2 && group == 0) return true;
        __result = Enumerable.Empty<FiringIncident>();
        return false;
    }
}

public class GymMessages : GameComponent
{
    int last = -1;
    public GymMessages(Game game) { }
    public override void ExposeData() => Scribe_Values.Look(ref last, "pemcLastRound", -1);
    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % 250 != 0) return;
        if (Find.Storyteller.def.defName != "PEMC_Gym") { last = -1; return; }
        int next = Gym.Phase(now);
        if (last == next) return;
        // При создании колонии подсказку показывает Popup Framework. В самой игре рассказчика меняют на другом экране, поэтому показываем её здесь.
        if (last == -1) Startup.TryShowTutorial(Find.Storyteller.def);
        last = next;
        Messages.Message(("PEMC_Round" + next).Translate(), MessageTypeDefOf.NeutralEvent, false);
    }
}
