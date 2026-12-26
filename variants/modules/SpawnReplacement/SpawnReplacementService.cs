using System;
using System.Collections.Generic;
using FTKTargetEntityFilter.Core;
using FTKTargetEntityFilter.Core.Config;
using FTKTargetEntityFilter.Core.Interfaces;
using FTKTargetEntityFilter.Core.Rules;
using GridEditor;

namespace FTKTargetEntityFilter.Variant.SpawnReplacement
{
    public sealed partial class SpawnReplacementService : ISpawnReplacementStrategy
    {
        private readonly ModConfig _config;
        private readonly FilterRules _rules;
        private readonly Dictionary<string, List<string>> _candidateCache = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        private readonly Random _rng = new Random();

        public SpawnReplacementService(ModConfig config, FilterRules rules)
        {
            _config = config;
            _rules = rules;
        }

        public void ClearCache()
        {
            _candidateCache.Clear();
        }

        public bool TryReplaceEnemyId(string originalId, bool deterministic, out string replacementId)
        {
            return TryReplaceEnemyId(originalId, deterministic, null, out replacementId);
        }

        internal bool TryReplaceEnemyId(string originalId, bool deterministic, SpawnSite? site, out string replacementId)
        {
            replacementId = originalId;
            try
            {
                if (!_rules.ShouldReplaceInSpawnPool(originalId)) return false;

                string cleanOrig = originalId.Trim();
                string chosen = site.HasValue
                    ? ChooseForSite(cleanOrig, deterministic, site.Value)
                    : ResolveReplacementString(cleanOrig, deterministic);
                if (string.IsNullOrEmpty(chosen) ||
                    string.Equals(chosen, cleanOrig, StringComparison.OrdinalIgnoreCase) ||
                    _rules.IsProtectedCandidate(chosen))
                {
                    return false;
                }

                replacementId = chosen;
                string label = _rules.GetSanitizedLabel(cleanOrig);
                Plugin.Telemetry?.RecordSpawnReplace(label, chosen);
                if (_config.VerboseLogging.Value && Plugin.L10n != null)
                {
                    Plugin.Log?.LogInfo(Plugin.L10n.Format(
                        "log.variant.spawn.replaced",
                        label,
                        chosen));
                }
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnReplace] Exception while resolving replacement: " + ex.Message);
                return false;
            }
        }

        public bool TryReplaceEnemyEnum(FTK_enemyCombat.ID originalEnum, bool deterministic, out FTK_enemyCombat.ID replacementEnum)
        {
            return TryReplaceEnemyEnum(originalEnum, deterministic, null, out replacementEnum);
        }

