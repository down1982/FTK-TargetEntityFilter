// Lightweight in-memory fixtures. The production selector is compiled alongside this file.
using System;
using System.Collections.Generic;
using GridEditor;

public class HexLand
{
    public enum Type { Land, Sea, Blocked }
    public Type m_Type;
    public int m_ParentIndex, m_Index;
    public FTK_realm.ID GetRealm() => FTK_realm.ID.Local;
}

public static class GameLogic
{
    public static double GetEncounterRarity(string value) => value == "off" ? 0 : 1;
    public static bool IsValidInRealm(FTK_realm.ID realm, FTK_realm.ID[] include, FTK_realm.ID[] exclude) =>
        (include.Length == 0 || Array.IndexOf(include, realm) >= 0) && Array.IndexOf(exclude, realm) < 0;
}

namespace GridEditor
{
    public static class TableManager { public static object Instance = new object(); }
    public static class FTK_realm { public enum ID { Local, Other } }
    public class FTK_enemyCombat
    {
        public enum ID { None, Valid }
        public enum DestroyHex { None, EndOfTurn }
        public string m_ID, m_Rarity = "normal", name = "normal";
        public int m_EnemyLevel = 4;
        public bool m_SpawnLand = true, m_SpawnWater, m_SpawnNight = true, m_SpawnDay = true;
        public bool m_IsBoss, m_IsScourge;
        public DestroyHex m_DestroyHex;
        public FTK_realm.ID[] m_RealmInclude = new FTK_realm.ID[0], m_RealmExclude = new FTK_realm.ID[0];
        public FTK_enemyCombat m_EnemyAsset => this;
        public bool CanBeRandomized() => true;
        public static ID GetEnum(string id) => ID.Valid;
    }
    public class FTK_enemyCombatDB
    {
        public static readonly List<FTK_enemyCombat> Rows = new List<FTK_enemyCombat>();
        public static FTK_enemyCombatDB GetDB() => new FTK_enemyCombatDB();
        public FTK_enemyCombat GetEntryByStringID(string id) => Rows.Find(x => x.m_ID == id);
    }
}

namespace GameCache
{
    public static class Cache
    {
        public static class Enemies
        {
            public static List<FTK_enemyCombat> GetFromAll(int level) =>
                FTK_enemyCombatDB.Rows.FindAll(x => x.m_EnemyLevel == level);
        }
    }
}

namespace FTKTargetEntityFilter.Variant.SpawnReplacement
{
    public sealed partial class SpawnReplacementService
    {
        private readonly Random _rng = new Random(12);
        private readonly Settings _config = new Settings();
        private readonly Settings _rules = new Settings();
        private class Settings
        {
            public string Manual;
            public Settings FallbackReplacementEnemyId => this;
            public string Value;
            public bool TryGetManualReplacement(string id, out string result) { result = Manual; return result != null; }
            public bool ShouldFilterAssetName(string name) => name == "guarded";
        }
        private bool IsSuitableCandidate(FTK_enemyCombat c, FTK_enemyCombat original) => c != original;
        private static void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
        public static void RunChecks()
        {
            var svc = new SpawnReplacementService();
            var all = FTK_enemyCombatDB.Rows;
            all.Clear();
            var local = new[] { FTK_realm.ID.Local };
            all.Add(new FTK_enemyCombat { m_ID = "source" });
            all.Add(new FTK_enemyCombat { m_ID = "water", m_SpawnWater = true, m_SpawnLand = false, m_RealmInclude = local });
            all.Add(new FTK_enemyCombat { m_ID = "shore", m_SpawnWater = true, m_RealmInclude = local });
            all.Add(new FTK_enemyCombat { m_ID = "land", m_RealmInclude = local, m_SpawnNight = false });
            all.Add(new FTK_enemyCombat { m_ID = "general" });
            all.Add(new FTK_enemyCombat { m_ID = "excluded", m_RealmExclude = local });
            all.Add(new FTK_enemyCombat { m_ID = "guard", name = "guarded" });
            all.Add(new FTK_enemyCombat { m_ID = "unique", m_IsBoss = true });
            all.Add(new FTK_enemyCombat { m_ID = "disabled", m_Rarity = "off" });
            var sea = new SpawnSite(HexLand.Type.Sea, local[0], null);
            var land = new SpawnSite(HexLand.Type.Land, local[0], true);
            Func<SpawnSite,string> pick = site => svc.ChooseForSite("source", true, site);
            Check(pick(sea) == "water" && pick(land) == "shore", "terrain, night and regional preference");
            Check(pick(new SpawnSite(HexLand.Type.Blocked, local[0], null)) == null, "blocked tile");
            var seen = new HashSet<string>();
            for (int i = 0; i < 19; ++i)
            {
                var site = SpawnSite.FromTile(new HexLand { m_Index = i, m_ParentIndex = 7 });
                string first = pick(site);
                all.Reverse();
                Check(first == pick(site), "selection depends on enumeration order");
                seen.Add(first);
            }
            Check(seen.SetEquals(new[] { "land", "shore" }), "tied choices should vary by tile");
            foreach (string id in new[] { "water", "land", "excluded", "unique", "disabled", "guard", "missing" })
            {
                svc._rules.Manual = id;
                Check(pick(land) == "shore", "invalid manual choice accepted");
            }
            svc._rules.Manual = "general";
            Check(pick(land) == "general", "valid manual override");
            svc._rules.Manual = null;
            all.RemoveAll(e => e.m_ID != "source" && e.m_ID != "water");
            svc._config.Value = "water";
            Check(pick(land) == null, "wrong terrain fallback");
            var alternative = new FTK_enemyCombat { m_ID = "other", m_EnemyLevel = 2 };
            all.Add(alternative);
            Check(pick(land) == "other", "two-level fallback");
            alternative.m_EnemyLevel = 1;
            Check(pick(land) == null, "out-of-range fallback");
        }
    }
}
