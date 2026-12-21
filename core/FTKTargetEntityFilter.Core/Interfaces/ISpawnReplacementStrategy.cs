using System.Collections.Generic;
using GridEditor;

namespace FTKTargetEntityFilter.Core.Interfaces
{
    public interface ISpawnReplacementStrategy
    {
        bool TryReplaceEnemyId(string originalId, bool deterministic, out string replacementId);
        bool TryReplaceEnemyEnum(FTK_enemyCombat.ID originalEnum, bool deterministic, out FTK_enemyCombat.ID replacementEnum);
        void SanitizeEnumList(List<FTK_enemyCombat.ID> list, bool deterministic);
        FTK_enemyCombat.ID[] SanitizeEnumArrayCopy(FTK_enemyCombat.ID[] source, bool deterministic);
        void SanitizeStringArray(string[] array, bool deterministic);
        void ClearCache();
    }
}
