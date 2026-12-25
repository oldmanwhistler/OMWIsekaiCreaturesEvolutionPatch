using System.Collections.Generic;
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
            float tabWidth = inRect.width / 3f;
            string[] tabLabels = { "IsekaiEvolution.TabControls".Translate(), "IsekaiEvolution.TabBadHediffs".Translate(), "IsekaiEvolution.TabGoodHediffs".Translate() };
            for (int i = 0; i < tabLabels.Length; i++)
            {
                UnityEngine.Rect tabRect = new(inRect.x + i * tabWidth, inRect.y, tabWidth - 4f, 30f);
                if (Widgets.ButtonText(tabRect, tabLabels[i])) activeTab = i;
            }

            UnityEngine.Rect contentRect = new(inRect.x, inRect.y + 38f, inRect.width, inRect.height - 38f);
            if (activeTab == 0)
            {
                Listing_Standard controls = new();
                controls.Begin(contentRect);
                UnityEngine.Rect modeRect = controls.GetRect(30f);
                string modeLabel = Settings.hediffMode switch
                {
                    EvolutionHediffMode.HediffsAll => "IsekaiEvolution.ModeAll".Translate().ToString(),
                    EvolutionHediffMode.HediffsGood => "IsekaiEvolution.ModeGood".Translate().ToString(),
                    _ => "IsekaiEvolution.ModeCustom".Translate().ToString()
                };
                if (Widgets.ButtonText(modeRect, modeLabel))
                {
                    List<FloatMenuOption> options = new()
                    {
                        new FloatMenuOption("IsekaiEvolution.ModeAll".Translate(), () => Settings.hediffMode = EvolutionHediffMode.HediffsAll),
                        new FloatMenuOption("IsekaiEvolution.ModeGood".Translate(), () => Settings.hediffMode = EvolutionHediffMode.HediffsGood),
                        new FloatMenuOption("IsekaiEvolution.ModeCustom".Translate(), () => Settings.hediffMode = EvolutionHediffMode.HediffsCustom)
                    };
                    Find.WindowStack.Add(new FloatMenu(options));
                }
                controls.Gap(8f);
                controls.CheckboxLabeled("IsekaiEvolution.DebugLogging".Translate(), ref Settings.debugLogging,
                    "IsekaiEvolution.DebugLoggingTooltip".Translate());
                controls.GapLine();
                controls.Label("IsekaiEvolution.HediffCopyInstructions".Translate());
                controls.Gap(12f);
                UnityEngine.Rect exportRect = controls.GetRect(30f);
                if (Widgets.ButtonText(exportRect, "IsekaiEvolution.ExportBlacklist".Translate()))
                    ExportBlacklist();
                controls.End();
                return;
            }

            Listing_Standard hediffIntro = new();
            hediffIntro.Begin(contentRect);
            string explanationKey = Settings.hediffMode == EvolutionHediffMode.HediffsCustom
                ? "IsekaiEvolution.HediffCustomExplanation"
                : activeTab == 1 && Settings.hediffMode == EvolutionHediffMode.HediffsGood
                    ? "IsekaiEvolution.BadHediffsGoodExplanation"
                    : "IsekaiEvolution.HediffKeptExplanation";
            hediffIntro.Label(explanationKey.Translate());
            hediffIntro.End();
            UnityEngine.Rect scrollRect = new(inRect.x, contentRect.y + 32f, contentRect.width, contentRect.height - 32f);
            UnityEngine.Rect viewRect = new(0f, 0f, scrollRect.width - 20f, 50000f);
            Widgets.BeginScrollView(scrollRect, ref scrollPosition, viewRect);
            Listing_Standard rows = new();
            rows.Begin(viewRect);
            bool showBad = activeTab == 1;
            foreach (var group in DefDatabase<HediffDef>.AllDefsListForReading
                         .Where(d => d.isBad == showBad)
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
                    Widgets.CheckboxLabeled(row, def.LabelCap + " (" + def.defName + ")", ref next,
                        Settings.hediffMode != EvolutionHediffMode.HediffsCustom);
                    if (Settings.hediffMode == EvolutionHediffMode.HediffsCustom && next != enabled)
                        Settings.SetCopyEnabled(def, next);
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
        private static int activeTab;
    }
}
