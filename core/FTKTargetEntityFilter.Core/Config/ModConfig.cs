using BepInEx.Configuration;
using FTKTargetEntityFilter.Core.Localization;

namespace FTKTargetEntityFilter.Core.Config
{
    public sealed class ModConfig
    {
        // [General]
        public ConfigEntry<bool> Enabled { get; }
        public ConfigEntry<string> Language { get; }
        public ConfigEntry<bool> FilterOverworldModels { get; }
        public ConfigEntry<bool> FilterCombatModels { get; }
        public ConfigEntry<bool> FilterPortraitsAndUI { get; }
        public ConfigEntry<bool> IncludeHybridVariants { get; }
        public ConfigEntry<bool> IncludeThemedHumanoids { get; }
        public ConfigEntry<bool> VerboseLogging { get; }

        // [SpawnReplacement]
        public ConfigEntry<bool> ReplaceCoreInSpawnPools { get; }
        public ConfigEntry<bool> ReplaceExtendedGroupsInSpawnPools { get; }
        public ConfigEntry<string> ReplacementEnemyMap { get; }
        public ConfigEntry<string> FallbackReplacementEnemyId { get; }
        public ConfigEntry<string> CustomTestReplaceEnemyIds { get; }

        // [PlaceholderVisual]
        public ConfigEntry<string> Shape { get; }
        public ConfigEntry<string> ColorHex { get; }
        public ConfigEntry<float> Opacity { get; }
        public ConfigEntry<float> ScaleMultiplier { get; }
        public ConfigEntry<bool> UseBuiltInUnknownIcon { get; }
        public ConfigEntry<string> PortraitColorHex { get; }
        public ConfigEntry<string> CustomTestVisualEnemyIds { get; }

        public ModConfig(ConfigFile config, string localesDir, out LocalizationManager localization)
        {
            // Bind Language first with bootstrap localization so remaining entries use the active locale
            var bootstrapLoc = new LocalizationManager(localesDir, "auto");
            Language = config.Bind("General", "Language", "auto", bootstrapLoc.Get("config.general.language.desc"));
            localization = new LocalizationManager(localesDir, Language.Value);

            Enabled = config.Bind("General", "Enabled", true, localization.Get("config.general.enabled.desc"));
            FilterOverworldModels = config.Bind("General", "FilterOverworldModels", true, localization.Get("config.general.filter_overworld.desc"));
            FilterCombatModels = config.Bind("General", "FilterCombatModels", true, localization.Get("config.general.filter_combat.desc"));
            FilterPortraitsAndUI = config.Bind("General", "FilterPortraitsAndUI", true, localization.Get("config.general.filter_portraits.desc"));
            IncludeHybridVariants = config.Bind("General", "IncludeHybridVariants", false, localization.Get("config.general.include_hybrid.desc"));
            IncludeThemedHumanoids = config.Bind("General", "IncludeThemedHumanoids", false, localization.Get("config.general.include_themed.desc"));
            VerboseLogging = config.Bind("General", "VerboseLogging", false, localization.Get("config.general.verbose.desc"));

            ReplaceCoreInSpawnPools = config.Bind("SpawnReplacement", "ReplaceCoreInSpawnPools", true, localization.Get("config.spawn.replace_core.desc"));
            ReplaceExtendedGroupsInSpawnPools = config.Bind("SpawnReplacement", "ReplaceExtendedGroupsInSpawnPools", false, localization.Get("config.spawn.replace_extended.desc"));
            ReplacementEnemyMap = config.Bind("SpawnReplacement", "ReplacementEnemyMap", string.Empty, localization.Get("config.spawn.manual_map.desc"));
            FallbackReplacementEnemyId = config.Bind("SpawnReplacement", "FallbackReplacementEnemyId", "banditA", localization.Get("config.spawn.fallback_id.desc"));
            CustomTestReplaceEnemyIds = config.Bind("SpawnReplacement", "CustomTestReplaceEnemyIds", string.Empty, localization.Get("config.spawn.test_ids.desc"));

            Shape = config.Bind("PlaceholderVisual", "Shape", "Capsule", localization.Get("config.visual.shape.desc"));
            ColorHex = config.Bind("PlaceholderVisual", "ColorHex", "#7FB3D5", localization.Get("config.visual.color.desc"));
            Opacity = config.Bind("PlaceholderVisual", "Opacity", 0.72f, localization.Get("config.visual.opacity.desc"));
            ScaleMultiplier = config.Bind("PlaceholderVisual", "ScaleMultiplier", 1.0f, localization.Get("config.visual.scale.desc"));
            UseBuiltInUnknownIcon = config.Bind("PlaceholderVisual", "UseBuiltInUnknownIcon", true, localization.Get("config.visual.use_builtin_icon.desc"));
            PortraitColorHex = config.Bind("PlaceholderVisual", "PortraitColorHex", "#5D6D7E", localization.Get("config.visual.portrait_color.desc"));
            CustomTestVisualEnemyIds = config.Bind("PlaceholderVisual", "CustomTestVisualEnemyIds", string.Empty, localization.Get("config.visual.test_ids.desc"));
        }
    }
}
