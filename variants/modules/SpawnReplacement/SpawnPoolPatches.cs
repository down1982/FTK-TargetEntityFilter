using System;
using System.Collections.Generic;
using FTKTargetEntityFilter.Core;
using GridEditor;
using HarmonyLib;

namespace FTKTargetEntityFilter.Variant.SpawnReplacement
{
    [HarmonyPatch]
    internal static class SpawnPoolPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyManager), "_getRealmSpawnEnemy")]
        private static void Postfix_GetRealmSpawnEnemy(FTK_realm.ID _realm, HexLand.Type _t, bool _night,
            ref FTK_enemyCombat.ID __result)
        {
            ReplaceAtSite(ref __result, new SpawnSite(_t, _realm, _night));
        }

        private static void ReplaceAtSite(ref FTK_enemyCombat.ID id, SpawnSite site)
        {
            var service = Plugin.SpawnStrategy as SpawnReplacementService;
            if (service == null)
            {
                TryReplaceEnum(ref id, false);
                return;
            }

            FTK_enemyCombat.ID replacement;
            if (service.TryReplaceEnemyEnum(id, false, site, out replacement)) id = replacement;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyManager), "GetRandomEnemy")]
        private static void Postfix_GetRandomEnemy(ref FTK_enemyCombat.ID __result)
        {
            TryReplaceEnum(ref __result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyManager), "GetHangManEnemy")]
        private static void Postfix_GetHangManEnemy(ref FTK_enemyCombat.ID __result)
        {
            TryReplaceEnum(ref __result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyManager), "GetRandomEnemyEncounterForHexLand")]
        private static void Postfix_GetRandomEnemyEncounterForHexLand(MiniHexInfo _encounterPOI,
            List<FTK_enemyCombat.ID> __result)
        {
            if (__result == null) return;
            if (_encounterPOI != null && !(_encounterPOI is MiniHexDungeon) &&
                _encounterPOI.m_HexLand != null && _encounterPOI.m_HexLand.m_HexInfo != null)
            {
                var site = SpawnSite.FromTile(_encounterPOI.m_HexLand);
                for (int i = 0; i < __result.Count; i++)
                {
                    var id = __result[i];
                    ReplaceAtSite(ref id, site);
                    __result[i] = id;
                }
                return;
            }
            Plugin.SpawnStrategy?.SanitizeEnumList(__result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyManager), "GetRandomEnemyEncounterFromFilteredList")]
        private static void Postfix_GetRandomEnemyEncounterFromFilteredList(List<FTK_enemyCombat.ID> __result)
        {
            Plugin.SpawnStrategy?.SanitizeEnumList(__result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyManager), "GetRandomEnemyEncounterFromCrews")]
        private static void Postfix_GetRandomEnemyEncounterFromCrews(List<FTK_enemyCombat.ID> __result)
        {
            Plugin.SpawnStrategy?.SanitizeEnumList(__result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FTK_enemyCrew), "GetCrew")]
        private static void Postfix_EnemyCrew_GetCrew(List<FTK_enemyCombat.ID> __result)
        {
            Plugin.SpawnStrategy?.SanitizeEnumList(__result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FTK_enemyCrew), "GetCrewOptionIDs")]
        private static void Postfix_EnemyCrew_GetCrewOptionIDs(List<FTK_enemyCombat.ID> __result)
        {
            Plugin.SpawnStrategy?.SanitizeEnumList(__result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FTK_enemyCombat), "GetCrew")]
        private static void Postfix_EnemyCombat_GetCrew(List<FTK_enemyCombat.ID> __result)
        {
            Plugin.SpawnStrategy?.SanitizeEnumList(__result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FTK_enemySet), "GetEnemySet")]
        private static void Postfix_EnemySet_GetEnemySet(ref FTK_enemyCombat.ID[] __result)
        {
            if (Plugin.SpawnStrategy != null && __result != null)
            {
                __result = Plugin.SpawnStrategy.SanitizeEnumArrayCopy(__result, false);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FTK_dungeonMiniEncounter), "GetEnemy")]
        private static void Postfix_DungeonMiniEncounter_GetEnemy(ref FTK_enemyCombat.ID __result)
        {
            TryReplaceEnum(ref __result, false);
        }

        // The base method binds the tile after ResolveInstantiationData. The derived
        // Awake2 reads m_EnemyType immediately afterwards, before creating any art.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MiniHexInfo), "Awake2")]
        private static void Postfix_MiniHexInfo_Awake2(MiniHexInfo __instance)
        {
            var enemy = __instance as MiniHexEnemy;
            if (enemy != null) RewriteMiniHexEnemy(enemy);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MiniHexEnemy), "GenerateEnemyHexAsset")]
        private static void Prefix_MiniHexEnemy_GenerateEnemyHexAsset(MiniHexEnemy __instance)
        {
            RewriteMiniHexEnemy(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EncounterSessionData), "AddEncounter")]
        private static void Prefix_EncounterSessionData_AddEncounter(EncounterData pEncounter)
        {
            if (pEncounter != null && pEncounter.EnemyTypes != null)
            {
                Plugin.SpawnStrategy?.SanitizeStringArray(pEncounter.EnemyTypes, false);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EnemyDummy), "PreInit")]
        private static void Prefix_EnemyDummy_PreInit(ref string _enemyType)
        {
            try
            {
                if (Plugin.SpawnStrategy == null) return;
                string replaced;
                if (Plugin.SpawnStrategy.TryReplaceEnemyId(_enemyType, true, out replaced))
                {
                    _enemyType = replaced;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnPoolPatches] Error in EnemyDummy.PreInit: " + ex.Message);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EnemyDummy), "InitEnemyDummyForCombat")]
        private static void Prefix_EnemyDummy_InitEnemyDummyForCombat(EnemyDummy __instance)
        {
            try
            {
                if (__instance == null || Plugin.SpawnStrategy == null) return;
                string replaced;
                if (Plugin.SpawnStrategy.TryReplaceEnemyId(__instance.m_EnemyType, true, out replaced))
                {
                    __instance.m_EnemyType = replaced;
                    __instance.m_Type = replaced;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnPoolPatches] Error in EnemyDummy.InitEnemyDummyForCombat: " + ex.Message);
            }
        }

        private static void TryReplaceEnum(ref FTK_enemyCombat.ID id, bool deterministic)
        {
            try
            {
                if (Plugin.SpawnStrategy == null) return;
                FTK_enemyCombat.ID replaced;
                if (Plugin.SpawnStrategy.TryReplaceEnemyEnum(id, deterministic, out replaced))
                {
                    id = replaced;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnPoolPatches] Error replacing enemy enum: " + ex.Message);
            }
        }

        private static void RewriteMiniHexEnemy(MiniHexEnemy instance)
        {
            try
            {
                var strategy = Plugin.SpawnStrategy;
                if (instance == null || strategy == null || instance.m_HexLand == null ||
                    instance.m_HexLand.m_HexInfo == null) return;

                var service = strategy as SpawnReplacementService;
                string replaced;
                bool changed = service != null
                    ? service.TryReplaceEnemyId(instance.m_EnemyType, true, SpawnSite.FromTile(instance.m_HexLand), out replaced)
                    : strategy.TryReplaceEnemyId(instance.m_EnemyType, true, out replaced);
                if (!changed) return;

                var db = FTK_enemyCombatDB.GetDB();
                var entry = db == null ? null : db.GetEntryByStringID(replaced);
                if (entry == null) return;
                instance.m_EnemyType = replaced;
                instance.m_EnemyCombat = entry;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnPoolPatches] Error rewriting MiniHexEnemy: " + ex.Message);
            }
        }
    }
}
