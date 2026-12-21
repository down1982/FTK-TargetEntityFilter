using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using FTKTargetEntityFilter.Core.Config;
using FTKTargetEntityFilter.Core.Interfaces;
using FTKTargetEntityFilter.Core.Localization;
using FTKTargetEntityFilter.Core.Rules;
using FTKTargetEntityFilter.Core.Services;
using HarmonyLib;

namespace FTKTargetEntityFilter.Core
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.eyelocal.ftk.targetentityfilter";
        public const string PluginName = "FTK Target Entity Filter";
        public const string PluginVersion = "1.0.0";

        public static ManualLogSource Log { get; private set; }
        public static ModConfig ModCfg { get; private set; }
        public static LocalizationManager L10n { get; private set; }
        public static FilterRules Rules { get; private set; }
        public static PortraitReplacementService PortraitService { get; private set; }
        public static IVisualSafetyStrategy VisualStrategy { get; private set; }
        public static ISpawnReplacementStrategy SpawnStrategy { get; private set; }

        private Harmony _harmony;

        public static void RegisterSpawnStrategy(ISpawnReplacementStrategy strategy)
        {
            SpawnStrategy = strategy;
        }

        public static void RegisterVisualStrategy(IVisualSafetyStrategy strategy)
        {
            if (strategy != null)
            {
                VisualStrategy = strategy;
            }
        }

        private void Awake()
        {
            Log = Logger;
            try
            {
                string pluginDir = Path.GetDirectoryName(Info.Location) ?? Paths.PluginPath;
                string localesDir = Path.Combine(pluginDir, "locales");
                string rulesDir = Path.Combine(pluginDir, "rules");

                LocalizationManager l10n;
                ModCfg = new ModConfig(Config, localesDir, out l10n);
                L10n = l10n;

                var rulePacks = RulePackLoader.LoadAll(rulesDir);
                if (rulePacks.Count == 0)
                {
                    Log.LogWarning(L10n.Format("log.core.rulepack_missing", rulesDir));
                }

                Rules = new FilterRules(ModCfg, rulePacks);
                VisualStrategy = new VisualReplacementService(ModCfg, Rules);
                PortraitService = new PortraitReplacementService(ModCfg);

                _harmony = new Harmony(PluginGuid);
                _harmony.PatchAll(typeof(Plugin).Assembly);

                Log.LogInfo(L10n.Format(
                    "log.core.loaded",
                    L10n.Get("mod.name"),
                    PluginVersion,
                    L10n.ActiveLocale,
                    ModCfg.Enabled.Value,
                    Rules.LoadedRulePackCount,
                    Rules.SpawnReplaceRuleCount,
                    Rules.VisualFilterRuleCount,
                    Rules.AssetPrefixRuleCount,
                    Rules.TalkingHeadRuleCount));
            }
            catch (Exception ex)
            {
                Log.LogError("Failed to initialize " + PluginName + ": " + ex);
            }
        }

        private void OnDestroy()
        {
            try
            {
                _harmony?.UnpatchSelf();
            }
            catch (Exception ex)
            {
                Log?.LogWarning("Error while unpatching " + PluginName + ": " + ex.Message);
            }
        }
    }
}
