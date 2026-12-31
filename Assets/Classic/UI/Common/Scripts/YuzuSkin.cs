using System;
using UnityEngine;

namespace Ked.Samples.UI
{
    // Shared by prefab views (Ked.Samples.UI) and the Player shell (Assembly-CSharp).
    public static class YuzuSkin
    {
        public static readonly Color Ink = new Color32(32,32,32,255);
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
    }
}
