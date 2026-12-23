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
using UnityEngine;

namespace FTKTargetEntityFilter.Core
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.eyelocal.ftk.targetentityfilter";
        public const string PluginName = "FTK Target Entity Filter";
        public const string PluginVersion = "1.1.0";

        public static ManualLogSource Log { get; private set; }
        public static ModConfig ModCfg { get; private set; }
        public static LocalizationManager L10n { get; private set; }
        public static FilterRules Rules { get; private set; }
        public static DiagnosticTelemetry Telemetry { get; private set; }
        public static PortraitReplacementService PortraitService { get; private set; }
        public static IVisualSafetyStrategy VisualStrategy { get; private set; }
        public static ISpawnReplacementStrategy SpawnStrategy { get; private set; }

        private static Plugin _instance;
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

        public static int ReloadConfigurationAndRefreshScene()
        {
            try
            {
                if (_instance != null)
                {
                    _instance.Config.Reload();
                }

                Rules?.Reload();
                SpawnStrategy?.ClearCache();
                VisualStrategy?.InvalidateMaterialCache();
                return RefreshActiveSceneVisuals(true);
            }
            catch (Exception ex)
            {
                Log?.LogWarning("[TestToolkit] Reload error: " + ex.Message);
                return 0;
            }
        }

        public static int RefreshActiveSceneVisuals(bool rebuildFiltered)
        {
            if (Rules == null || VisualStrategy == null) return 0;

            int affected = 0;
            try
            {
                MiniHexEnemy[] overworld = FindObjectsOfType<MiniHexEnemy>();
                for (int i = 0; i < overworld.Length; i++)
                {
                    MiniHexEnemy mhe = overworld[i];
                    if (mhe == null || mhe.m_AttachedObject == null) continue;

                    bool matched = Rules.ShouldFilterVisual(mhe.m_EnemyType) ||
                                   (mhe.m_EnemyCombat != null && Rules.ShouldFilterVisual(mhe.m_EnemyCombat.m_ID)) ||
                                   Rules.ShouldFilterAssetName(mhe.m_AttachedObject.name);

                    if (matched)
                    {
                        if (rebuildFiltered) VisualStrategy.RebuildPlaceholder(mhe.m_AttachedObject, true);
                        else VisualStrategy.ApplyVisualReplacement(mhe.m_AttachedObject, true);
                    }
                    else
                    {
                        VisualStrategy.RestoreOriginalVisuals(mhe.m_AttachedObject);
                    }
                    affected++;
                }

                EnemyDummy[] combat = FindObjectsOfType<EnemyDummy>();
                for (int i = 0; i < combat.Length; i++)
                {
                    EnemyDummy ed = combat[i];
                    if (ed == null || ed.m_EventListener == null) continue;

                    GameObject root = ed.m_EventListener.gameObject;
                    bool matched = Rules.ShouldFilterVisual(ed.m_EnemyType) ||
                                   Rules.ShouldFilterVisual(ed.m_Type) ||
                                   (ed.m_EnemyCombat != null && Rules.ShouldFilterVisual(ed.m_EnemyCombat.m_ID)) ||
                                   VisualStrategy.IsAvatarFiltered(ed.m_EventListener);

                    if (matched)
                    {
                        if (rebuildFiltered) VisualStrategy.RebuildPlaceholder(root, false);
                        else VisualStrategy.ApplyVisualReplacement(root, false);
                    }
                    else
                    {
                        VisualStrategy.RestoreOriginalVisuals(root);
                    }
                    affected++;
                }
            }
            catch (Exception ex)
            {
                Log?.LogWarning("[TestToolkit] Scene refresh error: " + ex.Message);
            }

            return affected;
        }

        private void Awake()
        {
            _instance = this;
            Log = Logger;
            try
            {
                string pluginDir = Path.GetDirectoryName(Info.Location) ?? Paths.PluginPath;
                string localesDir = Path.Combine(pluginDir, "locales");
                string rulesDir = Path.Combine(pluginDir, "rules");

                LocalizationManager l10n;
                ModCfg = new ModConfig(Config, localesDir, out l10n);
                L10n = l10n;
                Telemetry = new DiagnosticTelemetry();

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

                GameObject overlayHost = new GameObject("FTKTargetEntityFilter_TestOverlay");
                DontDestroyOnLoad(overlayHost);
                overlayHost.AddComponent<InGameTestOverlay>();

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
                Log.LogInfo(L10n.Get("log.test.hotkeys"));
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
