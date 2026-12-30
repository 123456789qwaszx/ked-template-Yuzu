using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class YuzuArtwork : AssetPostprocessor
{
    const string Root = "Assets/Classic/UI/Common/Resources/Yuzu/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root,StringComparison.Ordinal)) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.alphaIsTransparency = true;
        t.mipmapEnabled = false;
        t.wrapMode = TextureWrapMode.Clamp;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.npotScale = TextureImporterNPOTScale.None;
        t.spritePixelsPerUnit = 100;
        var settings = new TextureImporterSettings();
        t.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        t.SetTextureSettings(settings);
        var name = Path.GetFileNameWithoutExtension(assetPath);
        t.maxTextureSize = name == "citrus" ? 512 : 2048;
        t.spriteBorder = name switch
        {
            "panel" => new Vector4(44,46,44,44),
            "inset" or "tab" or "tabOn" => new Vector4(28,30,28,28),
            "ring" or "tile" => new Vector4(20,22,20,20),
            "rail" or "progress" => new Vector4(8,0,8,0),
            "choice" or "choiceOn" => new Vector4(56,53,56,52),
            "pearl" or "focus" or "navy" or "disabled" or "coral" or "lagoon" or "nameplate" => new Vector4(42,41,42,38),
            _ => Vector4.zero
        };
    }

    [MenuItem("Tools/KED/Yuzu/Open Player Scene")]
    public static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ClassicSceneUI.ScenePath);
        if (!Application.isBatchMode) EditorApplication.ExecuteMenuItem("Window/General/Game");
    }

    [MenuItem("Tools/KED/Yuzu/Show GUI Sprites")]
    public static void Sprites()
    {
        var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(Root.TrimEnd('/'));
        Selection.activeObject = folder;
        EditorGUIUtility.PingObject(folder);
    }

    [MenuItem("Tools/KED/Yuzu/Export GUI Package")]
    public static void Export()
    {
        Check();
        string file = "Yuzu-GUI-" + PlayerSettings.bundleVersion + ".unitypackage";
        var folder = Path.GetFullPath("Builds");
        Directory.CreateDirectory(folder);
        string output = Application.isBatchMode ? Path.Combine(folder,file)
            : EditorUtility.SaveFilePanel("Export Yuzu GUI", folder, Path.GetFileNameWithoutExtension(file), "unitypackage");
        if (string.IsNullOrEmpty(output)) return;
        AssetDatabase.ExportPackage(Root.TrimEnd('/'),output,ExportPackageOptions.Recurse);
        Debug.Log("YUZU_GUI_PACKAGE " + output);
    }

    [MenuItem("Tools/KED/Yuzu/Check Art")]
    public static void Check()
    {
        var files = Directory.GetFiles(Root,"*.png");
        foreach (var path in files)
        {
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(path.Replace('\\','/'));
            if (!icon || icon.rect.width < 8 || icon.rect.height < 8)
                throw new InvalidDataException("Missing GUI sprite " + path);
        }
        foreach (var key in new[]{"panel","pearl","coral","tabOn","choice","rail"})
            if (Resources.Load<Sprite>("Yuzu/"+key).border == Vector4.zero)
                throw new InvalidDataException("Missing nine-slice border on " + key);
        Debug.Log("YUZU_ART_OK " + files.Length);
    }
}
