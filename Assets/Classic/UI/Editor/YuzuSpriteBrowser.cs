using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class YuzuSpriteBrowser : EditorWindow
{
    const string Root = "Assets/Classic/UI/Common/Resources/Yuzu";
    string query = "";
    Vector2 scroll;
    Sprite[] sprites;
    int group;

    [MenuItem("Tools/KED/Yuzu/GUI Library")]
    static void Open() => GetWindow<YuzuSpriteBrowser>("Yuzu GUI");

    void OnEnable() => RefreshSprites();
    void OnProjectChange() => RefreshSprites();
    void RefreshSprites()
    {
        sprites = AssetDatabase.FindAssets("t:Sprite", new[]{Root})
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path=>path)
            .Select(AssetDatabase.LoadAssetAtPath<Sprite>).Where(item=>item).ToArray();
        Repaint();
    }

    void OnGUI()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Open scene",EditorStyles.toolbarButton)) YuzuArtwork.Open();
            }
            if (GUILayout.Button("Check sprites",EditorStyles.toolbarButton)) YuzuArtwork.Check();
            GUILayout.FlexibleSpace();
            query = GUILayout.TextField(query,EditorStyles.toolbarSearchField,GUILayout.MinWidth(75));
        }
        group = GUILayout.Toolbar(group,new[]{"All","Illustrations","Controls","Icons"});
        int columns = Mathf.Max(1,Mathf.FloorToInt((position.width-18)/156));
        float width = Mathf.Max(120,(position.width-18)/columns);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        int i = 0;
        foreach (var sprite in sprites)
        {
            if (!sprite) continue;
            string name = sprite.name;
            int category = name.StartsWith("icon-") ? 3 : name is "frequency" or "citrus" or "sea" ? 1 : 2;
            if (group!=0 && category!=group || !name.Contains(query,System.StringComparison.OrdinalIgnoreCase)) continue;
            int col = i%columns;
            if (col==0) EditorGUILayout.BeginHorizontal();
            Rect cell = GUILayoutUtility.GetRect(width,128,GUILayout.ExpandWidth(false));
            GUI.Box(cell,GUIContent.none);
            var area = new Rect(cell.x+7,cell.y+5,width-14,83);
            EditorGUI.DrawRect(area,new Color(.11f,.25f,.39f));
            GUI.DrawTexture(area,sprite.texture,ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(cell.x,cell.y+89,width,18),name,EditorStyles.centeredGreyMiniLabel);
            string border = sprite.border!=Vector4.zero ? "   9-slice" : "";
            GUI.Label(new Rect(cell.x,cell.y+105,width,17),$"{sprite.rect.width} × {sprite.rect.height}"+border,EditorStyles.centeredGreyMiniLabel);
            if (GUI.Button(cell,GUIContent.none,GUIStyle.none))
            {
                Selection.activeObject = sprite;
                EditorGUIUtility.PingObject(sprite);
            }
            if (col==columns-1) EditorGUILayout.EndHorizontal();
            i++;
        }
        if (i%columns!=0) EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndScrollView();
    }
}
