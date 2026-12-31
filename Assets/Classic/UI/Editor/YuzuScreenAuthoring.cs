using System;
using System.Linq;
using Ked.Samples.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Ked.Samples.UI.YuzuUI;
using Object = UnityEngine.Object;

// Build only the Yuzu-owned surfaces. Existing hand-authored screens remain intact.
public static partial class YuzuScreenAuthoring
{
    const string Screens = "Assets/Classic/UI/Screens/";
    const string Unit = Screens + "Yuzu/";
    const string Play = Screens + "Play/Prefabs/";
    static readonly string[] Tabs = { "BASIC","DISPLAY","GENERAL 1","GENERAL 2","TEXT","SOUND","DIALOG","MOUSE","KEYBOARD","GAMEPAD" };
    static readonly Type[] Pages = {
        typeof(YuzuBasicPage),
        typeof(YuzuDisplayPage),
        typeof(YuzuGeneralOnePage),
        typeof(YuzuGeneralTwoPage),
        typeof(YuzuTextPage),
        typeof(YuzuSoundPage),
        typeof(YuzuDialogsPage),
        typeof(YuzuMousePage),
        typeof(YuzuKeyboardPage),
        typeof(YuzuGamepadPage)
    };
    static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Classic/UI/Fonts/NotoSansKR-Medium SDF.asset");
    static void Placeholder() { }

    static RectTransform Area(string name, Transform parent = null)
    {
        var area = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        area.SetParent(parent,false);
        area.anchorMin = area.offsetMin = area.offsetMax = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.anchoredPosition = area.sizeDelta = Vector2.zero;
        return area;
    }

    static RectTransform Frame(string name, Transform parent = null)
    {
        var frame = Area(name,parent);
        frame.anchorMin = frame.anchorMax = Vector2.one * .5f;
        frame.sizeDelta = new Vector2(1920,1080);
        return frame;
    }

    static GameObject Save(RectTransform rect, string folder)
    {
        foreach (Transform child in rect.GetComponentsInChildren<Transform>(true))
            if (!PrefabUtility.IsPartOfPrefabInstance(child)) child.gameObject.layer = 5;
        string file = folder + rect.name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(rect.gameObject,file);
        Object.DestroyImmediate(rect.gameObject);
        if (!prefab) throw new InvalidOperationException(file);
        return prefab;
    }

    static void Keyboard(YuzuKeyboardPage page, YuzuUI surface)
    {
        var commands = new[] {
            YuzuCommand.Save, YuzuCommand.Load, YuzuCommand.QuickSave, YuzuCommand.QuickLoad,
            YuzuCommand.Settings, YuzuCommand.Fullscreen, YuzuCommand.Advance, YuzuCommand.Auto,
            YuzuCommand.Skip, YuzuCommand.PreviousLine, YuzuCommand.PreviousScene, YuzuCommand.PreviousChoice,
            YuzuCommand.NextScene, YuzuCommand.NextChoice, YuzuCommand.Backlog, YuzuCommand.Flowchart,
            YuzuCommand.Title, YuzuCommand.Volume, YuzuCommand.HideWindow, YuzuCommand.ReplayVoice,
            YuzuCommand.FavoriteVoice, YuzuCommand.Pin, YuzuCommand.Customize
        };
        page.rows = new YuzuKeyboardPage.BindingRow[commands.Length];
        page.extras = new YuzuButton[commands.Length];
        for (int i=0; i<commands.Length; i++)
        {
            var id = commands[i];
            float x=100+i/9*579, y=187+i%9*77;
            surface.Stamp("inset",x,y,560,68);
            var name=surface.Label(id.ToString(),x+14,y,206,68,22,TextAlignmentOptions.Left,Ink,true);
            name.name = id+"Label";
            name.enableAutoSizing=true;
            name.fontSizeMin=15;
            name.fontSizeMax=22;
            YuzuButton KeyAt(int slot)
            {
                var key=surface.Key("—",x+221+slot*111,y+4,108,60,Placeholder,false,20,"tile");
                key.name=id+"Slot"+slot;
                var text=key.GetComponentInChildren<TMP_Text>();
                text.enableAutoSizing=true;
                text.fontSizeMin=13;
                text.fontSizeMax=21;
                return key;
            }
            page.rows[i]=new YuzuKeyboardPage.BindingRow {command=id,title=name,first=KeyAt(0),second=KeyAt(1)};
            page.extras[i]=KeyAt(2);
            page.extras[i].gameObject.SetActive(false);
        }
        page.reserved=new TMP_Text[4];
        for (int i=0;i<4;i++)
        {
            float y=187+(5+i)*77;
            surface.Stamp("inset",1258,y,560,68);
            page.reserved[i]=surface.Label("Fixed",1272,y,524,68,21,TextAlignmentOptions.Left,Muted,true);
            page.reserved[i].name="Fixed"+i;
        }
        page.instructions=surface.Label("",100,887,1718,65,23,TextAlignmentOptions.Center,Blue);
    }

