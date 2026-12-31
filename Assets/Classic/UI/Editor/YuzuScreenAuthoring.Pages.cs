using System.Linq;
using Ked.Samples.UI;
using TMPro;
using UnityEngine;
using static Ked.Samples.UI.YuzuUI;
using Choice = Ked.Samples.UI.YuzuSettingsPage.Choice;
using Tile = Ked.Samples.UI.YuzuSettingsPage.Tile;

public static partial class YuzuScreenAuthoring
{
    static void Fields(YuzuSettingsPage page, YuzuUI form)
    {
        if (page is YuzuKeyboardPage keys) { Keyboard(keys,form); return; }
        if (page is YuzuMousePage mouse) { Mouse(mouse,form); return; }

        float Y(int row) => 192+row*147;
        form.Box(956,197,2,704,Hex("CDE6F2"),0);
        if (page is YuzuBasicPage or YuzuSoundPage or YuzuDialogsPage)
            for (int i=1;i<5;i++)
            {
                form.Box(121,Y(i)-24,759,2,Hex("D4E7EE"),0);
                form.Box(1013,Y(i)-24,753,2,Hex("D4E7EE"),0);
            }

        YuzuUI Group(string name, int col, int row) =>
            YuzuUI.In(Rect(form.Root,name,122+col*891,Y(row),766,111),Font);
        Choice Option(string title, int col, int row, bool triple=false)
        {
            var area=Group(title,col,row);
            var buttons=triple
                ? Enumerable.Range(0,3).Select(i=>area.Key((i+1).ToString(),i*258,46,248,52,Placeholder)).ToArray()
                : new[]{area.Key("On",16,46,306,52,Placeholder,true),area.Key("Off",337,46,306,52,Placeholder)};
            return new Choice {
                title=area.Label(title,0,0,780,38,26,TextAlignmentOptions.Left,Ink,true),
                buttons=buttons
            };
        }
        RangeRow Range(string title, int col, int row, float value=.8f, float min=0, float max=1, string format="P0") =>
            Group(title,col,row).Range(title,0,0,765,value,min,max,null,format);
        RangeRow Speed(int row) => Range("Text speed",0,row,20,10,90,"0");
        RangeRow Delay(int row) => Range("Auto delay",0,row,1.5f,.5f,5,"0.0");
        RangeRow[] Volumes(int col) => new[] {
            Range("Master",col,0,1),Range("Music",col,1),Range("Voice",col,2),Range("Effects",col,3)
        };

        switch (page)
        {
            case YuzuBasicPage p:
                p.mode=Option("Display mode",0,0);
                p.size=Option("Window size",0,1,true);
                p.speed=Speed(2);
                p.delay=Delay(3);
                p.skip=Option("Skip",0,4);
                p.volume=Volumes(1);
                p.mute=Option("Mute",1,4);
                break;
            case YuzuDisplayPage p:
                p.mode=Option("Display mode",0,0);
                p.size=Option("Window size",0,1,true);
                p.chapter=Option("Chapter",0,2);
                p.portrait=Option("Portrait",0,3);
                p.hover=Option("Hover popups",0,4);
                p.heading=form.Label("Preview",1013,Y(0),768,55);
                p.preview=form.Picture(null,1013,265,765,430);
                p.resolution=form.Label("1920 × 1080",1013,720,765,68);
                break;
            case YuzuGeneralOnePage p:
                p.skip=Option("Skip",0,0);
                p.resume=Option("Resume auto",0,1);
                p.voice=Option("Wait for voice",0,2);
                p.spoilers=Option("Show unread titles",1,0);
                p.wheel=Option("Wheel opens backlog",1,1);
                p.hover=Option("Hover popups",1,2);
                break;
            case YuzuGeneralTwoPage p:
                p.delay=Delay(0);
                p.rate=Option("Fast forward",0,1,true);
                p.instant=Option("Instant text",0,2);
                p.mute=Option("Mute",1,0);
                p.loop=Option("Loop music room",1,1);
                p.portrait=Option("Portrait",1,2);
                break;
            case YuzuTextPage p:
                p.speed=Speed(0);
                p.delay=Delay(1);
                p.skip=Option("Skip",0,2);
                p.outline=Option("Outline",0,3);
                p.instant=Option("Instant text",0,4);
                form.Stamp("inset",1013,192,764,204);
                p.preview=form.Label("Preview",1048,209,697,165,32,TextAlignmentOptions.Left);
                p.scale=Range("Text scale",1,2,1,.8f,1.3f);
                p.opacity=Range("Opacity",1,3,1);
                p.shade=Range("Narration shade",1,4);
                break;
            case YuzuSoundPage p:
                p.volume=Volumes(0);
                p.mute=Option("Mute",0,4);
                p.heading=form.Label("Characters",1013,192,400,48,30,TextAlignmentOptions.Left);
                p.previous=form.Key("<",1430,188,64,50,Placeholder);
                p.pageNumber=form.Label("1 / 1",1494,188,168,50,21);
                p.next=form.Key(">",1662,188,64,50,Placeholder);
                p.empty=form.Label("",1013,339,758,120,23);
                p.voices=Enumerable.Range(1,4).Select(i=>Range("Voice "+i,1,i)).ToArray();
                break;
            case YuzuDialogsPage p:
                p.title=Option("Return to title",0,0);
                p.scene=Option("Next scene",0,1);
                p.choice=Option("Next choice",0,2);
                p.jump=Option("Jump into history",1,0);
                p.after=Option("Close after story",1,1);
                p.exit=Option("Exit game",1,2);
                break;
            case YuzuGamepadPage p:
                p.enabledPad=Option("Gamepad shortcuts",0,0);
                p.slots=new[]{"X","Y","RB"}.Select((s,i)=>form.Key(s,132,352+i*143,700,98,Placeholder,false,26)).ToArray();
                p.instructions=form.Label("Select a button",122,789,764,65,22,TextAlignmentOptions.Left,Muted);
                p.heading=form.Label("Assign a command",1038,167,720,58,29,TextAlignmentOptions.Left,Ink,true);
                form.Stamp("inset",975,246,852,672);
                p.commands=Tiles(form,273,156,144);
                break;
        }
    }