        internal bool TryReplaceEnemyEnum(FTK_enemyCombat.ID originalEnum, bool deterministic, SpawnSite? site, out FTK_enemyCombat.ID replacementEnum)
        {
            replacementEnum = originalEnum;
            try
            {
                if (!_rules.ShouldReplaceInSpawnPool(originalEnum)) return false;

                string replacementStr;
                if (!TryReplaceEnemyId(originalEnum.ToString(), deterministic, site, out replacementStr)) return false;

                FTK_enemyCombat.ID parsed = FTK_enemyCombat.GetEnum(replacementStr);
                if (parsed == FTK_enemyCombat.ID.None) return false;

                replacementEnum = parsed;
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnReplace] Exception while resolving enum replacement: " + ex.Message);
                return false;
            }
        }

        public void SanitizeEnumList(List<FTK_enemyCombat.ID> list, bool deterministic)
        {
            if (list == null || list.Count == 0 || !_rules.IsEnabled) return;

            try
            {
                for (int i = 0; i < list.Count; i++)
                {
                    FTK_enemyCombat.ID replaced;
                    if (TryReplaceEnemyEnum(list[i], deterministic, out replaced))
                    {
                        list[i] = replaced;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnReplace] Exception while sanitizing enum list: " + ex.Message);
            }
        }

        public FTK_enemyCombat.ID[] SanitizeEnumArrayCopy(FTK_enemyCombat.ID[] source, bool deterministic)
        {
            if (source == null || source.Length == 0 || !_rules.IsEnabled) return source;

            try
            {
                bool modified = false;
                FTK_enemyCombat.ID[] copy = null;
                for (int i = 0; i < source.Length; i++)
                {
                    FTK_enemyCombat.ID replaced;
                    if (TryReplaceEnemyEnum(source[i], deterministic, out replaced))
                    {
                        if (!modified)
                        {
                            copy = new FTK_enemyCombat.ID[source.Length];
                            Array.Copy(source, copy, source.Length);
                            modified = true;
                        }
                        copy[i] = replaced;
                    }
                }
                return modified ? copy : source;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnReplace] Exception while sanitizing enum array: " + ex.Message);
                return source;
            }
        }

        public void SanitizeStringArray(string[] array, bool deterministic)
        {
            if (array == null || array.Length == 0 || !_rules.IsEnabled) return;

            try
            {
                for (int i = 0; i < array.Length; i++)
                {
                    string replaced;
                    if (TryReplaceEnemyId(array[i], deterministic, out replaced))
                    {
                        array[i] = replaced;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnReplace] Exception while sanitizing string array: " + ex.Message);
            }
        }

        private string ResolveReplacementString(string originalId, bool deterministic)
        {
            string manual;
            if (_rules.TryGetManualReplacement(originalId, out manual) &&
                !_rules.IsProtectedCandidate(manual) &&
                IsValidEnemyId(manual))
            {
                return manual;
            }

            List<string> candidates;
            if (!_candidateCache.TryGetValue(originalId, out candidates))
            {
                candidates = BuildCandidatePoolFromDB(originalId);
                if (candidates != null && candidates.Count > 0)
                {
                    _candidateCache[originalId] = candidates;
                }
            }

            if (candidates != null && candidates.Count > 0)
            {
                if (deterministic || candidates.Count == 1) return candidates[0];
                return candidates[_rng.Next(0, candidates.Count)];
            }

            string fallback = _config.FallbackReplacementEnemyId.Value;
            if (!string.IsNullOrEmpty(fallback))
            {
                fallback = fallback.Trim();
                if (!_rules.IsProtectedCandidate(fallback) && IsValidEnemyId(fallback))
                {
                    return fallback;
                }
            }

            return "banditA";
        }

        private List<string> BuildCandidatePoolFromDB(string originalId)
        {
            var result = new List<string>();
            if (TableManager.Instance == null) return result;

            FTK_enemyCombatDB db = FTK_enemyCombatDB.GetDB();
            if (db == null || db.m_Array == null || db.m_Array.Length == 0) return result;

            FTK_enemyCombat orig = db.GetEntryByStringID(originalId);
            if (orig == null) return result;

            var scored = new List<ScoredCandidate>();
            int origLevel = orig.m_EnemyLevel;

            for (int i = 0; i < db.m_Array.Length; i++)
            {
                FTK_enemyCombat cand = db.m_Array[i];
                if (!IsSuitableCandidate(cand, orig)) continue;
                scored.Add(new ScoredCandidate(cand.m_ID, ScoreCandidate(cand, orig, origLevel)));
            }

            if (scored.Count == 0) return result;

            scored.Sort((a, b) =>
            {
                int cmp = b.Score.CompareTo(a.Score);
                if (cmp != 0) return cmp;
                return string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
            });

            int bestScore = scored[0].Score;
            int maxPool = Math.Min(4, scored.Count);
            for (int i = 0; i < maxPool; i++)
            {
                if (bestScore - scored[i].Score <= 150)
                {
                    result.Add(scored[i].Id);
                }
            }

            if (result.Count == 0) result.Add(scored[0].Id);
            return result;
        }

        private bool IsSuitableCandidate(FTK_enemyCombat cand, FTK_enemyCombat orig)
        {
            if (cand == null || string.IsNullOrEmpty(cand.m_ID) || cand.m_EnemyAsset == null) return false;
            if (string.Equals(cand.m_ID, orig.m_ID, StringComparison.OrdinalIgnoreCase)) return false;
            if (_rules.IsProtectedCandidate(cand.m_ID)) return false;
            if (!orig.m_IsBoss && cand.m_IsBoss) return false;
            if (!orig.m_IsScourge && cand.m_IsScourge) return false;

            string id = cand.m_ID;
            if (id.IndexOf("kraken", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("seaKing", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("minion", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("boss", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("scourge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("harazuel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("Unknown", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("dragon", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            return FTK_enemyCombat.GetEnum(id) != FTK_enemyCombat.ID.None;
        }

        private static int ScoreCandidate(FTK_enemyCombat cand, FTK_enemyCombat orig, int origLevel)
        {
            int score = 0;
            if (HasRealmOverlap(cand.m_RealmInclude, orig.m_RealmInclude)) score += 1000;
            if (cand.m_SpawnLand == orig.m_SpawnLand) score += 200;
            if (cand.m_SpawnWater == orig.m_SpawnWater) score += 200;
            if (cand.m_SpawnDungeon == orig.m_SpawnDungeon) score += 150;
            if (cand.CanBeRandomized()) score += 120;
            score -= Math.Abs(cand.m_EnemyLevel - origLevel) * 120;
            return score;
        }

        private static bool HasRealmOverlap(FTK_realm.ID[] a, FTK_realm.ID[] b)
        {
            if (a == null || b == null || a.Length == 0 || b.Length == 0) return false;
            for (int i = 0; i < a.Length; i++)
            {
                for (int j = 0; j < b.Length; j++)
                {
                    if (a[i] == b[j]) return true;
                }
            }
            return false;
        }

        private static bool IsValidEnemyId(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return false;
            if (FTK_enemyCombat.GetEnum(enemyId) == FTK_enemyCombat.ID.None) return false;

            if (TableManager.Instance != null)
            {
                FTK_enemyCombatDB db = FTK_enemyCombatDB.GetDB();
                if (db != null)
                {
                    FTK_enemyCombat entry = db.GetEntryByStringID(enemyId);
                    return entry != null && entry.m_EnemyAsset != null;
                }
            }

            return true;
        }

        private struct ScoredCandidate
        {
            public readonly string Id;
            public readonly int Score;

            public ScoredCandidate(string id, int score)
            {
                Id = id;
                Score = score;
            }
        }
    }
}