    static GameObject Panel()
    {
        var root = Area(nameof(YuzuSettingsPanel));
        var panel = root.gameObject.AddComponent<YuzuSettingsPanel>();
        var frame = Frame("SettingsFrame",root);
        var ui = YuzuUI.In(frame,Font);
        ui.Box(-1800,-1080,5520,3240,Hex("ABDFFA"),0).raycastTarget = true;
        ui.Stamp("sea",0,0,1920,1080);
        ui.Stamp("panel",50,132,1820,847);
        ui.Stamp("inset",50,993,710,66);
        panel.citrus=ui.Stamp("citrus",1780,862,134,134).gameObject;
        ui.Stamp("navy",36,28,374,91);
        ui.Stamp("icon-settings",65,48,46,46);
        ui.Label("SETTINGS",120,32,279,76,38,TextAlignmentOptions.Center,Color.white,true);
        panel.tabs=Tabs.Select((t,i)=>ui.Key(t,439+i*143,62,139,80,Placeholder,i==0,19,i==0?"tabOn":"tab")).ToArray();
        panel.help=ui.Label("Tab / Shift+Tab     Esc",78,992,670,65,22,TextAlignmentOptions.Left);
        panel.resetAll=ui.Key("Reset all",812,996,287,60,Placeholder);
        panel.resetDevice=ui.Key("Defaults",1115,996,354,60,Placeholder);
        panel.back=ui.Key("Return",1560,996,300,60,Placeholder,false,25);
        var pages = Area("PageRoot",frame);
        foreach (var type in Pages)
        {
            var node = Area(type.Name);
            var page = (YuzuSettingsPage)node.gameObject.AddComponent(type);
            var content = Area("Content",node);
            Fields(page,YuzuUI.In(content,Font));
            node.gameObject.SetActive(false);
            PrefabUtility.InstantiatePrefab(Save(node,Unit+"Prefabs/"),pages);
        }
        return Save(root,Unit+"Prefabs/");
    }

    static void Popups(YuzuHudView view,RectTransform root)
    {
        var popup=root.gameObject.AddComponent<YuzuQuickPopupView>();
        view.popup=popup;
        var surface=YuzuUI.In(root,Font);
        YuzuUI Body(string name,float x,out YuzuQuickPopupView.Body body)
        {
            var plate=surface.Stamp("panel",x,666,566,352);
            plate.raycastTarget=true;
            plate.name=name;
            var ui=YuzuUI.In(plate.rectTransform,Font);
            body=new YuzuQuickPopupView.Body {
                frame=plate.rectTransform,close=ui.Key("×",489,30,52,42,Placeholder)
            };
            return ui;
        }
        var load=Body("Load",692,out popup.load);
        popup.heading=load.Label("Quick / Manual",28,27,440,48,22);
        popup.slots=Enumerable.Range(0,12).Select(i=>
            load.Key(i==0?"Q":i.ToString("00"),27+i%4*128,89+i/4*80,121,68,Placeholder,i==0,22)).ToArray();
        var sound=Body("Volume",1332,out popup.sound);
        popup.volume=new[]{"Master","Music","Voice","Effects"}.Select((title,i)=>
            sound.Range(title,30,29+i*77,442,.8f,0,1,null)).ToArray();
        var settings=Body("Settings",814,out popup.settings);
        popup.speed=settings.Range("Text speed",28,30,440,20,10,90,null,"0");
        popup.delay=settings.Range("Auto delay",28,117,440,1.5f,.5f,5,null,"0.0");
        popup.opacity=settings.Range("Window opacity",28,204,440,1,0,1,null);
        popup.skip=settings.Key("Read only",30,294,437,38,Placeholder,false,19);
        popup.load.frame.gameObject.SetActive(false);
        popup.sound.frame.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
    }

