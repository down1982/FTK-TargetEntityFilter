using System;
using System.Collections.Generic;
using FTKTargetEntityFilter.Core.Config;
using GridEditor;

namespace FTKTargetEntityFilter.Core.Rules
{
    public sealed class FilterRules
    {
        private readonly ModConfig _config;
        private readonly List<RulePackData> _rulePacks;

        private readonly HashSet<string> _spawnReplaceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _visualFilterIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _allProtectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _assetPrefixes = new List<string>();
        private readonly HashSet<string> _talkingHeadIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _manualReplacementMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _sanitizedTags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public bool VisualTestAllMode { get; set; }
        public int LoadedRulePackCount => _rulePacks.Count;
        public int SpawnReplaceRuleCount => _spawnReplaceIds.Count;
        public int VisualFilterRuleCount => _visualFilterIds.Count;
        public int AssetPrefixRuleCount => _assetPrefixes.Count;
        public int TalkingHeadRuleCount => _talkingHeadIds.Count;

        public FilterRules(ModConfig config, List<RulePackData> rulePacks)
        {
            _config = config;
            _rulePacks = rulePacks ?? new List<RulePackData>();
            Reload();
        }

        public void Reload()
        {
            _spawnReplaceIds.Clear();
            _visualFilterIds.Clear();
            _allProtectedIds.Clear();
            _assetPrefixes.Clear();
            _talkingHeadIds.Clear();
            _manualReplacementMap.Clear();
            _sanitizedTags.Clear();

            for (int p = 0; p < _rulePacks.Count; p++)
            {
                RulePackData pack = _rulePacks[p];
                if (pack == null) continue;

                // Core group: always visually guarded (safety net), plus spawn-replaced when enabled
                for (int i = 0; i < pack.CoreEnemyIds.Count; i++)
                {
                    string id = pack.CoreEnemyIds[i];
                    _visualFilterIds.Add(id);
                    _allProtectedIds.Add(id);
                    if (_config.ReplaceCoreInSpawnPools.Value)
                    {
                        _spawnReplaceIds.Add(id);
                    }
                }

                for (int i = 0; i < pack.CoreAssetPrefixes.Count; i++)
                {
                    _assetPrefixes.Add(pack.CoreAssetPrefixes[i]);
                }

                // Optional groups may remain in play, but must never be introduced as substitutes.
                _allProtectedIds.UnionWith(pack.HybridEnemyIds);
                _allProtectedIds.UnionWith(pack.ThemedHumanoidIds);

                // Extended Group A (optional)
                if (_config.IncludeHybridVariants.Value)
                {
                    for (int i = 0; i < pack.HybridEnemyIds.Count; i++)
                    {
                        string id = pack.HybridEnemyIds[i];
                        _visualFilterIds.Add(id);
                        if (_config.ReplaceExtendedGroupsInSpawnPools.Value)
                        {
                            _spawnReplaceIds.Add(id);
                        }
                    }

                    for (int i = 0; i < pack.HybridAssetPrefixes.Count; i++)
                    {
                        _assetPrefixes.Add(pack.HybridAssetPrefixes[i]);
                    }

                    for (int i = 0; i < pack.HybridTalkingHeadIds.Count; i++)
                    {
                        _talkingHeadIds.Add(pack.HybridTalkingHeadIds[i]);
                    }
                }

                // Extended Group B (optional)
                if (_config.IncludeThemedHumanoids.Value)
                {
                    for (int i = 0; i < pack.ThemedHumanoidIds.Count; i++)
                    {
                        string id = pack.ThemedHumanoidIds[i];
                        _visualFilterIds.Add(id);
                        if (_config.ReplaceExtendedGroupsInSpawnPools.Value)
                        {
                            _spawnReplaceIds.Add(id);
                        }
                    }
                }
            }

            // Optional zero-contact test slots from player .cfg
            foreach (var id in ParseCsv(_config.CustomTestReplaceEnemyIds.Value))
            {
                _spawnReplaceIds.Add(id);
                _allProtectedIds.Add(id);
            }

            VisualTestAllMode = false;
            foreach (var id in ParseCsv(_config.CustomTestVisualEnemyIds.Value))
            {
                if (id == "*")
                {
                    VisualTestAllMode = true;
                    continue;
                }
                _visualFilterIds.Add(id);
                _allProtectedIds.Add(id);
            }

            // Manual replacement overrides
            foreach (var pair in ParseCsv(_config.ReplacementEnemyMap.Value))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0 && eq < pair.Length - 1)
                {
                    string key = pair.Substring(0, eq).Trim();
                    string val = pair.Substring(eq + 1).Trim();
                    if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                    {
                        _manualReplacementMap[key] = val;
                    }
                }
            }

            int idx = 1;
            foreach (var id in _allProtectedIds)
            {
                _sanitizedTags[id] = "FilteredUnit#" + idx++;
            }
        }

        public bool IsEnabled => _config.Enabled.Value;

        public bool ShouldReplaceInSpawnPool(string enemyId)
        {
            if (!_config.Enabled.Value || string.IsNullOrEmpty(enemyId)) return false;
            return _spawnReplaceIds.Contains(enemyId.Trim());
        }

        public bool ShouldReplaceInSpawnPool(FTK_enemyCombat.ID enemyEnumId)
        {
            if (!_config.Enabled.Value || enemyEnumId == FTK_enemyCombat.ID.None) return false;
            return _spawnReplaceIds.Contains(enemyEnumId.ToString());
        }

        public bool ShouldFilterVisual(string enemyId)
        {
            if (!_config.Enabled.Value || string.IsNullOrEmpty(enemyId)) return false;
            if (VisualTestAllMode) return true;
            return _visualFilterIds.Contains(enemyId.Trim());
        }

        public bool ShouldFilterVisual(FTK_enemyCombat.ID enemyEnumId)
        {
            if (!_config.Enabled.Value || enemyEnumId == FTK_enemyCombat.ID.None) return false;
            if (VisualTestAllMode) return true;
            return _visualFilterIds.Contains(enemyEnumId.ToString());
        }

        public bool IsProtectedCandidate(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return true;
            return _allProtectedIds.Contains(enemyId.Trim());
        }

        public bool ShouldFilterAssetName(string assetName)
        {
            if (!_config.Enabled.Value || string.IsNullOrEmpty(assetName)) return false;

            string clean = assetName.Replace("(Clone)", string.Empty).Trim();
            for (int i = 0; i < _assetPrefixes.Count; i++)
            {
                string prefix = _assetPrefixes[i];
                if (!string.IsNullOrEmpty(prefix) &&
                    clean.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public bool ShouldFilterTalkingHead(string talkingHeadId)
        {
            if (!_config.Enabled.Value || string.IsNullOrEmpty(talkingHeadId)) return false;
            return _talkingHeadIds.Contains(talkingHeadId.Trim());
        }

        public bool TryGetManualReplacement(string enemyId, out string replacementId)
        {
            replacementId = null;
            if (string.IsNullOrEmpty(enemyId)) return false;
            return _manualReplacementMap.TryGetValue(enemyId.Trim(), out replacementId);
        }

        public string GetSanitizedLabel(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return "FilteredUnit#0";

            string tag;
            if (_sanitizedTags.TryGetValue(enemyId.Trim(), out tag))
            {
                return tag;
            }
            return "FilteredUnit";
        }

        private static List<string> ParseCsv(string raw)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(raw)) return list;

            var parts = raw.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    list.Add(trimmed);
                }
            }
            return list;
        }
    }
}
