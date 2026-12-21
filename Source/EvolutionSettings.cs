using System.Collections.Generic;
using System.Linq;
using IsekaiCreatures.Evolution;
using Verse;

namespace OMW_IsekaiCreaturesEvolutionPatch;

public class EvolutionSettings : ModSettings
{
    public bool debugLogging = true;
    public List<string> blacklistedHediffs = new();

    public bool ShouldCopy(HediffDef def)
    {
        if (blacklistedHediffs.Contains(def.defName)) return false;
        foreach (HediffEvolutionCopyRuleDef rule in DefDatabase<HediffEvolutionCopyRuleDef>.AllDefsListForReading)
            if (rule.copy == false && rule.hediffs != null && rule.hediffs.Contains(def)) return false;
        return true;
    }

    public void SetCopyEnabled(HediffDef def, bool enabled)
    {
        if (enabled) blacklistedHediffs.RemoveAll(x => x == def.defName);
        else if (!blacklistedHediffs.Contains(def.defName)) blacklistedHediffs.Add(def.defName);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref debugLogging, "debugLogging", true);
        Scribe_Collections.Look(ref blacklistedHediffs, "blacklistedHediffs", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && blacklistedHediffs == null)
            blacklistedHediffs = new List<string>();
    }
}

public class HediffEvolutionCopyRuleDef : Def
{
    public required List<HediffDef> hediffs;
    public bool copy = true;
}

[StaticConstructorOnStartup]
public static class EvolutionHediffTransfer
{
    static EvolutionHediffTransfer() => IsekaiCreatureEvolution.Evolved += CopyHediffs;

    private static void CopyHediffs(Pawn original, Pawn evolved)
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
                Log.Message($"[Isekai evolution patch] {(allowed ? "copying" : "skipping (blacklisted)")} {source.def.defName} on {source.Part?.Label ?? "whole pawn"}; severity={source.Severity}; source={source.ToString()}");
            if (!allowed) continue;

            BodyPartRecord? part = null;
            if (source.Part != null)
                part = evolved.RaceProps.body.AllParts.FirstOrDefault(p => p.def == source.Part.def && p.Label == source.Part.Label)
                    ?? evolved.RaceProps.body.AllParts.FirstOrDefault(p => p.def == source.Part.def);

            Hediff copy = evolved.health.AddHediff(source.def, part);
            if (copy == null) continue;
            copy.Severity = source.Severity;
            HediffComp_GetsPermanent srcPermanent = source.TryGetComp<HediffComp_GetsPermanent>();
            HediffComp_GetsPermanent dstPermanent = copy.TryGetComp<HediffComp_GetsPermanent>();
            if (srcPermanent != null && dstPermanent != null) dstPermanent.IsPermanent = srcPermanent.IsPermanent;
            if (settings.debugLogging)
                Log.Message($"[Isekai evolution patch] copied {source.def.defName} to {evolved.LabelShort}; severity={copy.Severity}.");
        }
    }
}
