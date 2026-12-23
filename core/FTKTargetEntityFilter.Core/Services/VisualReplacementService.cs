using System;
using System.Collections.Generic;
using FTKTargetEntityFilter.Core.Config;
using FTKTargetEntityFilter.Core.Interfaces;
using FTKTargetEntityFilter.Core.Rules;
using UnityEngine;
using UnityEngine.Rendering;

namespace FTKTargetEntityFilter.Core.Services
{
    public sealed class FilteredPlaceholderMarker : MonoBehaviour
    {
    }

    public sealed class HiddenRendererTracker : MonoBehaviour
    {
        public readonly List<Renderer> DisabledRenderers = new List<Renderer>();
    }

    public sealed class VisualReplacementService : IVisualSafetyStrategy
    {
        private const string PlaceholderObjectName = "FilteredUnit_Placeholder";

        private readonly ModConfig _config;
        private readonly FilterRules _rules;
        private Material _cachedMaterial;

        public VisualReplacementService(ModConfig config, FilterRules rules)
        {
            _config = config;
            _rules = rules;
        }

        public void InvalidateMaterialCache()
        {
            _cachedMaterial = null;
        }

        public bool IsAvatarFiltered(CharacterEventListener avatar)
        {
            if (avatar == null || !_rules.IsEnabled) return false;

            try
            {
                if (_rules.VisualTestAllMode &&
                    (avatar.m_EnemyID != GridEditor.FTK_enemyCombat.ID.None || avatar.m_Dummy is EnemyDummy))
                {
                    return true;
                }

                if (_rules.ShouldFilterVisual(avatar.m_EnemyID)) return true;

                EnemyDummy enemyDummy = avatar.m_Dummy as EnemyDummy;
                if (enemyDummy != null)
                {
                    if (_rules.ShouldFilterVisual(enemyDummy.m_EnemyType) ||
                        _rules.ShouldFilterVisual(enemyDummy.m_Type))
                    {
                        return true;
                    }
                }

                if (_rules.ShouldFilterAssetName(avatar.gameObject.name)) return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilter] Error checking avatar match: " + ex.Message);
            }

            return false;
        }

        public void ApplyVisualReplacement(GameObject avatarRoot, bool isOverworld)
        {
            if (avatarRoot == null || !_rules.IsEnabled) return;
            if (isOverworld && !_config.FilterOverworldModels.Value) return;
            if (!isOverworld && !_config.FilterCombatModels.Value) return;

            try
            {
                Bounds combinedBounds;
                bool hasBounds = DisableOriginalVisuals(avatarRoot, out combinedBounds);
                bool created = EnsurePlaceholderGeometry(avatarRoot, combinedBounds, hasBounds);
                if (created)
                {
                    string ctx = (isOverworld ? "Overworld" : "Combat") + " (" + _config.Shape.Value + ")";
                    Plugin.Telemetry?.RecordVisualReplace(ctx);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilter] Exception during visual replacement: " + ex.Message);
            }
        }

        public void ReapplyHiddenState(GameObject avatarRoot)
        {
            if (avatarRoot == null || !_rules.IsEnabled) return;

            try
            {
                Bounds unused;
                DisableOriginalVisuals(avatarRoot, out unused);

                Transform existing = avatarRoot.transform.Find(PlaceholderObjectName);
                if (existing != null)
                {
                    Renderer r = existing.GetComponent<Renderer>();
                    if (r != null) r.enabled = true;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilter] Exception while reapplying hidden state: " + ex.Message);
            }
        }

        public void RestoreOriginalVisuals(GameObject avatarRoot)
        {
            if (avatarRoot == null) return;

            try
            {
                HiddenRendererTracker tracker = avatarRoot.GetComponent<HiddenRendererTracker>();
                if (tracker != null)
                {
                    for (int i = 0; i < tracker.DisabledRenderers.Count; i++)
                    {
                        Renderer r = tracker.DisabledRenderers[i];
                        if (r != null) r.enabled = true;
                    }
                    UnityEngine.Object.Destroy(tracker);
                }

                Transform existing = avatarRoot.transform.Find(PlaceholderObjectName);
                if (existing != null)
                {
                    existing.name = PlaceholderObjectName + "_Removing";
                    UnityEngine.Object.Destroy(existing.gameObject);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilter] Exception while restoring visuals: " + ex.Message);
            }
        }

        public void RebuildPlaceholder(GameObject avatarRoot, bool isOverworld)
        {
            if (avatarRoot == null) return;

            try
            {
                Transform existing = avatarRoot.transform.Find(PlaceholderObjectName);
                if (existing != null)
                {
                    existing.name = PlaceholderObjectName + "_Removing";
                    UnityEngine.Object.Destroy(existing.gameObject);
                }

                ApplyVisualReplacement(avatarRoot, isOverworld);
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[VisualFilter] Exception while rebuilding placeholder: " + ex.Message);
            }
        }

        private static bool DisableOriginalVisuals(GameObject root, out Bounds bounds)
        {
            bounds = new Bounds(root.transform.position, Vector3.zero);
            bool hasBounds = false;

            HiddenRendererTracker tracker = root.GetComponent<HiddenRendererTracker>();
            if (tracker == null)
            {
                tracker = root.AddComponent<HiddenRendererTracker>();
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || IsPartOfPlaceholder(r.transform)) continue;

                if (r is MeshRenderer || r is SkinnedMeshRenderer)
                {
                    Bounds rb = r.bounds;
                    if (rb.size.sqrMagnitude > 0.0001f)
                    {
                        if (!hasBounds)
                        {
                            bounds = rb;
                            hasBounds = true;
                        }
                        else
                        {
                            bounds.Encapsulate(rb);
                        }
                    }
                }

                if (r.enabled)
                {
                    if (!tracker.DisabledRenderers.Contains(r))
                    {
                        tracker.DisabledRenderers.Add(r);
                    }
                    r.enabled = false;
                }
            }

