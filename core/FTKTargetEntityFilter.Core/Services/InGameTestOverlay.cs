using System;
using System.Collections.Generic;
using UnityEngine;

namespace FTKTargetEntityFilter.Core.Services
{
    public sealed class InGameTestOverlay : MonoBehaviour
    {
        private const int WindowId = 48291;
        private static readonly string[] Shapes = { "Capsule", "Cube", "Sphere", "Cylinder" };

        private bool _panelOpen;
        private Rect _windowRect = new Rect(18f, 18f, 360f, 330f);
        private string _toastMessage = string.Empty;
        private float _toastUntil;

        private void Update()
        {
            try
            {
                if (Input.GetKeyDown(KeyCode.F8))
                {
                    _panelOpen = !_panelOpen;
                }
                else if (Input.GetKeyDown(KeyCode.F9))
                {
                    ToggleAllEnemiesVisualTest();
                }
                else if (Input.GetKeyDown(KeyCode.F10))
                {
                    int affected = Plugin.ReloadConfigurationAndRefreshScene();
                    string msg = L("ui.test.toast_reloaded", affected);
                    ShowToast(msg);
                    Plugin.Telemetry?.RecordNotice(msg);
                    Plugin.Log?.LogInfo("[TestToolkit] " + msg);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[TestToolkit] Update error: " + ex.Message);
            }
        }

        private void OnGUI()
        {
            try
            {
                if (Time.unscaledTime < _toastUntil && !string.IsNullOrEmpty(_toastMessage))
                {
                    float toastY = _panelOpen ? (_windowRect.yMax + 8f) : 16f;
                    GUI.Box(new Rect(18f, toastY, 360f, 32f), _toastMessage);
                }

                if (_panelOpen)
                {
                    _windowRect = GUILayout.Window(WindowId, _windowRect, DrawWindowContents, L("ui.test.title"));
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[TestToolkit] OnGUI error: " + ex.Message);
            }
        }

        private void DrawWindowContents(int id)
        {
            try
            {
                bool allMode = Plugin.Rules != null && Plugin.Rules.VisualTestAllMode;
                int spawnCnt = Plugin.Telemetry != null ? Plugin.Telemetry.SpawnReplacedCount : 0;
                int visualCnt = Plugin.Telemetry != null ? Plugin.Telemetry.VisualReplacedCount : 0;
                int portraitCnt = Plugin.Telemetry != null ? Plugin.Telemetry.PortraitReplacedCount : 0;
                int rulePacks = Plugin.Rules != null ? Plugin.Rules.LoadedRulePackCount : 0;
                int spawnRules = Plugin.Rules != null ? Plugin.Rules.SpawnReplaceRuleCount : 0;
                int visualRules = Plugin.Rules != null ? Plugin.Rules.VisualFilterRuleCount : 0;
                string currentShape = Plugin.ModCfg != null ? Plugin.ModCfg.Shape.Value : "Capsule";

                GUILayout.Label(L("ui.test.rules_line", rulePacks, spawnRules, visualRules));
                GUILayout.Label(L("ui.test.counters_line", spawnCnt, visualCnt, portraitCnt));
                GUILayout.Space(6f);

                string toggleLabel = allMode ? L("ui.test.btn_all_off") : L("ui.test.btn_all_on");
                if (GUILayout.Button(toggleLabel, GUILayout.Height(28f)))
                {
                    ToggleAllEnemiesVisualTest();
                }

                if (GUILayout.Button(L("ui.test.btn_shape", currentShape), GUILayout.Height(26f)))
                {
                    CyclePlaceholderShape();
                }

                if (GUILayout.Button(L("ui.test.btn_reload"), GUILayout.Height(26f)))
                {
                    int affected = Plugin.ReloadConfigurationAndRefreshScene();
                    string msg = L("ui.test.toast_reloaded", affected);
                    ShowToast(msg);
                    Plugin.Telemetry?.RecordNotice(msg);
                    Plugin.Log?.LogInfo("[TestToolkit] " + msg);
                }

                GUILayout.Space(6f);
                GUILayout.Label(L("ui.test.events_header"));
                IList<string> events = Plugin.Telemetry != null ? Plugin.Telemetry.GetRecentEvents() : new List<string>();
                if (events.Count == 0)
                {
                    GUILayout.Label(L("ui.test.events_empty"));
                }
                else
                {
                    int start = Math.Max(0, events.Count - 5);
                    for (int i = start; i < events.Count; i++)
                    {
                        GUILayout.Label(events[i]);
                    }
                }

                GUILayout.Space(6f);
                if (GUILayout.Button(L("ui.test.btn_close"), GUILayout.Height(24f)))
                {
                    _panelOpen = false;
                }

                GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[TestToolkit] Window draw error: " + ex.Message);
            }
        }

        private void ToggleAllEnemiesVisualTest()
        {
            if (Plugin.Rules == null) return;

            bool newMode = !Plugin.Rules.VisualTestAllMode;
            Plugin.Rules.VisualTestAllMode = newMode;
            int affected = Plugin.RefreshActiveSceneVisuals(false);

            string msg = newMode
                ? L("ui.test.toast_all_on", affected)
                : L("ui.test.toast_all_off", affected);
            ShowToast(msg);
            Plugin.Telemetry?.RecordNotice(msg);
            Plugin.Log?.LogInfo("[TestToolkit] " + msg);
        }

        private void CyclePlaceholderShape()
        {
            if (Plugin.ModCfg == null) return;

            string current = Plugin.ModCfg.Shape.Value ?? "Capsule";
            int idx = 0;
            for (int i = 0; i < Shapes.Length; i++)
            {
                if (string.Equals(Shapes[i], current, StringComparison.OrdinalIgnoreCase))
                {
                    idx = (i + 1) % Shapes.Length;
                    break;
                }
            }

            string nextShape = Shapes[idx];
            Plugin.ModCfg.Shape.Value = nextShape;
            Plugin.VisualStrategy?.InvalidateMaterialCache();
            int rebuilt = Plugin.RefreshActiveSceneVisuals(true);

            string msg = L("ui.test.toast_shape", nextShape, rebuilt);
            ShowToast(msg);
            Plugin.Telemetry?.RecordNotice(msg);
            Plugin.Log?.LogInfo("[TestToolkit] " + msg);
        }

        private void ShowToast(string msg)
        {
            _toastMessage = msg;
            _toastUntil = Time.unscaledTime + 3.5f;
        }

        private static string L(string key, params object[] args)
        {
            if (Plugin.L10n == null) return key;
            return (args == null || args.Length == 0)
                ? Plugin.L10n.Get(key)
                : Plugin.L10n.Format(key, args);
        }
    }
}
