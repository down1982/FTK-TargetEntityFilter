using System;
using HarmonyLib;
using UnityEngine;

namespace FTKTargetEntityFilter.Core.Patches
{
    [HarmonyPatch]
    internal static class VisualFilterPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MiniHexEnemy), "GenerateEnemyHexAsset")]
        private static void Postfix_MiniHexEnemy_GenerateEnemyHexAsset(MiniHexEnemy __instance)
        {
            try
            {
                if (__instance == null || Plugin.Rules == null || Plugin.VisualStrategy == null) return;

                GameObject attached = __instance.m_AttachedObject;
                if (attached == null) return;

                bool matched = Plugin.Rules.ShouldFilterVisual(__instance.m_EnemyType) ||
                               (__instance.m_EnemyCombat != null && Plugin.Rules.ShouldFilterVisual(__instance.m_EnemyCombat.m_ID)) ||
                               Plugin.Rules.ShouldFilterAssetName(attached.name);

                if (matched)
                {
                    Plugin.VisualStrategy.ApplyVisualReplacement(attached, true);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilterPatches] Error on overworld enemy visual: " + ex.Message);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EnemyDummy), "InitEnemyDummyForCombat")]
        private static void Postfix_EnemyDummy_InitEnemyDummyForCombat(EnemyDummy __instance)
        {
            try
            {
                if (__instance == null || Plugin.Rules == null || Plugin.VisualStrategy == null) return;

                CharacterEventListener listener = __instance.m_EventListener;
                if (listener == null) return;

                bool matched = Plugin.Rules.ShouldFilterVisual(__instance.m_EnemyType) ||
                               Plugin.Rules.ShouldFilterVisual(__instance.m_Type) ||
                               (__instance.m_EnemyCombat != null && Plugin.Rules.ShouldFilterVisual(__instance.m_EnemyCombat.m_ID)) ||
                               Plugin.VisualStrategy.IsAvatarFiltered(listener);

                if (matched)
                {
                    Plugin.VisualStrategy.ApplyVisualReplacement(listener.gameObject, false);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilterPatches] Error on combat enemy visual: " + ex.Message);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CharacterEventListener), "InitializeOverworldHex")]
        private static void Postfix_CharacterEventListener_InitializeOverworldHex(CharacterEventListener __instance, string _enemyType)
        {
            try
            {
                if (__instance == null || Plugin.Rules == null || Plugin.VisualStrategy == null) return;

                if (Plugin.Rules.ShouldFilterVisual(_enemyType) || Plugin.VisualStrategy.IsAvatarFiltered(__instance))
                {
                    Plugin.VisualStrategy.ApplyVisualReplacement(__instance.gameObject, true);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilterPatches] Error on InitializeOverworldHex: " + ex.Message);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CharacterEventListener), "SetVisible")]
        private static void Postfix_CharacterEventListener_SetVisible(CharacterEventListener __instance, bool _v)
        {
            try
            {
                if (!_v || __instance == null || Plugin.VisualStrategy == null) return;

                if (Plugin.VisualStrategy.IsAvatarFiltered(__instance))
                {
                    Plugin.VisualStrategy.ReapplyHiddenState(__instance.gameObject);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilterPatches] Error on SetVisible: " + ex.Message);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CharacterEventListener), "RefreshRenderers")]
        private static void Postfix_CharacterEventListener_RefreshRenderers(CharacterEventListener __instance)
        {
            try
            {
                if (__instance == null || Plugin.VisualStrategy == null) return;

                if (Plugin.VisualStrategy.IsAvatarFiltered(__instance))
                {
                    Plugin.VisualStrategy.ReapplyHiddenState(__instance.gameObject);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilterPatches] Error on RefreshRenderers: " + ex.Message);
            }
        }
    }
}