            ParticleSystem[] particles = root.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
            {
                ParticleSystem ps = particles[i];
                if (ps == null || IsPartOfPlaceholder(ps.transform)) continue;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            return hasBounds;
        }

        private bool EnsurePlaceholderGeometry(GameObject avatarRoot, Bounds originalBounds, bool hasBounds)
        {
            Transform existing = avatarRoot.transform.Find(PlaceholderObjectName);
            GameObject placeholder;

            if (existing != null)
            {
                placeholder = existing.gameObject;
                placeholder.SetActive(true);
                Renderer existingRenderer = placeholder.GetComponent<Renderer>();
                if (existingRenderer != null)
                {
                    existingRenderer.enabled = true;
                    existingRenderer.sharedMaterial = GetOrCreateMaterial();
                }
                return false;
            }

            PrimitiveType primitiveType = ParsePrimitiveType(_config.Shape.Value);
            placeholder = GameObject.CreatePrimitive(primitiveType);
            placeholder.name = PlaceholderObjectName;
            placeholder.layer = avatarRoot.layer;
            placeholder.AddComponent<FilteredPlaceholderMarker>();

            Collider col = placeholder.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);

            placeholder.transform.SetParent(avatarRoot.transform, false);

            float scaleMult = Mathf.Clamp(_config.ScaleMultiplier.Value, 0.25f, 3.0f);
            float height = 1.25f;
            float radius = 0.55f;

            if (hasBounds)
            {
                Vector3 lossy = avatarRoot.transform.lossyScale;
                float sy = Mathf.Max(0.01f, Mathf.Abs(lossy.y));
                float sxz = Mathf.Max(0.01f, (Mathf.Abs(lossy.x) + Mathf.Abs(lossy.z)) * 0.5f);

                height = Mathf.Clamp(originalBounds.size.y / sy, 0.6f, 2.4f);
                radius = Mathf.Clamp(Mathf.Max(originalBounds.size.x, originalBounds.size.z) / sxz, 0.45f, 1.4f);
            }

            if (primitiveType == PrimitiveType.Capsule || primitiveType == PrimitiveType.Cylinder)
            {
                placeholder.transform.localScale = new Vector3(
                    radius * 0.75f * scaleMult,
                    height * 0.5f * scaleMult,
                    radius * 0.75f * scaleMult);
                placeholder.transform.localPosition = new Vector3(0f, height * 0.5f * scaleMult, 0f);
            }
            else
            {
                float diameter = Mathf.Clamp((height + radius) * 0.5f, 0.6f, 1.8f) * scaleMult;
                placeholder.transform.localScale = new Vector3(diameter * 0.85f, height * 0.85f * scaleMult, diameter * 0.85f);
                placeholder.transform.localPosition = new Vector3(0f, height * 0.45f * scaleMult, 0f);
            }

            placeholder.transform.localRotation = Quaternion.identity;

            Renderer renderer = placeholder.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetOrCreateMaterial();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = true;
            }

            return true;
        }

        private Material GetOrCreateMaterial()
        {
            if (_cachedMaterial != null) return _cachedMaterial;

            Color color;
            if (!ColorUtility.TryParseHtmlString(_config.ColorHex.Value, out color))
            {
                color = new Color(0.50f, 0.70f, 0.84f, 1f);
            }
            color.a = Mathf.Clamp(_config.Opacity.Value, 0.1f, 1.0f);

            Shader shader = Shader.Find("Standard");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = color;
                mat.SetFloat("_Mode", 2f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
                mat.SetFloat("_Glossiness", 0.2f);
                mat.SetFloat("_Metallic", 0.0f);
                _cachedMaterial = mat;
                return _cachedMaterial;
            }

            string[] fallbackShaders =
            {
                "Legacy Shaders/Transparent/Diffuse",
                "Sprites/Default",
                "UI/Default",
                "Unlit/Color"
            };

            for (int i = 0; i < fallbackShaders.Length; i++)
            {
                Shader fb = Shader.Find(fallbackShaders[i]);
                if (fb != null)
                {
                    Material mat = new Material(fb);
                    mat.color = color;
                    _cachedMaterial = mat;
                    return _cachedMaterial;
                }
            }

            Material defaultMat = new Material(Shader.Find("Diffuse"));
            defaultMat.color = color;
            _cachedMaterial = defaultMat;
            return _cachedMaterial;
        }

        private static bool IsPartOfPlaceholder(Transform t)
        {
            Transform cur = t;
            while (cur != null)
            {
                if (cur.name == PlaceholderObjectName || cur.GetComponent<FilteredPlaceholderMarker>() != null)
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static PrimitiveType ParsePrimitiveType(string shapeName)
        {
            if (string.IsNullOrEmpty(shapeName)) return PrimitiveType.Capsule;
            string norm = shapeName.Trim();
            if (string.Equals(norm, "Cube", StringComparison.OrdinalIgnoreCase)) return PrimitiveType.Cube;
            if (string.Equals(norm, "Sphere", StringComparison.OrdinalIgnoreCase)) return PrimitiveType.Sphere;
            if (string.Equals(norm, "Cylinder", StringComparison.OrdinalIgnoreCase)) return PrimitiveType.Cylinder;
            return PrimitiveType.Capsule;
        }
    }
}
