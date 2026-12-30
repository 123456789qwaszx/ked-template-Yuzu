using System;
using System.Linq;
using TMPro;
using UnityEngine;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        AudioSource room;
        int track = -1;
        void StopRoom()
        {
            if(room) { room.Stop(); room.clip=null; }
            track=-1;
            _ui.GetUI<TitleScreen>()?.GetComponent<TitleMusic>()?.ResumeFromMusicRoom();
        }

        void Pager(int count,int capacity,float x,float y)
        {
            int total=Math.Max(1,(count+capacity-1)/capacity);
            if(total<=1) return;
            sheet.Key("<",x,y,64,50,page>0?()=>{page--;DrawSheet();}:null);
            sheet.Label($"{page+1} / {total}",x+64,y,168,50,21);
            sheet.Key(">",x+232,y,64,50,page+1<total?()=>{page++;DrawSheet();}:null);
        }

        void Art(ArchiveEntry item,float x,float y,float width,float height)
        {
            sheet.Box(x,y,width,height,Hex("363052"),12);
            if(item?.Unlocked==true && !string.IsNullOrEmpty(item.Picture))
            {
                var sprite = ProjectPictures.ResolveFile(item.Picture);
                if (!sprite) return;
                var clip = YuzuUI.Rect(sheet.Root,"Crop",x+4,y+4,width-8,height-8);
                clip.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                float scale = Mathf.Max((width-8)/sprite.rect.width,(height-8)/sprite.rect.height) * item.Zoom;
                float w=sprite.rect.width*scale, h=sprite.rect.height*scale;
                var art=sheet.Picture(sprite,x+4+(width-8-w)*item.FocusX,y+4+(height-8-h)*item.FocusY,w,h);
                art.rectTransform.SetParent(clip,true);
            }
            else sheet.Label(item==null?"—":item.Unlocked ? item.Title : "NO DATA",x+8,y,width-16,height,21,TextAlignmentOptions.Center,Lilac);
        }

        void DrawGallery()
        {
            bool after=section==Sheet.After;
            var kind=after?ArchiveKind.Epilogue:tab==0?ArchiveKind.Album:tab==1?ArchiveKind.Scenes:ArchiveKind.Notes;
            int cols=after?5:tab==0 || tab==3?4:3, rows=after?1:tab==0?4:tab==3?3:2;
            int capacity=cols*rows;
            if (!after)
            {
                var labels=new[]{"CG Gallery","Scene Select",T("인물과 용어","Profiles"),"Favorite V.L."};
                for(int i=0;i<labels.Length;i++)
                {
                    int index=i;
                    sheet.Key(labels[i],606+i*231,997,219,58,()=>{if (index==3 || tab==3) StopRoom(); tab=index;page=0;DrawSheet();},tab==i,21);
                }
                sheet.Label(labels[tab],117,155,518,60,27,TextAlignmentOptions.Left);
            }
            if(tab==3 && !after) {DrawVoices();return;}
            var items=ArchiveEntries(kind);
            Pager(items.Count,capacity,after?1390:978,after?44:160);
            if(after && !items.Any(i=>i.Unlocked))
                sheet.Label(T("본편을 마치면 등록된 후일담이 열립니다.","Finish the story to unlock after stories."),75,994,1310,58,22,TextAlignmentOptions.Left,Ink);
            for(int i=0;i<capacity;i++)
            {
                var item=items.ElementAtOrDefault(page*capacity+i);
                float w=after?295:tab==0?258:355,h=after?696:tab==0?145:220;
                float x=(after?116:119)+i%cols*(w+43), y=(after?209:236)+i/cols*(h+33);
                var button=sheet.Key("",x-5,y-5,w+10,h+10,item?.Unlocked==true?()=>ReadCard(item):null,
                    false,20,item?.Unlocked==true?Blue:Lilac);
                Art(item,x,y,w,h);
                if(item?.Unlocked==true)
                {
                    sheet.Box(x,y+h-48,w,48,Hex("251843DB"),0);
                    sheet.Label(item.Title,x+7,y+h-48,w-14,45,21);
                }
                button.gameObject.AddComponent<YuzuHover>().Changed = over => {
                    if (button.interactable) button.transform.localScale = Vector3.one*(over ? 1.018f : 1);
                };
            }
            if(!after) DrawMusic();
        }

        void DrawMusic()
        {
            var tracks=ClassicMusic.Tracks(Library,English);
            sheet.Label("Music",1373,155,390,64,27,TextAlignmentOptions.Left);
            sheet.Box(1350,226,456,710,Violet,17);
            sheet.Box(1354,230,448,702,Hex("29263E"),15);
            if (!room) room = sheet.Root.gameObject.AddComponent<AudioSource>();
            room.playOnAwake=false;
            room.loop=Flag("loop");
            void Play(int i)
            {
                if(i<0 || i>=tracks.Count || !tracks[i].Unlocked) return;
                var clip=tracks[i].Load();
                if (!clip) return;
                _ui.GetUI<TitleScreen>().GetComponent<TitleMusic>().SuspendForMusicRoom();
                track=i;
                room.clip=clip;
                room.volume=Volume?.BgmVolume ?? .8f;
                room.Play();
                tracks[i].Listen();
                musicPage=i/8;
                DrawSheet();
            }
            void Step(int delta)
            {
                for(int n=1;n<=tracks.Count;n++)
                {
                    int next=((track<0 ? (delta>0 ? -1:0):track)+delta*n+tracks.Count)%tracks.Count;
                    if(tracks[next].Unlocked){ Play(next);return; }
                }
            }
            for(int i=0;i<8;i++)
            {
                int index=musicPage*8+i;
                var t=tracks.ElementAtOrDefault(index);
                sheet.Key(t?.Unlocked==true?t.Title:"—",1374,247+58*i,408,51,t?.Unlocked==true?()=>Play(index):null,index==track,21);
            }
            sheet.Key("<",1374,720,65,46,musicPage>0?()=>{musicPage--;DrawSheet();}:null);
            sheet.Label($"{musicPage+1} / {Math.Max(1,(tracks.Count+7)/8)}",1449,720,240,46,20);
            sheet.Key(">",1718,720,65,46,(musicPage+1)*8<tracks.Count?()=>{musicPage++;DrawSheet();}:null);
            sheet.Key("|<",1374,778,90,50,()=>Step(-1));
            sheet.Key("STOP",1472,778,99,50,()=>{StopRoom();DrawSheet();},false,18);
            sheet.Key(room.isPlaying?"II":">",1579,778,98,50,()=>{
                if(room.isPlaying)room.Pause();else if(room.clip)room.UnPause();else Step(1);
                DrawSheet();
            });
            sheet.Key(">|",1685,778,98,50,()=>Step(1));
            sheet.Range("BGM",1379,837,398,Volume?.BgmVolume??.8f,0,1,a=>{room.volume=a;Volume?.SetBgmVolume(a);});
        }

        void DrawVoices()
        {
            var ids=Library.Scripts.LineIds.Where(id=>Library.Favorite("voice:"+id) &&
                Library.Scripts.TryFindLine(id,out var line) && Library.HasRead(line) &&
                LineVoiceController.FindLineVoiceKey(line.Anchors)!=null).ToArray();
            Pager(ids.Length,12,1400,158);
            sheet.Box(115,233,525,689,Violet);
            var caption=sheet.Label(T("재생 중 FAV를 눌러 음성이 있는 대사를 보관하세요.","Use FAV during play to collect voiced lines."),149,280,454,465,27,TextAlignmentOptions.TopLeft);
            for(int i=0;i<12;i++)
            {
                int index=page*12+i;
                string id=ids.ElementAtOrDefault(index);
                float x=678+i%4*280,y=237+i/4*230;
                if(id==null){ Art(null,x,y,257,204);continue; }
                Library.Scripts.TryFindLine(id,out var line);
                sheet.Key(line.Speaker+"\n"+line.Text,x,y,257,153,()=>{
                    caption.text=line.Speaker+"\n\n"+line.Text;
                    if (!room) room = sheet.Root.gameObject.AddComponent<AudioSource>();
                    room.loop=false; room.volume=(Volume?.VoiceVolume??.8f)*VoiceGain(ClassicLibrary.Speaker(line));
                    room.clip=ProjectSounds.Resolve(LineVoiceController.FindLineVoiceKey(line.Anchors));
                    if(room.clip)room.Play();
                });
                sheet.Key(T("보관 해제","Remove"),x,y+158,257,48,()=>{
                    Library.ToggleFavorite("voice:"+id);
                    page=Math.Min(page,Math.Max(0,(ids.Length-2)/12));
                    DrawSheet();
                },false,20);
            }
        }

        void ReadCard(ArchiveEntry item,int index=0)
        {
            if(!item.Unlocked) return;
            Library.MarkVisited(item.Id);
            sheet.Clear();
            void Back()
            {
                if(section==Sheet.After && Flag("confirmAfter"))
                    Ask(T("후일담을 닫을까요?","Leave this story?"),item.Title,T("닫기","Close"),DrawSheet);
                else DrawSheet();
            }
            void Step()
            {
                if(index+1<item.Pages.Length) ReadCard(item,index+1);
                else Back();
            }
            readerBack=Back; readerNext=Step;
            sheet.Key("",0,0,1920,1080,Step,false,12,Ink);
            if(!string.IsNullOrEmpty(item.Picture)) sheet.Picture(ProjectPictures.ResolveFile(item.Picture),0,0,1920,1080,true);
            if(item.Kind!=ArchiveKind.Album)
            {
                sheet.Box(0,690,1920,390,Hex("1C123500"),0,Hex("180F36FE"));
                sheet.Box(0,825,1920,175,Hex("23134099"),0);
                sheet.Label(item.Speakers.ElementAtOrDefault(index)??item.Title,436,787,1264,63,34,TextAlignmentOptions.Left,Blue,true);
                sheet.Label(item.Pages.ElementAtOrDefault(index),449,855,1310,153,33,TextAlignmentOptions.TopLeft);
                sheet.Key("<",89,1003,83,54,index>0?()=>ReadCard(item,index-1):null);
                sheet.Label($"{index+1} / {item.Pages.Length}",179,1003,176,54,22);
                sheet.Key(">",365,1003,87,54,Step);
            }
            sheet.Key(section==Sheet.After?"AFTER STORY":item.Title,0,69,412,70,Back);
            sheet.Key(T("돌아가기","Back"),1632,1004,237,54,Back);
        }
    }
}
