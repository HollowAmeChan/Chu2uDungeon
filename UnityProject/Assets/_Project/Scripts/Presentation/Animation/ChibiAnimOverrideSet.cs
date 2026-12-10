using System;
using UnityEngine;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Per-character override table allowing individual characters (KomatsuMidori, Chu2u, Sumire)
    /// to override specific universal clips or remap per-animation expression slots (e.g. Unique 16..23)
    /// while sharing 100% of the universal 20-animation library.
    /// </summary>
    [CreateAssetMenu(menuName = "Chu2uDungeon/Animation/Chibi Anim Override Set", fileName = "Override_Character")]
    public sealed class ChibiAnimOverrideSet : ScriptableObject
    {
        [Serializable]
        public struct ClipOverride
        {
            public ChibiAnimId animId;
            public ChibiAnimClip clip;
        }

        [Serializable]
        public struct ExpressionOverride
        {
            public ChibiAnimId animId;
            [Tooltip("Expression index (0..15 Common, 16..23 Character Unique) applied during expressive frames.")]
            public int expressionSlot;
        }

        public string characterId = "Chibi";
        public string[] uniqueExpressionLabels = new string[8];
        public ClipOverride[] clipOverrides = Array.Empty<ClipOverride>();
        public ExpressionOverride[] expressionOverrides = Array.Empty<ExpressionOverride>();

        public ChibiAnimClip TryGetClipOverride(ChibiAnimId id)
        {
            if (clipOverrides == null) return null;
            for (int i = 0; i < clipOverrides.Length; i++)
            {
                if (clipOverrides[i].animId == id && clipOverrides[i].clip != null)
                    return clipOverrides[i].clip;
            }
            return null;
        }

        public bool TryGetExpressionOverride(ChibiAnimId id, out int exprSlot)
        {
            if (expressionOverrides != null)
            {
                for (int i = 0; i < expressionOverrides.Length; i++)
                {
                    if (expressionOverrides[i].animId == id)
                    {
                        exprSlot = expressionOverrides[i].expressionSlot;
                        return true;
                    }
                }
            }
            exprSlot = -1;
            return false;
        }
    }
}
