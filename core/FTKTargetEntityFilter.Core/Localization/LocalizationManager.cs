using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace FTKTargetEntityFilter.Core.Localization
{
    public sealed class LocalizationManager
    {
        private readonly Dictionary<string, string> _fallback = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _active = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string ActiveLocale { get; private set; }

        public LocalizationManager(string localesDir, string preferredLocale)
        {
            ActiveLocale = ResolveLocaleCode(preferredLocale);
            LoadFile(Path.Combine(localesDir, "en-US.json"), _fallback);

            if (!string.Equals(ActiveLocale, "en-US", StringComparison.OrdinalIgnoreCase))
            {
                LoadFile(Path.Combine(localesDir, ActiveLocale + ".json"), _active);
            }
        }

        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            string val;
            if (_active.TryGetValue(key, out val) && !string.IsNullOrEmpty(val))
            {
                return val;
            }
            if (_fallback.TryGetValue(key, out val) && !string.IsNullOrEmpty(val))
            {
                return val;
            }
            return key;
        }

        public string Format(string key, params object[] args)
        {
            string template = Get(key);
            if (args == null || args.Length == 0) return template;

            try
            {
                return string.Format(template, args);
            }
            catch
            {
                return template;
            }
        }

        private static string ResolveLocaleCode(string preferred)
        {
            if (!string.IsNullOrEmpty(preferred))
            {
                string norm = preferred.Trim();
                if (!string.Equals(norm, "auto", StringComparison.OrdinalIgnoreCase))
                {
                    if (norm.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return "zh-CN";
                    if (norm.StartsWith("en", StringComparison.OrdinalIgnoreCase)) return "en-US";
                    return norm;
                }
            }

            try
            {
                SystemLanguage sysLang = Application.systemLanguage;
                if (sysLang == SystemLanguage.Chinese ||
                    sysLang == SystemLanguage.ChineseSimplified ||
                    sysLang == SystemLanguage.ChineseTraditional)
                {
                    return "zh-CN";
                }
            }
            catch
            {
                // Ignore Unity language probe errors during early init
            }

            try
            {
                string uiName = CultureInfo.CurrentUICulture != null ? CultureInfo.CurrentUICulture.Name : "en-US";
                if (uiName.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                {
                    return "zh-CN";
                }
            }
            catch
            {
                // Ignore culture probe errors
            }

            return "en-US";
        }

        private static void LoadFile(string path, Dictionary<string, string> target)
        {
            try
            {
                if (!File.Exists(path)) return;
                string json = File.ReadAllText(path, Encoding.UTF8);
                var parsed = LightweightJson.ParseStringMap(json);
                foreach (var kv in parsed)
                {
                    target[kv.Key] = kv.Value;
                }
            }
            catch
            {
                // Keep fallback safe
            }
        }
    }
}
