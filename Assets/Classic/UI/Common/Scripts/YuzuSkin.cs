using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    // Shared by prefab views (Ked.Samples.UI) and the Player shell (Assembly-CSharp).
    public static class YuzuSkin
    {
        public static readonly Color Ink = new Color32(16,52,103,255);
        static readonly System.Collections.Generic.Dictionary<string,Sprite> sprites = new();
        public static Sprite Asset(string key)
        {
            if (!sprites.TryGetValue(key,out var sprite) || !sprite)
            {
                sprite = Resources.Load<Sprite>("Yuzu/"+key);
                if (!sprite) throw new InvalidOperationException("Missing Yuzu sprite " + key);
                sprites[key] = sprite;
            }
            return sprite;
        }

        public static void Paint(Image target, string sprite)
        {
            if (!target) return;
            target.sprite = Asset(sprite);
            target.type = target.sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            target.color = Color.white;
        }
    }
}
