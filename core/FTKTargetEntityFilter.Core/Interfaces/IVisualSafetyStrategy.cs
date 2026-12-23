using UnityEngine;

namespace FTKTargetEntityFilter.Core.Interfaces
{
    public interface IVisualSafetyStrategy
    {
        bool IsAvatarFiltered(CharacterEventListener avatar);
        void ApplyVisualReplacement(GameObject avatarRoot, bool isOverworld);
        void ReapplyHiddenState(GameObject avatarRoot);
        void RestoreOriginalVisuals(GameObject avatarRoot);
        void RebuildPlaceholder(GameObject avatarRoot, bool isOverworld);
        void InvalidateMaterialCache();
    }
}