    static readonly int[] Palette={2,4,3,5,6,17,7,8,10,9,11,12,13,14,15,16,18,19,21,20,0,1,22,23};
    static readonly string[] CommandIcons={"pin","adjust","save","load","save","load","settings","prev3","prev2",
        "book","prev1","next1","play","next2","next2","next3","flow","volume","voice","star","eye","home","art","unbind"};

    static YuzuButton CommandTile(YuzuUI form, int cmd,float x,float y,float w,float h)
    {
        float icon=h>=120?48:39;
        var key=form.Key(((YuzuCommand)cmd).ToString(),x,y,w,h,Placeholder,false,20,"tile");
        var label=key.GetComponentInChildren<TMP_Text>();
        label.margin=new Vector4(6,icon+5,6,0);
        label.enableAutoSizing=true;
        label.fontSizeMin=15;
        label.fontSizeMax=w>200?24:20;
        var glyph=form.Stamp("icon-"+CommandIcons[cmd],x+(w-icon)/2,y+10,icon,icon);
        glyph.transform.SetParent(key.transform,true);
        key.Decorate(glyph);
        key.name="Command "+cmd;
        return key;
    }


    static Tile[] Tiles(YuzuUI form, int y, int step, int height) =>
        Palette.Select((cmd,i)=>new Tile {
            command=(YuzuCommand)cmd, button=CommandTile(form,cmd,1000+i%6*134,y+i/6*step,128,height)
        }).ToArray();

    static void Mouse(YuzuMousePage page,YuzuUI form)
    {
        TMP_Text Heading(string title,int x)
        {
            form.Stamp("icon-next1",x,184,28,28,Blue);
            return form.Label(title,x+44,167,665,58,29,TextAlignmentOptions.Left,Ink,true);
        }
        page.heading=Heading("Mouse gestures",112);
        page.palette=Heading("Command palette",994);
        form.Box(948,185,2,727,Mist,0);
        page.gestures=form.Key("Drag gestures",111,242,341,56,Placeholder,false,21);
        page.wheel=form.Key("Wheel",462,242,432,56,Placeholder,false,21);
        form.Stamp("inset",169,385,460,425);
        page.right=form.Stamp("mouse-right",332,492,134,191);
        form.Stamp("inset",682,469,225,342);
        form.Stamp("mouse-middle",732,619,124,176);
        page.middle=form.Label("Middle click",683,546,222,61,23);
        page.rightClick=form.Label("Right click",106,885,794,43,22,TextAlignmentOptions.Left,Blue);
        page.instructions=form.Label("Drag",109,303,793,48,21,TextAlignmentOptions.Left,Muted);
        for(int i=0;i<4;i++)
        {
            var a=form.Stamp("icon-next1",382,570,34,34,Blue).rectTransform;
            a.anchoredPosition+=new Vector2[]{new(116,0),new(0,110),new(-126,0),new(0,-120)}[i];
            a.pivot=Vector2.one*.5f;
            a.anchoredPosition+=new Vector2(17,-17);
            a.localRotation=Quaternion.Euler(0,0,90*i);
        }
        form.Stamp("inset",975,287,852,630);
        page.help=form.Label("Assign a command",989,221,821,68,21,TextAlignmentOptions.Left,Muted);
        YuzuMousePage.Slot Slot(int id,int x,int y)
        {
            var key=CommandTile(form,23,x,y,156,103);
            key.name="Mouse Slot "+id;
            return new YuzuMousePage.Slot { id=id,button=key };
        }
        page.slots=new[]{Slot(6,321,357),Slot(7,321,735),Slot(4,89,535),Slot(5,539,535),Slot(0,716,436)};
        page.commands=Tiles(form,322,145,126);
        page.ghost=form.Stamp("navy",0,0,192,65);
        page.ghost.rectTransform.pivot=Vector2.one*.5f;
        page.ghostText=form.Label("",0,0,192,64,20,TextAlignmentOptions.Center,Color.white,true);
        page.ghostText.transform.SetParent(page.ghost.transform,false);
        page.ghost.gameObject.SetActive(false);
    }
}
