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
        private static void Postfix_GetRealmSpawnEnemy(ref FTK_enemyCombat.ID __result)
        {
            TryReplaceEnum(ref __result, false);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyManager), "GetOverworldEnemyEncounter")]
        private static void Postfix_GetOverworldEnemyEncounter(ref FTK_enemyCombat.ID __result)
        {
            TryReplaceEnum(ref __result, false);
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
        private static void Postfix_GetRandomEnemyEncounterForHexLand(List<FTK_enemyCombat.ID> __result)
        {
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

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MiniHexEnemy), "ResolveInstantiationData")]
        private static void Postfix_MiniHexEnemy_ResolveInstantiationData(MiniHexEnemy __instance)
        {
            RewriteMiniHexEnemy(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(MiniHexEnemy), "Awake2")]
        private static void Prefix_MiniHexEnemy_Awake2(MiniHexEnemy __instance)
        {
            RewriteMiniHexEnemy(__instance);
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
                if (instance == null || Plugin.SpawnStrategy == null) return;

                string replaced;
                if (Plugin.SpawnStrategy.TryReplaceEnemyId(instance.m_EnemyType, true, out replaced))
                {
                    instance.m_EnemyType = replaced;

                    if (TableManager.Instance != null)
                    {
                        FTK_enemyCombatDB db = FTK_enemyCombatDB.GetDB();
                        if (db != null)
                        {
                            FTK_enemyCombat entry = db.GetEntryByStringID(replaced);
                            if (entry != null)
                            {
                                instance.m_EnemyCombat = entry;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[SpawnPoolPatches] Error rewriting MiniHexEnemy: " + ex.Message);
            }
        }
    }
}
