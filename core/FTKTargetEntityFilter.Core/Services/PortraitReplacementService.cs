using System;
using FTKTargetEntityFilter.Core.Config;
using UnityEngine;

namespace FTKTargetEntityFilter.Core.Services
{
    public sealed class PortraitReplacementService
    {
        private readonly ModConfig _config;
        private Texture2D _cachedSolidTexture;
        private Sprite _cachedSolidSprite;

        public PortraitReplacementService(ModConfig config)
        {
            _config = config;
        }

        public Texture2D GetPlaceholderTexture()
        {
            try
            {
                if (_config.UseBuiltInUnknownIcon.Value &&
                    FTKUI.Instance != null &&
                    FTKUI.Instance.m_EncounterUnknown != null &&
                    FTKUI.Instance.m_EncounterUnknown.texture != null)
                {
                    return FTKUI.Instance.m_EncounterUnknown.texture;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilter] Could not read built-in unknown icon: " + ex.Message);
            }

            return GetOrCreateSolidTexture();
        }

        public Sprite GetPlaceholderSprite()
        {
            try
            {
                if (_config.UseBuiltInUnknownIcon.Value &&
                    FTKUI.Instance != null &&
                    FTKUI.Instance.m_EncounterUnknown != null)
                {
                    return FTKUI.Instance.m_EncounterUnknown;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilter] Could not read built-in unknown sprite: " + ex.Message);
            }

            if (_cachedSolidSprite == null)
            {
                Texture2D tex = GetOrCreateSolidTexture();
                _cachedSolidSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f));
            }

            return _cachedSolidSprite;
        }

        public void FillTargetTexture(Texture2D dest)
        {
            if (dest == null) return;

            try
            {
                if (_config.UseBuiltInUnknownIcon.Value &&
                    FTKUI.Instance != null &&
                    FTKUI.Instance.m_EncounterUnknown != null &&
                    FTKUI.Instance.m_EncounterUnknown.texture != null)
                {
                    if (TryBlitIntoTexture(FTKUI.Instance.m_EncounterUnknown.texture, dest))
                    {
                        return;
                    }
                }

                FillSolidWithBorder(dest, ParsePortraitColor());
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("[PortraitFilter] Exception while filling portrait texture: " + ex.Message);
            }
        }

        private static bool TryBlitIntoTexture(Texture source, Texture2D dest)
        {
            if (source == null || dest == null || dest.width <= 0 || dest.height <= 0) return false;

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture rt = null;
            try
            {
                rt = RenderTexture.GetTemporary(dest.width, dest.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                dest.ReadPixels(new Rect(0f, 0f, dest.width, dest.height), 0, 0);
                dest.Apply(false, false);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
        }

        private Texture2D GetOrCreateSolidTexture()
        {
            if (_cachedSolidTexture != null) return _cachedSolidTexture;

            Texture2D tex = new Texture2D(64, 64, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            FillSolidWithBorder(tex, ParsePortraitColor());
            _cachedSolidTexture = tex;
            return _cachedSolidTexture;
        }

        private Color ParsePortraitColor()
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(_config.PortraitColorHex.Value, out color))
            {
                color = new Color(0.36f, 0.43f, 0.49f, 1f);
            }
            color.a = 1f;
            return color;
        }

        private static void FillSolidWithBorder(Texture2D tex, Color baseColor)
        {
            int w = tex.width;
            int h = tex.height;
            if (w <= 0 || h <= 0) return;

            Color32 fill = baseColor;
            Color32 border = new Color(
                Mathf.Clamp01(baseColor.r * 0.72f),
                Mathf.Clamp01(baseColor.g * 0.72f),
                Mathf.Clamp01(baseColor.b * 0.72f),
                1f);

            int borderWidth = Math.Max(1, Math.Min(w, h) / 16);
            Color32[] pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                bool isBorderY = y < borderWidth || y >= h - borderWidth;
                int rowOffset = y * w;
                for (int x = 0; x < w; x++)
                {
                    bool isBorderX = x < borderWidth || x >= w - borderWidth;
                    pixels[rowOffset + x] = (isBorderX || isBorderY) ? border : fill;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
        }
    }
}
