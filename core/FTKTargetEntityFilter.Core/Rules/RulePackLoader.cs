using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FTKTargetEntityFilter.Core.Localization;

namespace FTKTargetEntityFilter.Core.Rules
{
    public static class RulePackLoader
    {
        public static List<RulePackData> LoadAll(string rulesDir)
        {
            var packs = new List<RulePackData>();
            if (string.IsNullOrEmpty(rulesDir) || !Directory.Exists(rulesDir))
            {
                return packs;
            }

            string[] files = Directory.GetFiles(rulesDir, "*.rules.json", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    string json = File.ReadAllText(files[i], Encoding.UTF8);
                    var map = LightweightJson.ParseObject(json);
                    var pack = new RulePackData();

                    object cat;
                    if (map.TryGetValue("categoryCode", out cat) && cat is string)
                    {
                        pack.CategoryCode = (string)cat;
                    }

                    CopyStringArray(map, "coreEnemyIds", pack.CoreEnemyIds);
                    CopyStringArray(map, "hybridEnemyIds", pack.HybridEnemyIds);
                    CopyStringArray(map, "themedHumanoidIds", pack.ThemedHumanoidIds);
                    CopyStringArray(map, "coreAssetPrefixes", pack.CoreAssetPrefixes);
                    CopyStringArray(map, "hybridAssetPrefixes", pack.HybridAssetPrefixes);
                    CopyStringArray(map, "hybridTalkingHeadIds", pack.HybridTalkingHeadIds);

                    packs.Add(pack);
                }
                catch (Exception ex)
                {
                    Plugin.Log?.LogWarning("[RulePackLoader] Failed to parse rule pack: " + ex.Message);
                }
            }

            return packs;
        }

        private static void CopyStringArray(Dictionary<string, object> map, string key, List<string> dest)
        {
            object raw;
            if (!map.TryGetValue(key, out raw)) return;

            var list = raw as List<string>;
            if (list == null) return;

            for (int i = 0; i < list.Count; i++)
            {
                string item = list[i];
                if (!string.IsNullOrEmpty(item))
                {
                    string trimmed = item.Trim();
                    if (trimmed.Length > 0)
                    {
                        dest.Add(trimmed);
                    }
                }
            }
        }
    }
}
