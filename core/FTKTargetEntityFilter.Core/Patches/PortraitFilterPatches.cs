using System;
using GridEditor;
using HarmonyLib;
using UnityEngine;

namespace FTKTargetEntityFilter.Core.Patches
{
    [HarmonyPatch]
    internal static class PortraitFilterPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(
            typeof(OffscreenCamera),
            "Snapshot",
            new[]
            {
                typeof(FTK_enemyCombat),
                typeof(Texture2D),
                typeof(string),
                typeof(string),
                typeof(CharacterEventListener.DisplayLayer),
                typeof(int),
                typeof(bool)
            })]
        private static bool Prefix_OffscreenCamera_Snapshot_EnemyCombat(ref FTK_enemyCombat _ec, Texture2D _texture)
        {
            try
            {
                if (_ec == null || Plugin.Rules == null || !Plugin.Rules.IsEnabled) return true;

                if (Plugin.SpawnStrategy != null)
                {
                    string replaced;
                    if (Plugin.SpawnStrategy.TryReplaceEnemyId(_ec.m_ID, true, out replaced) &&
                        TableManager.Instance != null)
                    {
                        FTK_enemyCombatDB db = FTK_enemyCombatDB.GetDB();
                        FTK_enemyCombat replacementEntry = db != null ? db.GetEntryByStringID(replaced) : null;
                        if (replacementEntry != null)
                        {
                            _ec = replacementEntry;
                            return true;
                        }
                    }
                }

                if (Plugin.ModCfg != null &&
                    Plugin.ModCfg.FilterPortraitsAndUI.Value &&
                    Plugin.Rules.ShouldFilterVisual(_ec.m_ID))
                {
                    Plugin.PortraitService?.FillTargetTexture(_texture);
                    Plugin.Telemetry?.RecordPortraitReplace("Snapshot(EnemyCombat)");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilterPatches] Error in Snapshot(FTK_enemyCombat): " + ex.Message);
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(
            typeof(OffscreenCamera),
            "Snapshot",
            new[]
            {
                typeof(CharacterEventListener),
                typeof(Texture2D),
                typeof(string),
                typeof(string),
                typeof(CharacterEventListener.DisplayLayer),
                typeof(int),
                typeof(bool),
                typeof(bool)
            })]
        private static bool Prefix_OffscreenCamera_Snapshot_Avatar(CharacterEventListener _avatar, Texture2D _texture)
        {
            try
            {
                if (_avatar == null ||
                    Plugin.ModCfg == null ||
                    !Plugin.ModCfg.Enabled.Value ||
                    !Plugin.ModCfg.FilterPortraitsAndUI.Value ||
                    Plugin.VisualStrategy == null)
                {
                    return true;
                }

                if (Plugin.VisualStrategy.IsAvatarFiltered(_avatar))
                {
                    Plugin.PortraitService?.FillTargetTexture(_texture);
                    Plugin.Telemetry?.RecordPortraitReplace("Snapshot(Avatar)");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilterPatches] Error in Snapshot(CharacterEventListener): " + ex.Message);
            }

            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(uiEnemyEncounterPortrait), "Initialize", new[] { typeof(string) })]
        private static void Prefix_EncounterPortrait_Initialize(ref string _enemyId)
        {
            try
            {
                if (Plugin.SpawnStrategy == null) return;
                string replaced;
                if (Plugin.SpawnStrategy.TryReplaceEnemyId(_enemyId, true, out replaced))
                {
                    _enemyId = replaced;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilterPatches] Error in uiEnemyEncounterPortrait.Initialize prefix: " + ex.Message);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(uiEnemyEncounterPortrait), "Initialize", new[] { typeof(string) })]
        private static void Postfix_EncounterPortrait_Initialize(string _enemyId, uiActiveTimePortrait ___m_Portrait)
        {
            try
            {
                if (Plugin.ModCfg == null ||
                    !Plugin.ModCfg.Enabled.Value ||
                    !Plugin.ModCfg.FilterPortraitsAndUI.Value ||
                    Plugin.Rules == null ||
                    Plugin.PortraitService == null)
                {
                    return;
                }

                if (Plugin.Rules.ShouldFilterVisual(_enemyId) &&
                    ___m_Portrait != null &&
                    ___m_Portrait.m_RawImage != null)
                {
                    ___m_Portrait.m_RawImage.texture = Plugin.PortraitService.GetPlaceholderTexture();
                    Plugin.Telemetry?.RecordPortraitReplace("EncounterCard");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilterPatches] Error in uiEnemyEncounterPortrait.Initialize postfix: " + ex.Message);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(uiEachEnemyHud), "Show")]
        private static void Prefix_EachEnemyHud_Show(EnemyDummy _ed, ref Texture _enemyPortraitTexture)
        {
            try
            {
                if (_ed == null ||
                    Plugin.ModCfg == null ||
                    !Plugin.ModCfg.Enabled.Value ||
                    !Plugin.ModCfg.FilterPortraitsAndUI.Value ||
                    Plugin.Rules == null ||
                    Plugin.PortraitService == null)
                {
                    return;
                }

                if (Plugin.Rules.ShouldFilterVisual(_ed.m_EnemyType) || Plugin.Rules.ShouldFilterVisual(_ed.m_Type))
                {
                    _enemyPortraitTexture = Plugin.PortraitService.GetPlaceholderTexture();
                    Plugin.Telemetry?.RecordPortraitReplace("EnemyHud.Show");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilterPatches] Error in uiEachEnemyHud.Show: " + ex.Message);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(uiEachEnemyHud), "AssignPortrait")]
        private static void Prefix_EachEnemyHud_AssignPortrait(uiEachEnemyHud __instance, ref Texture _enemyPortraitTexture)
        {
            try
            {
                if (__instance == null ||
                    __instance.m_EnemyDummy == null ||
                    Plugin.ModCfg == null ||
                    !Plugin.ModCfg.Enabled.Value ||
                    !Plugin.ModCfg.FilterPortraitsAndUI.Value ||
                    Plugin.Rules == null ||
                    Plugin.PortraitService == null)
                {
                    return;
                }

                EnemyDummy ed = __instance.m_EnemyDummy;
                if (Plugin.Rules.ShouldFilterVisual(ed.m_EnemyType) || Plugin.Rules.ShouldFilterVisual(ed.m_Type))
                {
                    _enemyPortraitTexture = Plugin.PortraitService.GetPlaceholderTexture();
                    Plugin.Telemetry?.RecordPortraitReplace("EnemyHud.Assign");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilterPatches] Error in uiEachEnemyHud.AssignPortrait: " + ex.Message);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(
            typeof(uiPortraitMessageHud),
            "InitializeMessage",
            new[]
            {
                typeof(FTK_talkingHead),
                typeof(string),
                typeof(Action),
                typeof(float),
                typeof(bool),
                typeof(bool),
                typeof(GameObject),
                typeof(string)
            })]
        private static void Postfix_PortraitMessageHud_InitializeMessage(uiPortraitMessageHud __instance, FTK_talkingHead _ID)
        {
            try
            {
                if (__instance == null ||
                    _ID == null ||
                    Plugin.ModCfg == null ||
                    !Plugin.ModCfg.Enabled.Value ||
                    !Plugin.ModCfg.FilterPortraitsAndUI.Value ||
                    Plugin.Rules == null ||
                    Plugin.PortraitService == null)
                {
                    return;
                }

                if (Plugin.Rules.ShouldFilterTalkingHead(_ID.m_ID) && __instance.m_Portrait != null)
                {
                    __instance.m_Portrait.sprite = Plugin.PortraitService.GetPlaceholderSprite();
                    Plugin.Telemetry?.RecordPortraitReplace("TalkingHead");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilterPatches] Error in uiPortraitMessageHud.InitializeMessage: " + ex.Message);
            }
        }
    }
}
