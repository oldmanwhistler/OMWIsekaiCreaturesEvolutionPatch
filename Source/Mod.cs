using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using RimWorld;
using Verse;

namespace OMW_IsekaiCreaturesEvolutionPatch
{
    public class OMW_IsekaiCreaturesEvolutionPatchMod : Mod
    {
        public static OMW_IsekaiCreaturesEvolutionPatchMod Instance { get; private set; } = null!;
        public EvolutionSettings Settings { get; }

        public OMW_IsekaiCreaturesEvolutionPatchMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<EvolutionSettings>();
        }

        public override string SettingsCategory() => "IsekaiEvolution.SettingsTitle".Translate();

        public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
        {
            Listing_Standard listing = new();
            listing.Begin(inRect);
            listing.CheckboxLabeled("IsekaiEvolution.DebugLogging".Translate(), ref Settings.debugLogging,
                "IsekaiEvolution.DebugLoggingTooltip".Translate());
            listing.GapLine();
            listing.Label("IsekaiEvolution.HediffCopyInstructions".Translate());
            listing.Gap(6f);
            listing.End();

            UnityEngine.Rect scrollRect = new(inRect.x, inRect.y + 92f, inRect.width, inRect.height - 132f);
            UnityEngine.Rect viewRect = new(0f, 0f, scrollRect.width - 20f, 50000f);
            Widgets.BeginScrollView(scrollRect, ref scrollPosition, viewRect);
            Listing_Standard rows = new();
            rows.Begin(viewRect);
            foreach (var group in DefDatabase<HediffDef>.AllDefsListForReading
                         .OrderBy(d => d.modContentPack?.Name ?? "Unknown", System.StringComparer.OrdinalIgnoreCase)
                         .ThenBy(d => d.label, System.StringComparer.OrdinalIgnoreCase)
                         .GroupBy(d => d.modContentPack?.Name ?? "Unknown", System.StringComparer.OrdinalIgnoreCase))
            {
                rows.Label(group.Key);
                rows.GapLine(4f);
                foreach (HediffDef def in group)
                {
                    bool enabled = Settings.ShouldCopy(def);
                    bool next = enabled;
                    UnityEngine.Rect row = rows.GetRect(28f);
                    Widgets.CheckboxLabeled(row, def.LabelCap + " (" + def.defName + ")", ref next);
                    if (next != enabled) Settings.SetCopyEnabled(def, next);
                    string fullInfo = def.defName + "\n\n" + def.description + "\n\n" +
                        "Class: " + def.hediffClass.FullName + "\n" +
                        "Description: " + (def.descriptionShort ?? "") + "\n" +
                        "Inspect: " + (def.inspectString ?? "") + "\n" +
                        "Extra tooltip: " + (def.extraTooltip ?? "") + "\n" +
                        "Override tooltip: " + (def.overrideTooltip ?? "");
                    TooltipHandler.TipRegion(row, fullInfo);
                }
                rows.Gap(8f);
            }
            rows.End();
            Widgets.EndScrollView();

            UnityEngine.Rect exportRect = new(inRect.x, inRect.yMax - 34f, inRect.width, 30f);
            if (Widgets.ButtonText(exportRect, "IsekaiEvolution.ExportBlacklist".Translate()))
                ExportBlacklist();
        }

        private void ExportBlacklist()
        {
            HediffDef[] disabled = DefDatabase<HediffDef>.AllDefsListForReading
                .Where(def => !Settings.ShouldCopy(def))
                .OrderBy(def => def.defName, System.StringComparer.OrdinalIgnoreCase)
                .ToArray();
            StringBuilder xml = new();
            xml.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            xml.AppendLine("<Defs>");
            xml.AppendLine("  <OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>");
            xml.AppendLine("    <defName>ExportedEvolutionHediffBlacklist</defName>");
            xml.AppendLine("    <copy>false</copy>");
            xml.AppendLine("    <hediffs>");
            foreach (HediffDef def in disabled)
            {
                string packageId = def.modContentPack?.PackageId ?? string.Empty;
                string requirement = def.modContentPack == null || def.modContentPack.IsCoreMod || string.IsNullOrWhiteSpace(packageId)
                    ? string.Empty
                    : " MayRequire=\"" + SecurityElement.Escape(packageId) + "\"";
                xml.AppendLine("      <li" + requirement + ">" + SecurityElement.Escape(def.defName) + "</li>");
            }
            xml.AppendLine("    </hediffs>");
            xml.AppendLine("  </OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>");
            xml.AppendLine("</Defs>");

            Directory.CreateDirectory(GenFilePaths.ConfigFolderPath);
            string path = Path.Combine(GenFilePaths.ConfigFolderPath, "IsekaiEvolutionHediffBlacklist.xml");
            File.WriteAllText(path, xml.ToString(), Encoding.UTF8);
            WriteSettings();
            Messages.Message("IsekaiEvolution.ExportComplete".Translate(path), MessageTypeDefOf.PositiveEvent, false);
        }

        private static UnityEngine.Vector2 scrollPosition;
    }
}
