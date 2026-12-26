using System;
using System.Collections.Generic;
using GridEditor;

namespace FTKTargetEntityFilter.Variant.SpawnReplacement
{
    // Only used when the game supplies an actual spawn location.
    internal struct SpawnSite
    {
        internal readonly HexLand.Type Terrain;
        internal readonly FTK_realm.ID Realm;
        internal readonly bool? Night;
        internal readonly int RegionIndex;
        internal readonly int TileIndex;

        internal SpawnSite(HexLand.Type terrain, FTK_realm.ID realm, bool? night, int regionIndex = 0, int tileIndex = 0)
        {
            Terrain = terrain;
            Realm = realm;
            Night = night;
            RegionIndex = regionIndex;
            TileIndex = tileIndex;
        }

        internal static SpawnSite FromTile(HexLand tile)
        {
            return new SpawnSite(tile.m_Type, tile.GetRealm(), null, tile.m_ParentIndex, tile.m_Index);
        }

        internal int Pick(string source, int count)
        {
            // Avoid runtime-specific string hashes and Unity's shared random state.
            unchecked
            {
                uint value = (uint)Realm + 17;
                for (int i = 0; i < source.Length; ++i)
                    value = value * 31 + char.ToUpperInvariant(source[i]);
                value = value * 31 + (uint)RegionIndex;
                value = value * 31 + (uint)TileIndex;
                return (int)(value % (uint)count);
            }
        }
    }

    public sealed partial class SpawnReplacementService
    {
        private string ChooseForSite(string originalId, bool deterministic, SpawnSite site)
        {
            if (site.Terrain != HexLand.Type.Land && site.Terrain != HexLand.Type.Sea) return null;
            if (TableManager.Instance == null) return null;
            var db = FTK_enemyCombatDB.GetDB();
            var source = db == null ? null : db.GetEntryByStringID(originalId);
            if (source == null) return null;

            string manual;
            if (_rules.TryGetManualReplacement(originalId, out manual))
            {
                string mapped = ValidateOverride(manual, source, site, false);
                if (mapped != null) return mapped;
            }

            // The game's pool already accounts for content ownership. Recheck mutable
            // restrictions per call and never reuse one terrain's choices on another.
            var best = new List<string>();
            int rank = -1;
            for (int distance = 0; distance <= 2; ++distance)
            {
                AddCandidates(source.m_EnemyLevel - distance, source, site, best, ref rank);
                if (distance != 0)
                    AddCandidates(source.m_EnemyLevel + distance, source, site, best, ref rank);
                if (best.Count == 0) continue;

                best.Sort(StringComparer.OrdinalIgnoreCase);
                return best[deterministic ? site.Pick(originalId, best.Count) : _rng.Next(best.Count)];
            }
            return ValidateOverride(_config.FallbackReplacementEnemyId.Value, source, site, true);
        }

        private string ValidateOverride(string id, FTK_enemyCombat source, SpawnSite site, bool limitLevel)
        {
            if (string.IsNullOrEmpty(id)) return null;
            id = id.Trim();
            if (FTK_enemyCombat.GetEnum(id) == FTK_enemyCombat.ID.None) return null;
            var entry = FTK_enemyCombatDB.GetDB().GetEntryByStringID(id);
            if (entry == null || (limitLevel && Math.Abs(entry.m_EnemyLevel - source.m_EnemyLevel) > 2)) return null;
            var pool = GameCache.Cache.Enemies.GetFromAll(entry.m_EnemyLevel);
            return pool != null && pool.Contains(entry) && Eligible(entry, source, site) ? entry.m_ID : null;
        }

        private void AddCandidates(int level, FTK_enemyCombat source, SpawnSite site, List<string> best, ref int rank)
        {
            if (level < 0) return;
            var pool = GameCache.Cache.Enemies.GetFromAll(level);
            if (pool == null) return;
            foreach (var entry in pool)
            {
                if (!Eligible(entry, source, site)) continue;
                int score = entry.m_RealmInclude != null && entry.m_RealmInclude.Length != 0 ? 2 : 0;
                if (site.Terrain == HexLand.Type.Sea && !entry.m_SpawnLand) score++;
                if (score < rank) continue;
                if (score > rank)
                {
                    best.Clear();
                    rank = score;
                }
                best.Add(entry.m_ID);
            }
        }

        private bool Eligible(FTK_enemyCombat entry, FTK_enemyCombat source, SpawnSite site)
        {
            if (entry == null || entry.m_IsBoss || entry.m_IsScourge) return false;
            if (site.Terrain == HexLand.Type.Sea ? !entry.m_SpawnWater : !entry.m_SpawnLand) return false;
            if (site.Night.HasValue && (site.Night.Value ? !entry.m_SpawnNight : !entry.m_SpawnDay)) return false;
            if (!entry.m_SpawnNight && !entry.m_SpawnDay) return false;
            if (entry.m_DestroyHex == FTK_enemyCombat.DestroyHex.EndOfTurn ||
                GameLogic.GetEncounterRarity(entry.m_Rarity) <= 0) return false;
            if (!GameLogic.IsValidInRealm(site.Realm, entry.m_RealmInclude, entry.m_RealmExclude)) return false;
            return IsSuitableCandidate(entry, source) && entry.CanBeRandomized() &&
                   !_rules.ShouldFilterAssetName(entry.m_EnemyAsset.name);
        }
    }
}
