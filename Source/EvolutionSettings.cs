using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using IsekaiCreatures.Evolution;
using IsekaiLeveling.MobRanking;
using Verse;

namespace OMW_IsekaiCreaturesEvolutionPatch;

public enum EvolutionHediffMode
{
    HediffsAll,
    HediffsGood,
    HediffsCustom
}

public class EvolutionSettings : ModSettings
{
    public bool debugLogging = true;
    public EvolutionHediffMode hediffMode = EvolutionHediffMode.HediffsCustom;
    public List<string> customList = new();
    public bool customBadHediffsInitialized;

    public bool ShouldCopy(HediffDef def)
    {
        if (hediffMode == EvolutionHediffMode.HediffsAll) return true;
        if (hediffMode == EvolutionHediffMode.HediffsGood) return !def.isBad;
        foreach (HediffEvolutionCopyRuleDef rule in DefDatabase<HediffEvolutionCopyRuleDef>.AllDefsListForReading)
            if (rule.copy != null && rule.copy.Contains(def)) return true;

        foreach (HediffEvolutionCopyRuleDef rule in DefDatabase<HediffEvolutionCopyRuleDef>.AllDefsListForReading)
            if (rule.dontcopy != null && rule.dontcopy.Contains(def)) return false;

        if (customList.Contains(def.defName)) return false;
        return true;
    }

    public void InitializeCustomBadHediffs()
    {
        if (customBadHediffsInitialized) return;
        ResetCustomListToDefault();
    }

    public void ResetCustomListToDefault()
    {
        customList.Clear();
        foreach (HediffDef def in DefDatabase<HediffDef>.AllDefsListForReading)
            if (def.isBad && !customList.Contains(def.defName))
                customList.Add(def.defName);
        customBadHediffsInitialized = true;
    }

    public void SetCopyEnabled(HediffDef def, bool enabled)
    {
        if (hediffMode != EvolutionHediffMode.HediffsCustom) return;
        if (enabled) customList.RemoveAll(x => x == def.defName);
        else if (!customList.Contains(def.defName)) customList.Add(def.defName);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref debugLogging, "debugLogging", true);
        Scribe_Values.Look(ref hediffMode, "hediffMode", EvolutionHediffMode.HediffsCustom);
        Scribe_Values.Look(ref customBadHediffsInitialized, "customDefaultsInitialized", false);
        Scribe_Collections.Look(ref customList, "customList", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && customList == null)
            customList = new List<string>();
    }
}

public class HediffEvolutionCopyRuleDef : Def
{
    public List<HediffDef> copy = new();
    public List<HediffDef> dontcopy = new();
}

[StaticConstructorOnStartup]
public static class EvolutionHediffTransfer
{
    static EvolutionHediffTransfer()
    {
        var harmony = new Harmony("oldmanwhistler.IsekaiCreaturesEvolutionPatch");
        var evolve = AccessTools.Method(typeof(IsekaiCreatureEvolution), "Evolve");
        if (evolve != null)
            harmony.Patch(evolve,
                prefix: new HarmonyMethod(typeof(EvolutionHediffTransfer), nameof(EvolvePrefix)),
                postfix: new HarmonyMethod(typeof(EvolutionHediffTransfer), nameof(EvolvePostfix)));
        else
            Log.Warning("[Isekai evolution patch] Could not find IsekaiCreatureEvolution.Evolve; hediff transfer patch was not applied.");
    }

    private struct EvolutionContext
    {
        public Map? map;
        public IntVec3 position;
    }

    private static void EvolvePrefix(Pawn old, out EvolutionContext __state)
    {
        __state = new EvolutionContext { map = old?.MapHeld, position = old?.PositionHeld ?? IntVec3.Invalid };
    }

    private static void EvolvePostfix(Pawn old, string toDefName, EvolutionContext __state)
    {
        Map? map = __state.map;
        IntVec3 position = __state.position;
        if (old == null || map == null || !position.IsValid) return;
        PawnKindDef target = DefDatabase<PawnKindDef>.GetNamedSilentFail(toDefName);
        if (target == null) return;
        foreach (Pawn candidate in map.mapPawns.AllPawnsSpawned)
            if (candidate != old && candidate.Position == position && candidate.kindDef == target)
            {
                MoveHediffs(old, candidate);
                return;
            }
    }

    private static void MoveHediffs(Pawn original, Pawn evolved)
    {
        if (original?.health?.hediffSet == null || evolved?.health == null) return;
        EvolutionSettings settings = OMW_IsekaiCreaturesEvolutionPatchMod.Instance.Settings;
        List<Hediff> sources = new(original.health.hediffSet.hediffs);
        if (settings.debugLogging)
            Log.Message($"[Isekai evolution patch] {original.LabelShort} -> {evolved.LabelShort}: {sources.Count} hediff(s) found.");

        foreach (Hediff source in sources)
        {
            if (source?.def == null) continue;
            bool allowed = settings.ShouldCopy(source.def);
            if (settings.debugLogging)
                Log.Message($"[Isekai evolution patch] {(allowed ? "moving" : "leaving (disabled by settings)")} {source.def.defName} on {source.Part?.Label ?? "whole pawn"}; severity={source.Severity}; source={source.ToString()}");
            if (!allowed) continue;

            BodyPartRecord? part = null;
            if (source.Part != null)
                part = evolved.RaceProps.body.AllParts.FirstOrDefault(p => p.def == source.Part.def && p.Label == source.Part.Label)
                    ?? evolved.RaceProps.body.AllParts.FirstOrDefault(p => p.def == source.Part.def);

            // Transfer the existing instance rather than making a fresh hediff: its severity,
            // stage-related state, comps, and permanent-injury flag all travel with it.
            original.health.RemoveHediff(source);
            evolved.health.AddHediff(source, part);
            if (settings.debugLogging)
                Log.Message($"[Isekai evolution patch] moved {source.def.defName} to {evolved.LabelShort}; severity={source.Severity}.");
        }
    }
}

[StaticConstructorOnStartup]
public static class EvolutionDevRankGizmo
{
    static EvolutionDevRankGizmo()
    {
        var harmony = new Harmony("oldmanwhistler.IsekaiCreaturesEvolutionPatch.DevRankGizmo");
        var getGizmos = AccessTools.Method(typeof(Pawn), nameof(Pawn.GetGizmos));
        if (getGizmos != null)
            harmony.Patch(getGizmos, postfix: new HarmonyMethod(typeof(EvolutionDevRankGizmo), nameof(GetGizmosPostfix)));
        else
            Log.Warning("[Isekai evolution patch] Could not find Pawn.GetGizmos; dev rank gizmo was not installed.");
    }

    private static IEnumerable<Gizmo> GetGizmosPostfix(IEnumerable<Gizmo> __result, Pawn __instance)
    {
        foreach (Gizmo gizmo in __result)
            yield return gizmo;

        if (!Prefs.DevMode || __instance == null || !__instance.Drafted ||
            __instance.def?.defName == null ||
            !IsekaiCreatureEvolution.Chain.ContainsKey(__instance.def.defName))
            yield break;

        yield return new Command_Action
        {
            defaultLabel = "IsekaiEvolution.DevGrantRankXP".Translate(),
            action = () => __instance.GetComp<MobRankComponent>()?.GainXP(10000, "Dev mode")
        };
    }
}