    static void Hud()
    {
        var rect = Frame(nameof(YuzuHudView));
        var view = rect.gameObject.AddComponent<YuzuHudView>();
        var hud = YuzuUI.In(rect,Font);
        view.chapterPlate = hud.Stamp("navy",35,46,391,77);
        view.chapterText = hud.Label("CHAPTER",55,48,349,69,28,TextAlignmentOptions.Center,Color.white,true);
        view.seal = hud.Stamp("citrus",74,831,176,176);
        hud.Stamp("dock",0,1020,1920,60);
        view.hint = hud.Label("",119,1020,247,59,20,TextAlignmentOptions.Center,Color.white);
        view.hint.enableAutoSizing=true;
        view.hint.fontSizeMin=14;
        view.hint.fontSizeMax=20;
        view.modeText = hud.Label("",12,1020,114,59,16,TextAlignmentOptions.Center,Hex("FFF5AB"),true);
        view.voiceMeter = hud.Stamp("pulse",1573,792,201,51);
        var actions = new[] {
            YuzuCommand.Pin, YuzuCommand.Customize, YuzuCommand.Save, YuzuCommand.Load,
            YuzuCommand.QuickSave, YuzuCommand.QuickLoad, YuzuCommand.Settings, YuzuCommand.PreviousChoice,
            YuzuCommand.PreviousScene, YuzuCommand.Backlog, YuzuCommand.PreviousLine, YuzuCommand.Advance,
            YuzuCommand.Auto, YuzuCommand.Skip, YuzuCommand.NextScene, YuzuCommand.NextChoice,
            YuzuCommand.Flowchart, YuzuCommand.Volume, YuzuCommand.ReplayVoice,
            YuzuCommand.FavoriteVoice, YuzuCommand.HideWindow, YuzuCommand.Title
        };
        view.controls = new YuzuHudView.Control[actions.Length];
        string[] labels = { "", "", "SAVE","LOAD","Q.SAVE","Q.LOAD","SYSTEM","","","LOG","","","AUTO","SKIP","","","","","","","","" };
        string[] icons = { "pin","adjust",null,null,null,null,null,"prev3","prev2",null,"prev1","next1",null,null,
            "next2","next3","flow","volume","voice","star","eye","home" };
        int[] widths = {57,57,84,86,104,107,116,56,56,78,56,56,86,79,56,56,59,59,57,57,57,57};
        float x = 1910-widths.Sum();
        for (int i=0;i<labels.Length;i++)
        {
            var id=actions[i];
            float w = widths[i];
            var key = hud.Key(labels[i],x,1025,w-3,52,Placeholder,false,20,"dock");
            view.controls[i] = new YuzuHudView.Control { command = id, button = key };
            key.name = id.ToString();
            if (icons[i]!=null)
            {
                var glyph = hud.Stamp("icon-"+icons[i],x+w/2-16,1035,29,29);
                glyph.transform.SetParent(key.transform,true);
                key.Decorate(glyph);
            }
            if (i is 2 or 7 or 16 or 20) hud.Box(x-2,1036,2,28,Hex("7AD3E0"),0);
            key.navigation = new Navigation { mode = Navigation.Mode.None };

            x += widths[i];
        }
        Popups(view,Area("QuickPopup",rect));
        var prefab=Save(rect,Play);
        string file=Play+"PlayScreen.prefab";
        using var stage = new PrefabUtility.EditPrefabContentsScope(file);
        if (!stage.prefabContentsRoot.GetComponentInChildren<YuzuHudView>(true))
            PrefabUtility.InstantiatePrefab(prefab,stage.prefabContentsRoot.transform);
    }

    // Batch only. Never replace a designer's open scene.
    public static void Build()
    {
        if (!Application.isBatchMode || !UIPrefabs.CanBuild(out _)) throw new InvalidOperationException();
        UIPrefabs.EnsureFolder(Unit+"Prefabs");
        UIPrefabs.EnsureFolder(Unit+"Presentation");
        var panel=Panel();
        Hud();
        var scene=EditorSceneManager.OpenScene(ClassicSceneUI.ScenePath);
        var host=Object.FindFirstObjectByType<KedUIHost>();
        using var data=new SerializedObject(host);
        var layer=(Transform)data.FindProperty("panelLayer").objectReferenceValue;
        if (!host.GetComponentInChildren<YuzuSettingsPanel>(true))
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(panel,layer);
            instance.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            var changes=PrefabUtility.GetPropertyModifications(instance);
            PrefabUtility.SetPropertyModifications(instance,changes.Where(c=>c.propertyPath=="m_IsActive").ToArray());
        }
        var specs=data.FindProperty("presentations");
        foreach (var type in Pages.Append(typeof(YuzuSettingsPanel)))
        {
            string id=UIViewKey.Of(type);
            string path=Unit+"Presentation/"+id+"Presentation.asset";
            var spec=AssetDatabase.LoadAssetAtPath<UIPresentationSpec>(path);
            if (!spec)
            {
                spec=ScriptableObject.CreateInstance<UIPresentationSpec>();
                spec.presentationId=id;
                AssetDatabase.CreateAsset(spec,path);
            }
            if (!host.Presentations.Contains(spec)) {
                int index=specs.arraySize;
                specs.arraySize=index+1;
                specs.GetArrayElementAtIndex(index).objectReferenceValue=spec;
            }
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        if (!ClassicSceneUI.Validate(out var result)) throw new InvalidOperationException(result);
        Debug.Log("YUZU_SURFACES_OK "+result);
    }
}
