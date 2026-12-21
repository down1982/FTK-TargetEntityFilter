using System;
using BepInEx;
using FTKTargetEntityFilter.Core;
using HarmonyLib;

namespace FTKTargetEntityFilter.Variant.SpawnReplacement
{
    [BepInPlugin(VariantGuid, VariantName, VariantVersion)]
    [BepInDependency(Plugin.PluginGuid, BepInDependency.DependencyFlags.HardDependency)]
    public sealed class SpawnReplacementVariantPlugin : BaseUnityPlugin
    {
        public const string VariantGuid = "com.eyelocal.ftk.targetentityfilter.variant.spawnreplacement";
        public const string VariantName = "FTK Target Entity Filter - SpawnReplacement Variant";
        public const string VariantVersion = "1.0.0";

        private Harmony _harmony;

        private void Awake()
        {
            try
            {
                if (Plugin.ModCfg == null || Plugin.Rules == null)
                {
                    Logger.LogError("Core plugin did not initialize before SpawnReplacement variant.");
                    return;
                }

                var service = new SpawnReplacementService(Plugin.ModCfg, Plugin.Rules);
                Plugin.RegisterSpawnStrategy(service);

                _harmony = new Harmony(VariantGuid);
                _harmony.PatchAll(typeof(SpawnReplacementVariantPlugin).Assembly);

                string msg = Plugin.L10n != null
                    ? Plugin.L10n.Format("log.variant.spawn.loaded", VariantVersion, Plugin.Rules.SpawnReplaceRuleCount)
                    : "SpawnReplacement variant loaded.";
                Logger.LogInfo(msg);
            }
            catch (Exception ex)
            {
                Logger.LogError("Failed to initialize SpawnReplacement variant: " + ex);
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
                Logger.LogWarning("Error while unpatching SpawnReplacement variant: " + ex.Message);
            }
        }
    }
}
