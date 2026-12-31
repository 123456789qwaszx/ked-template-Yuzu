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
        var commands = YuzuCommands.Keyboard;
        page.rows = new YuzuKeyboardPage.BindingRow[commands.Length];
        page.extras = new YuzuButton[commands.Length];
        for (int i=0; i<commands.Length; i++)
        {
            var id = commands[i];
            float x=100+i/10*579, y=177+i%10*72;
            surface.Stamp("inset",x,y,560,64);
            var name=surface.Label(id.ToString(),x+14,y,215,64,22,TextAlignmentOptions.Left,Ink,true);
            name.name = id+"Label";
            name.enableAutoSizing=true;
            name.fontSizeMin=15;
            name.fontSizeMax=22;
            YuzuButton KeyAt(int slot)
            {
                var key=surface.Key("—",x+229+slot*108,y+3,106,58,Placeholder,false,20,"tile");
                key.name=id+"Slot"+slot;
                var text=key.GetComponentInChildren<TMP_Text>();
                text.enableAutoSizing=true;
                text.textWrappingMode=TextWrappingModes.NoWrap;
                text.fontSizeMin=13;
                text.fontSizeMax=21;
                return key;
            }
            page.rows[i]=new YuzuKeyboardPage.BindingRow {command=id,title=name,first=KeyAt(0),second=KeyAt(1)};
            page.extras[i]=KeyAt(2);
            page.extras[i].gameObject.SetActive(false);
        }
        // Compact map of eligible keys. The fixed keys are shown on the command rows.
        var guide=YuzuUI.In(Rect(surface.Root,"Key guide",1268,685,556,138),Font);
        string[] lines={"1234567890","QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
        for(int row=0;row<5;row++)
        {
            int count=row==0 ? 12 : lines[row-1].Length;
            for(int col=0;col<count;col++)
            {
                float x=(12-count)*14+col*28;
                string key=row==0 ? "F"+(col+1) : lines[row-1][col].ToString();
                guide.Box(x,row*27,26,25,Hex("D1EAF5"),3).name="Key "+key;
                guide.Label(key,x,row*27,26,25,row==0 ? 13 : 16,TextAlignmentOptions.Center,Ink,true).name=key;
            }
        }
        page.reserved=new TMP_Text[3];
        for (int i=0;i<3;i++)
        {
            float y=685+i*44;
            page.reserved[i]=surface.Label("Fixed",1612,y,222,44,17,TextAlignmentOptions.Center,Muted,true);
            page.reserved[i].name="Fixed"+i;
        }
        page.legacy=YuzuCommands.LegacyKeyboard.Select((id,index)=>
        {
            var key=surface.Key(id.ToString(),1267+index*184,826,183,53,Placeholder);
            var label=key.GetComponentInChildren<TMP_Text>();
            label.enableAutoSizing=true;
            label.fontSizeMin=12;
            label.fontSizeMax=20;
            key.gameObject.SetActive(false);
            return key;
        }).ToArray();
        page.instructions=surface.Label("",100,887,1718,65,23,TextAlignmentOptions.Center,Blue);
    }

    static GameObject Panel()
    {
        var root = Area(nameof(YuzuSettingsPanel));
        var panel = root.gameObject.AddComponent<YuzuSettingsPanel>();
        var frame = Frame("SettingsFrame",root);
        var ui = YuzuUI.In(frame,Font);
        ui.Box(-1800,-1080,5520,3240,Paper,0).raycastTarget = true;
        ui.Stamp("panel",50,132,1820,847);
        ui.Stamp("inset",50,993,710,66);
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
        popup.group=root.gameObject.AddComponent<CanvasGroup>();
        YuzuUI Body(string name,float x,float w,float h,out YuzuQuickPopupView.Body body)
        {
            var plate=surface.Stamp("panel",x,1001-h,w,h);
            plate.raycastTarget=true;
            plate.name=name;
            var ui=YuzuUI.In(plate.rectTransform,Font);
            body=new YuzuQuickPopupView.Body {
                frame=plate.rectTransform,close=ui.Key("×",w-51,13,39,36,Placeholder,false,18)
            };
            return ui;
        }
        var load=Body("Load",692,452,252,out popup.load);
        popup.heading=load.Label("Quick saves",25,12,360,36,19);
        popup.slots=Enumerable.Range(0,12).Select(i=>
            load.Key($"Q {i+1:00}",21+i%4*104,52+i/4*61,99,57,Placeholder,i==0,19)).ToArray();
        RangeRow Compact(YuzuUI ui,string name,int index,float level=.8f,float min=0,float max=1,string format="P0")
        {
            float y=17+index*46;
            int first=ui.Root.childCount;
            var row=ui.Range(name,185,y-40,236,level,min,max,null,format);
            row.title.rectTransform.anchoredPosition=new Vector2(18,-y);
            row.title.rectTransform.sizeDelta=new Vector2(173,39);
            row.title.fontSize=19;
            var bg=(RectTransform)ui.Root.GetChild(first+1);
            bg.anchoredPosition=new Vector2(423,-y);
            bg.sizeDelta=new Vector2(76,40);
            row.output.rectTransform.anchoredPosition=bg.anchoredPosition;
            row.output.rectTransform.sizeDelta=bg.sizeDelta;
            row.output.fontSize=17;
            return row;
        }
        var sound=Body("Volume",1340,556,211,out popup.sound);
        popup.volume=new[]{"Master","Music","Voice","Effects"}.Select((title,i)=>Compact(sound,title,i)).ToArray();
        var settings=Body("Settings",814,556,211,out popup.settings);
        popup.speed=Compact(settings,"Text speed",0,20,10,90,"0");
        popup.delay=Compact(settings,"Auto delay",1,1.5f,.5f,5,"0.0");
        popup.opacity=Compact(settings,"Window opacity",2,1);
        popup.skip=settings.Key("Read only",45,156,218,39,Placeholder,false,19);
        popup.all=settings.Key("All text",278,156,218,39,Placeholder,false,19);
        var secondary=Body("Alternate",580,286,93,out popup.secondary);
        popup.alternate=secondary.Key("Direct save",15,13,218,68,Placeholder,false,19);
        popup.secondary.frame.gameObject.SetActive(false);
        popup.pointer=surface.Stamp("icon-next1",0,0,24,24,Blue).rectTransform;
        popup.pointer.pivot=Vector2.one*.5f;
        popup.pointer.localRotation=Quaternion.Euler(0,0,-90);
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
        view.controlBounds = Area(nameof(PlayScreen.Refs.HudControls), rect);
        view.controlBounds.anchorMin = view.controlBounds.anchorMax = view.controlBounds.pivot = Vector2.up;
        view.controlBounds.anchoredPosition = new Vector2(540, -1036);
        view.controlBounds.sizeDelta = new Vector2(1287.72f, 43.68f);
        view.controlBounds.gameObject.SetActive(false);
        view.hint = hud.Label("",119,1020,247,59,20,TextAlignmentOptions.Center,Color.white);
        view.hint.enableAutoSizing=true;
        view.hint.fontSizeMin=14;
        view.hint.fontSizeMax=20;
        view.modeText = hud.Label("",12,1020,114,59,16,TextAlignmentOptions.Center,Hex("FFF5AB"),true);
        view.voiceMeter = hud.Stamp("pulse",1573,792,201,51);
        var actions = new[] {
            YuzuCommand.Pin, YuzuCommand.Customize, YuzuCommand.Save, YuzuCommand.Load,
            YuzuCommand.QuickSave, YuzuCommand.QuickLoad, YuzuCommand.Settings, YuzuCommand.PreviousChoice,
            YuzuCommand.PreviousScene, YuzuCommand.ReverseSkip, YuzuCommand.PreviousLine, YuzuCommand.Backlog,
            YuzuCommand.Auto, YuzuCommand.Skip, YuzuCommand.NextScene, YuzuCommand.NextChoice,
            YuzuCommand.Flowchart, YuzuCommand.Volume, YuzuCommand.ReplayVoice,
            YuzuCommand.FavoriteVoice, YuzuCommand.HideWindow, YuzuCommand.Title
        };
        view.controls = new YuzuHudView.Control[actions.Length];
        string[] labels = { "", "", "SAVE","LOAD","Q.SAVE","Q.LOAD","SYSTEM","","","","","LOG","AUTO","SKIP","","","","","","","","" };
        string[] icons = { "pin","adjust",null,null,null,null,null,"prev3","prev2","prev1","prev1",null,null,null,
            "next2","next3","flow","volume","voice","star","eye","home" };
        int[] widths = {46,46,72,74,94,98,100,46,46,46,46,62,76,66,46,46,46,46,46,46,46,46};
        float x = 1910-widths.Sum();
        for (int i=0;i<labels.Length;i++)
        {
            var id=actions[i];
            float w = widths[i];
            var key = hud.Key(labels[i],x,1025,w,52,Placeholder,false,21,"dock");
            view.controls[i] = new YuzuHudView.Control { command = id, button = key };
            key.name = id.ToString();
            if (icons[i]!=null)
            {
                var glyph = hud.Stamp("icon-"+icons[i],x+w/2-13,1036,26,26);
                glyph.transform.SetParent(key.transform,true);
                key.Decorate(glyph);
            }
            if (id==YuzuCommand.ReverseSkip)
            {
                key.Icon.rectTransform.anchoredPosition+=Vector2.left*6;
                key.Decorate(key.Icon);
                var twin=hud.Stamp("icon-prev1",x+w/2-6,1036,26,26);
                twin.transform.SetParent(key.Icon.transform,true);
            }
            key.navigation = new Navigation { mode = Navigation.Mode.None };

            x += widths[i];
        }
        view.LayoutDefaultButtons();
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
