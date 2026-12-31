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
        bool musicPaused;
        Action refreshMusic;

        void StopRoom()
        {
            if (room) { room.Stop(); room.clip = null; }
            track = -1;
            musicPaused = false;
            _ui.GetUI<TitleScreen>()?.GetComponent<TitleMusic>()?.ResumeFromMusicRoom();
            refreshMusic?.Invoke();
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
            sheet.Stamp(height>width ? "emptyTall" : "empty",x,y,width,height);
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
            else if (item == null || !item.Unlocked)
            {
                float size = item==null ? 33 : 47;
                sheet.Stamp(item==null ? "icon-star" : "icon-lock",x+(width-size)/2,y+(height-size)/2,size,size,
                    item==null ? Hex("FFFFFF80") : Blue);
            }
            else sheet.Label(item.Title,x+8,y,width-16,height,21,TextAlignmentOptions.Center,Ink);
        }

        void DrawGallery(string tabLabel)
        {
            bool after=section==StorySection.After;
            var kind=after?ArchiveKind.Epilogue:tab==0?ArchiveKind.Album:tab==1?ArchiveKind.Scenes:ArchiveKind.Notes;
            int cols=after?5:tab==0 || tab==3?4:3, rows=after?1:tab==0?4:tab==3?3:2;
            int capacity=cols*rows;
            if (!after)
            {
                sheet.Stamp(tab switch {1 => "icon-play",2 => "icon-book",3 => "icon-voice",_ => "icon-art"},113,174,35,35,Blue);
                sheet.Label(tabLabel,162,157,518,64,29,TextAlignmentOptions.Left,Ink,true);
            }
            if(tab==3 && !after) {DrawVoices();return;}
            var items=ArchiveEntries(kind);
            Pager(items.Count,capacity,after?1390:978,after?44:160);
            if (after && !items.Any(i => i.Unlocked))
            {
                sheet.Stamp("inset",50,993,1320,66);
                sheet.Label(T("본편을 마치면 등록된 후일담이 열립니다.","Finish the story to unlock after stories."),75,994,1280,58,22,TextAlignmentOptions.Left,Ink);
            }
            for(int i=0;i<capacity;i++)
            {
                var item=items.ElementAtOrDefault(page*capacity+i);
                float w=after?295:tab==0?258:355,h=after?696:tab==0?145:220;
                float x=(after?116:119)+i%cols*(w+43), y=(after?209:236)+i/cols*(h+33);
                sheet.Key("",x-5,y-5,w+10,h+10,item?.Unlocked==true?()=>ReadCard(item):null,
                    false,20,"tile");
                Art(item,x,y,w,h);
                if(item?.Unlocked==true)
                {
                    sheet.Box(x,y+h-48,w,48,Hex("084575D9"),0);
                    sheet.Label(item.Title,x+7,y+h-48,w-14,45,21,TextAlignmentOptions.Center,Color.white,true);
                }
            }
        }

        void BindMusic(StoryPanel panel)
        {
            // 해금은 본편에서 바뀐다. 이 화면이 열려 있는 동안에는 같은 목록을 쓴다.
            var tracks = ClassicMusic.Tracks(Library);
            int capacity = panel.Tracks.Length;
            bool available = tracks.Any(t => t.Unlocked);
            int musicPage = 0;
            var bindings = new YuzuControlBindings();

            void Refresh()
            {
                panel.PresentMusic(musicPage, tracks.Count, available, track >= 0 && !musicPaused, track >= 0);
                for (int i = 0; i < capacity; i++)
                {
                    int index = musicPage * capacity + i;
                    var button = panel.Tracks[i];
                    button.gameObject.SetActive(index < tracks.Count);
                    if (index >= tracks.Count) continue;
                    var item = tracks[index];
                    string name = item.Unlocked ? item.Title : T("미해금", "Locked");
                    button.interactable = item.Unlocked;
                    bool selected = index == track;
                    button.SetAppearance($"{index+1:00}    {name}", selected ? "coral" : "pearl",
                        selected ? Color.white : Ink, selected);
                }
            }

            void Play(int index)
            {
                if (index < 0 || index >= tracks.Count || !tracks[index].Unlocked) return;
                var clip = tracks[index].Load();
                if (!clip) return;
                _ui.GetUI<TitleScreen>()?.GetComponent<TitleMusic>()?.SuspendForMusicRoom();
                track = index;
                musicPaused = false;
                room.clip = clip;
                room.loop = Flag("loop");
                room.volume = Volume?.BgmVolume ?? .8f;
                room.Play();
                tracks[index].Listen();
                musicPage = index / capacity;
                Refresh();
            }

            void Step(int delta)
            {
                int start = track < 0 ? (delta > 0 ? -1 : 0) : track;
                for (int n = 1; n <= tracks.Count; n++)
                {
                    int next = (start + delta * n + tracks.Count) % tracks.Count;
                    if (!tracks[next].Unlocked) continue;
                    Play(next);
                    return;
                }
            }

            for (int i = 0; i < capacity; i++)
            {
                int row = i;
                bindings.Click(panel.Tracks[i], () => Play(musicPage * capacity + row));
            }
            void TurnPage(int delta)
            {
                int next = musicPage + delta;
                if (next < 0 || next * capacity >= tracks.Count) return;
                musicPage = next;
                Refresh();
                var pressed = delta < 0 ? panel.PreviousPage : panel.NextPage;
                if (!pressed.interactable && KedUIUtil.CurrentFocus() == pressed.gameObject)
                    KedUIUtil.Focus(delta < 0 ? panel.NextPage : panel.PreviousPage);
            }
            bindings.Click(panel.PreviousPage, () => TurnPage(-1));
            bindings.Click(panel.NextPage, () => TurnPage(1));
            bindings.Click(panel.PreviousTrack, () => Step(-1));
            bindings.Click(panel.NextTrack, () => Step(1));
            bindings.Click(panel.Stop, () =>
            {
                StopRoom();
                KedUIUtil.Focus(panel.Playback);
            });
            bindings.Click(panel.Playback, () =>
            {
                if (track < 0) { Step(1); return; }
                musicPaused = !musicPaused;
                if (musicPaused) room.Pause();
                else room.UnPause();
                Refresh();
            });
            panel.MusicVolume.Present(Volume?.BgmVolume ?? .8f);
            bindings.Change(panel.MusicVolume, value =>
            {
                panel.MusicVolume.output.text = value.ToString("P0");
                room.volume = value;
                Volume?.SetBgmVolume(value);
            });
            refreshMusic = Refresh;
            AddCleanup(panel, () =>
            {
                bindings.Release();
                refreshMusic = null;
            });
            Refresh();
        }

        void DrawVoices()
        {
            var ids=(Library?.Scripts?.LineIds ?? Enumerable.Empty<string>()).Where(id=>Library.Favorite("voice:"+id) &&
                Library.Scripts.TryFindLine(id,out var line) && Library.HasRead(line) &&
                LineVoiceController.FindLineVoiceKey(line.Anchors)!=null).ToArray();
            Pager(ids.Length,12,1400,158);
            sheet.Stamp("inset",115,233,525,689);
            var caption=sheet.Label(T("음성이 있는 대사에서 별 버튼을 누르면 이곳에 보관됩니다.","Press the star during playback to save a voiced line here."),149,280,454,465,27,TextAlignmentOptions.TopLeft);
            for(int i=0;i<12;i++)
            {
                int index=page*12+i;
                string id=ids.ElementAtOrDefault(index);
                float x=678+i%4*280,y=237+i/4*230;
                if(id==null){ Art(null,x,y,257,204);continue; }
                Library.Scripts.TryFindLine(id,out var line);
                sheet.Key(line.Speaker+"\n"+line.Text,x,y,257,153,()=>{
                    caption.text=line.Speaker+"\n\n"+line.Text;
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

        // 화면을 다시 만들지 않고 열었던 탭과 포커스를 그대로 둔다.
        void ReadCard(ArchiveEntry item)
        {
            if (item?.Unlocked != true || _dialog != null || _ui.TopPanel is not StoryPanel) return;

            if (item.Kind == ArchiveKind.Album)
            {
                var items = ArchiveEntries(ArchiveKind.Album).Where(entry => entry.Unlocked).ToArray();
                int index = Array.FindIndex(items, entry => entry.Id == item.Id);
                if (index < 0) return;
                Dialog<ArtworkDialog>(item.Title, CloseDialog).Present(items, index, English,
                    picture => Library.MarkVisited(picture.Id), CloseDialog);
                return;
            }

            Library.MarkVisited(item.Id);
            void OpenReader(int pageIndex, float scroll)
            {
                void Back()
                {
                    if (item.Kind != ArchiveKind.Epilogue || !Flag("confirmAfter"))
                    {
                        CloseDialog();
                        return;
                    }
                    // 확인창은 보조창을 닫으므로 취소했을 때 읽던 위치를 복원한다.
                    if (_dialog is not EpilogueDialog reader) return;
                    int currentPage = reader.CurrentPage;
                    float position = reader.ScrollPosition;
                    Ask(T("후일담을 닫을까요?", "Leave this story?"), item.Title, T("닫기", "Close"),
                        CloseDialog, () =>
                        {
                            if (_ui.TopPanel is StoryPanel) OpenReader(currentPage, position);
                        });
                }
                Dialog<EpilogueDialog>(item.Title, Back).Present(item, English, Back, pageIndex, scroll);
            }
            OpenReader(0, 1f);
        }
    }
}
