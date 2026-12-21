using System.Collections.Generic;

namespace FTKTargetEntityFilter.Core.Rules
{
    public sealed class RulePackData
    {
        public string CategoryCode { get; set; }
        public List<string> CoreEnemyIds { get; } = new List<string>();
        public List<string> HybridEnemyIds { get; } = new List<string>();
        public List<string> ThemedHumanoidIds { get; } = new List<string>();
        public List<string> CoreAssetPrefixes { get; } = new List<string>();
        public List<string> HybridAssetPrefixes { get; } = new List<string>();
        public List<string> HybridTalkingHeadIds { get; } = new List<string>();
    }
}
