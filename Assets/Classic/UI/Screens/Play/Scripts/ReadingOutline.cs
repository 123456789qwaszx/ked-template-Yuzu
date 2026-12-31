using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

namespace Ked.Samples.UI
{
    public static class ReadingOutline
    {
        // 본문과 설정 미리보기가 같은 효과를 쓴다. 끌 때는 프리팹에 지정한 재질 설정을 복원한다.
        private sealed class OutlineDefaults
        {
            public float Width;
            public Color32 Color;
            public bool Enabled;
        }

        private static readonly ConditionalWeakTable<TMP_Text, OutlineDefaults> Outlines = new();
        private const string OutlineKeyword = "OUTLINE_ON";

        public static void SetOutline(TMP_Text text, bool on)
        {
            if (text == null || text.fontSharedMaterial == null || !text.fontSharedMaterial.HasProperty("_OutlineWidth"))
                return;
            if (on)
            {
                if (!Outlines.TryGetValue(text, out _))
                {
                    // fontMaterial은 이 글자 전용 인스턴스다. Mobile SDF는 키워드도 켜야 외곽선을 그린다.
                    Material material = text.fontMaterial;
                    Outlines.Add(text, new OutlineDefaults
                    {
                        Width = text.outlineWidth,
                        Color = text.outlineColor,
                        Enabled = material.IsKeywordEnabled(OutlineKeyword)
                    });
                    material.EnableKeyword(OutlineKeyword);
                    text.outlineWidth = Mathf.Max(text.outlineWidth, .15f);
                }
                RefreshOutlineColor(text);
            }
            else if (Outlines.TryGetValue(text, out var original))
            {
                if (!original.Enabled) text.fontMaterial.DisableKeyword(OutlineKeyword);
                text.outlineWidth = original.Width;
                text.outlineColor = original.Color;
                Outlines.Remove(text);
            }
        }

        internal static void RefreshOutlineColor(TMP_Text text)
        {
            if (Outlines.TryGetValue(text, out _))
                text.outlineColor = text.color.grayscale < .55f
                    ? new Color32(255, 255, 255, 245) : new Color32(20, 19, 23, 245);
        }
    }
}
