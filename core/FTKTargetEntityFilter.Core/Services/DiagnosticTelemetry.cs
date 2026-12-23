using System.Collections.Generic;

namespace FTKTargetEntityFilter.Core.Services
{
    public sealed class DiagnosticTelemetry
    {
        private const int MaxRecentEvents = 8;
        private readonly object _sync = new object();
        private readonly List<string> _recentEvents = new List<string>();

        public int SpawnReplacedCount { get; private set; }
        public int VisualReplacedCount { get; private set; }
        public int PortraitReplacedCount { get; private set; }

        public IList<string> GetRecentEvents()
        {
            lock (_sync)
            {
                return new List<string>(_recentEvents);
            }
        }

        public void RecordSpawnReplace(string sanitizedLabel, string normalEnemyId)
        {
            lock (_sync)
            {
                SpawnReplacedCount++;
                AddEventLocked(string.Format("[Spawn] {0} -> {1}", sanitizedLabel, normalEnemyId));
            }
        }

        public void RecordVisualReplace(string contextTag)
        {
            lock (_sync)
            {
                VisualReplacedCount++;
                AddEventLocked("[Visual] " + contextTag);
            }

            if (Plugin.ModCfg != null && Plugin.ModCfg.VerboseLogging.Value)
            {
                Plugin.Log?.LogInfo("[VisualReplace] " + contextTag);
            }
        }

        public void RecordPortraitReplace(string contextTag)
        {
            lock (_sync)
            {
                PortraitReplacedCount++;
                AddEventLocked("[Portrait] " + contextTag);
            }

            if (Plugin.ModCfg != null && Plugin.ModCfg.VerboseLogging.Value)
            {
                Plugin.Log?.LogInfo("[PortraitReplace] " + contextTag);
            }
        }

        public void RecordNotice(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            lock (_sync)
            {
                AddEventLocked(message);
            }
        }

        private void AddEventLocked(string entry)
        {
            _recentEvents.Add(entry);
            while (_recentEvents.Count > MaxRecentEvents)
            {
                _recentEvents.RemoveAt(0);
            }
        }
    }
}
