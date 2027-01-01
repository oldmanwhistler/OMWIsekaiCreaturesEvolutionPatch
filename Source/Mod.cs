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
        private const float TabHeight = 30f;
        private const float TabGap = 4f;
        private const float ContentTopGap = 8f;
        private const float ExplanationHeight = 32f;
        private const float RowHeight = 28f;

        private static readonly string[] TabKeys =
        {
            "IsekaiEvolution.TabControls",
            "IsekaiEvolution.TabBadHediffs",
            "IsekaiEvolution.TabGoodHediffs"
        };

        private static UnityEngine.Vector2 hediffScrollPosition;
        private static int selectedTab;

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
            InitializeCustomDefaultsOnce();
            DrawTabs(inRect);

            UnityEngine.Rect contentRect = new(
                inRect.x,
                inRect.y + TabHeight + ContentTopGap,
                inRect.width,
                inRect.height - TabHeight - ContentTopGap);

            if (selectedTab == 0)
                DrawControlsTab(contentRect);
            else
                DrawHediffTab(contentRect, showBadHediffs: selectedTab == 1);
        }

        private void InitializeCustomDefaultsOnce()
        {
            if (Settings.customBadHediffsInitialized) return;
            Settings.InitializeCustomBadHediffs();
            WriteSettings();
        }

        private static void DrawTabs(UnityEngine.Rect inRect)
        {
            float tabWidth = (inRect.width - 2f * TabGap) / 3f;
            for (int i = 0; i < TabKeys.Length; i++)
            {
                UnityEngine.Rect tabRect = new(
                    inRect.x + i * (tabWidth + TabGap), inRect.y, tabWidth, TabHeight);
                if (Widgets.ButtonText(tabRect, TabKeys[i].Translate()))
                    selectedTab = i;
            }
        }

        private void DrawControlsTab(UnityEngine.Rect contentRect)
        {
            Listing_Standard listing = new();
            listing.Begin(contentRect);
            DrawModeSelector(listing);
           
            listing.GapLine();
            listing.Gap(8f);
            listing.CheckboxLabeled(
                "IsekaiEvolution.DebugLogging".Translate(),
                ref Settings.debugLogging,
                "IsekaiEvolution.DebugLoggingTooltip".Translate());
            listing.Gap(12f);

            listing.GapLine();
            UnityEngine.Rect resetRect = listing.GetRect(30f);
            if (Widgets.ButtonText(resetRect, "IsekaiEvolution.ResetCustomList".Translate()))
            {
                Settings.ResetCustomListToDefault();
                WriteSettings();
            }
            listing.Gap(6f);

            listing.GapLine();
            UnityEngine.Rect exportRect = listing.GetRect(30f);
            if (Widgets.ButtonText(exportRect, "IsekaiEvolution.ExportCustomList".Translate()))
                ExportHediffRules();
            listing.End();
        }

        private void DrawModeSelector(Listing_Standard listing)
        {
            listing.Gap(12f);
            listing.Label("IsekaiEvolution.HediffModeInstructions".Translate());
            UnityEngine.Rect modeRect = listing.GetRect(30f);
            string currentModeKey = Settings.hediffMode switch
            {
                EvolutionHediffMode.HediffsAll => "IsekaiEvolution.ModeAll",
                EvolutionHediffMode.HediffsGood => "IsekaiEvolution.ModeGood",
                _ => "IsekaiEvolution.ModeCustom"
            };

            if (!Widgets.ButtonText(modeRect, currentModeKey.Translate())) return;

            List<FloatMenuOption> options = new()
            {
                new FloatMenuOption("IsekaiEvolution.ModeAll".Translate(),
                    () => SetHediffMode(EvolutionHediffMode.HediffsAll)),
                new FloatMenuOption("IsekaiEvolution.ModeGood".Translate(),
                    () => SetHediffMode(EvolutionHediffMode.HediffsGood)),
                new FloatMenuOption("IsekaiEvolution.ModeCustom".Translate(),
                    () => SetHediffMode(EvolutionHediffMode.HediffsCustom))
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void SetHediffMode(EvolutionHediffMode mode)
        {
            Settings.hediffMode = mode;
            WriteSettings();
        }

        private void DrawHediffTab(UnityEngine.Rect contentRect, bool showBadHediffs)
        {
            Listing_Standard explanationListing = new();
            explanationListing.Begin(contentRect);
            explanationListing.Label(GetExplanationKey(showBadHediffs).Translate());
            explanationListing.End();

            UnityEngine.Rect listRect = new(
                contentRect.x,
                contentRect.y + ExplanationHeight,
                contentRect.width,
                contentRect.height - ExplanationHeight);
            UnityEngine.Rect viewRect = new(0f, 0f, listRect.width - 20f, 50000f);

            Widgets.BeginScrollView(listRect, ref hediffScrollPosition, viewRect);
            DrawHediffRows(viewRect, showBadHediffs);
            Widgets.EndScrollView();
        }

        private string GetExplanationKey(bool showBadHediffs)
        {
            if (Settings.hediffMode == EvolutionHediffMode.HediffsCustom)
                return "IsekaiEvolution.HediffCustomExplanation";
            if (showBadHediffs && Settings.hediffMode == EvolutionHediffMode.HediffsGood)
                return "IsekaiEvolution.BadHediffsGoodExplanation";
            return "IsekaiEvolution.HediffKeptExplanation";
        }

        private void DrawHediffRows(UnityEngine.Rect viewRect, bool showBadHediffs)
        {
            Listing_Standard listing = new();
            listing.Begin(viewRect);

            IEnumerable<HediffDef> defs = DefDatabase<HediffDef>.AllDefsListForReading
                .Where(def => def.isBad == showBadHediffs)
                .OrderBy(def => def.modContentPack?.Name ?? "IsekaiEvolution.UnknownMod".Translate().ToString(), System.StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, System.StringComparer.OrdinalIgnoreCase);

            foreach (IGrouping<string, HediffDef> group in defs.GroupBy(
                         def => def.modContentPack?.Name ?? "IsekaiEvolution.UnknownMod".Translate().ToString(),
                         System.StringComparer.OrdinalIgnoreCase))
            {
                listing.Label(group.Key);
                listing.GapLine(4f);
                foreach (HediffDef def in group)
                    DrawHediffRow(listing, def);
                listing.Gap(8f);
            }

            listing.End();
        }

        private void DrawHediffRow(Listing_Standard listing, HediffDef def)
        {
            bool copyEnabled = Settings.ShouldCopy(def);
            bool nextCopyEnabled = copyEnabled;
            UnityEngine.Rect rowRect = listing.GetRect(RowHeight);
            bool editingLocked = Settings.hediffMode != EvolutionHediffMode.HediffsCustom;

            Widgets.CheckboxLabeled(
                rowRect,
                def.LabelCap + " (" + def.defName + ")",
                ref nextCopyEnabled,
                editingLocked);

            if (!editingLocked && nextCopyEnabled != copyEnabled)
                Settings.SetCopyEnabled(def, nextCopyEnabled);

            TooltipHandler.TipRegion(rowRect, BuildHediffTooltip(def));
        }

        private static string BuildHediffTooltip(HediffDef def)
        {
            return def.defName + "\n\n" + def.description + "\n\n" +
                   "IsekaiEvolution.TooltipClass".Translate(def.hediffClass.FullName) + "\n" +
                   "IsekaiEvolution.TooltipDescription".Translate(def.descriptionShort ?? "") + "\n";
        }

        private static void AppendHediffList(StringBuilder xml, string listName, IEnumerable<HediffDef> defs)
        {
            xml.AppendLine("    <" + listName + ">");
            foreach (HediffDef def in defs)
            {
                string packageId = def.modContentPack?.PackageId ?? string.Empty;
                string requirement = def.modContentPack == null || def.modContentPack.IsCoreMod ||
                                     string.IsNullOrWhiteSpace(packageId)
                    ? string.Empty
                    : " MayRequire=\"" + SecurityElement.Escape(packageId) + "\"";
                xml.AppendLine("      <li" + requirement + ">" +
                               SecurityElement.Escape(def.defName) + "</li>");
            }
            xml.AppendLine("    </" + listName + ">");
        }

        private void ExportHediffRules()
        {
            HediffDef[] copyDefs = DefDatabase<HediffDef>.AllDefsListForReading
                .Where(def => def.isBad && Settings.ShouldCopy(def))
                .OrderBy(def => def.defName, System.StringComparer.OrdinalIgnoreCase)
                .ToArray();
            HediffDef[] dontCopyDefs = DefDatabase<HediffDef>.AllDefsListForReading
                .Where(def => !def.isBad && !Settings.ShouldCopy(def))
                .OrderBy(def => def.defName, System.StringComparer.OrdinalIgnoreCase)
                .ToArray();

            StringBuilder xml = new();
            xml.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            xml.AppendLine("<Defs>");
            xml.AppendLine("  <OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>");
            xml.AppendLine("    <defName>ExportedEvolutionCustomList</defName>");
            AppendHediffList(xml, "copy", copyDefs);
            AppendHediffList(xml, "dontcopy", dontCopyDefs);
            xml.AppendLine("  </OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>");
            xml.AppendLine("</Defs>");

            Directory.CreateDirectory(GenFilePaths.ConfigFolderPath);
            string path = Path.Combine(
                GenFilePaths.ConfigFolderPath, "IsekaiEvolutionCustomList.xml");
            File.WriteAllText(path, xml.ToString(), Encoding.UTF8);
            WriteSettings();
            Messages.Message(
                "IsekaiEvolution.ExportComplete".Translate(path),
                MessageTypeDefOf.PositiveEvent,
                historical: false);
        }
    }
}
