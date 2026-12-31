using System;
using System.Collections.Generic;
using System.Linq;
using Ked.Progression;
using TMPro;
using UnityEngine;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        string skipOrigin;
        bool toChoice;
        EpisodeNode NodeOf(ChapterDefinition book,string lineId)
        {
            if (book==null || string.IsNullOrEmpty(lineId)) return null;
            return book.Nodes.FirstOrDefault(n=> Library.Scripts.TryGetEpisode(n.DialogueEntryId,out var ep)
                && ep.IsBaked && ep.Lines.Any(line=>line.Id==lineId));
        }

        void SkipToBoundary(bool choice)
        {
            void Start()
            {
                var book = _launcher.CurrentChapter;
                var current = NodeOf(book,_runtime.LineFlow.DisplayedLine?.Line.Id ?? Features.Backlogs.LastOrDefault().lineId);
                if (current==null || !Features.RequestSkipCurrentEpisode())
                {
                    QuickFeedback(T("아직 이동할 수 없습니다.","Cannot jump now."));
                    return;
                }
                skipOrigin = current.SceneId;
                toChoice = choice;
            }
            if (!Flag(choice?"confirmChoice":"confirmScene")) { Start(); return; }
            Ask(choice?T("다음 선택까지 이동할까요?","Skip to the next choice?"):T("다음 장면까지 이동할까요?","Skip to the next scene?"),
                T("선택지가 나타나면 멈춥니다.","Playback stops at a choice."),T("이동","Skip"),Start);
        }

        void ContinueSkip()
        {
            if (skipOrigin==null) return;
            if (!_launcher.IsRunning || _launcher.IsTransitioning || _ui.HasPanel || !IsPlayRoot ||
                _playScreen.Options.IsShowing || _dialog!=null || _playScreen.IsHudHidden ||
                Input.GetKeyDown(KeyCode.Escape)) { skipOrigin=null; return; }
            if (Features.SkippingEpisode || _runtime.LineFlow.DisplayedLine==null) return;
            var current = NodeOf(_launcher.CurrentChapter,_runtime.LineFlow.DisplayedLine.Line.Id);
            if (current==null || (!toChoice && current.SceneId!=skipOrigin) || !Features.RequestSkipCurrentEpisode()) skipOrigin=null;
        }

        void PreviousNode(bool choice)
        {
            var book=_launcher.CurrentChapter;
            var entries=Features.Backlogs;
            var current=NodeOf(book,entries.LastOrDefault().lineId);
            for(int i=entries.Count-2;i>=0;i--)
            {
                var n=NodeOf(book,entries[i].lineId);
                if(n==null || current==null) continue;
                if(choice ? n!=current && n.NextOptions.Any(o=>!o.IsAuto) : n.SceneId!=current.SceneId)
                {
                    Jump(entries[i],choice?"confirmPreviousChoice":"confirmPreviousScene");
                    return;
                }
            }
            QuickFeedback(T("이전 위치가 없습니다.","No earlier location."));
        }

        void Jump(DialogueLogEntry entry,string confirmation="confirmJump")
        {
            async void Apply()
            {
                try
                {
                    if(Features.CanJumpTo(entry)) { await TryJumpInCurrentSceneAsync(entry); return; }
                    if(_saves?.CanForkFrom(entry)==true) { ForkFromBacklog(entry); return; }
                    OpenBacklog();
                }
                catch(Exception e) { Debug.LogException(e); _modals.Notice(NoticePanel.Message.ForkFailed); }
            }
            if (Flag(confirmation) || !Features.CanJumpTo(entry))
                Ask(T("이 위치로 돌아갈까요?","Return to this line?"),entry.rawText,T("이동","Jump"),Apply);
            else Apply();
        }

        void MoveFlow(int delta)
        {
            if (_story?.Chapters.Count is not >0) return;
            node = Mathf.Clamp(node+delta,0,_story.Chapters[chapter].Nodes.Count-1);
            DrawSheet();
        }

        // Directed edges come from the current chapter. A visited set handles joins and cycles.
        static List<List<EpisodeNode>> Levels(ChapterDefinition book)
        {
            var result=new List<List<EpisodeNode>>();
            var seen=new HashSet<string>();
            void Traverse(EpisodeNode start)
            {
                if(!seen.Add(start.EpisodeId)) return;
                var layer=new List<EpisodeNode>{start};
                while(layer.Count>0)
                {
                    for(int i=0;i<layer.Count;i+=3) result.Add(layer.Skip(i).Take(3).ToList());
                    var next=new List<EpisodeNode>();
                    foreach(var n in layer)
                    foreach(var edge in n.NextOptions)
                        if(book.TryGetNode(edge.TargetEpisodeId,out var target) && seen.Add(target.EpisodeId)) next.Add(target);
                    layer=next;
                }
            }
            Traverse(book.StartNode);
            foreach(var n in book.Nodes) Traverse(n);
            return result;
        }

        void BranchOverlay(EpisodeNode focus, List<EpisodeNode> nodes, int start)
        {
            var rows=focus.NextOptions.Where(o=>!o.IsAuto).ToArray();
            var modal=sheet.Box(-1500,-950,4920,2980,Hex("0E3759BD"),0);
            modal.raycastTarget=true;
            readerBack=DrawSheet;
            int count=Math.Min(5,rows.Length-start);
            float y=503-count*55;
            for (int i=0;i<count;i++)
            {
                var row=rows[start+i];
                int target=nodes.FindIndex(n=>n.EpisodeId==row.TargetEpisodeId);

                var option=sheet.Key(row.ChoiceLabel,415,y+5+i*110,1090,88,target<0?null:()=>{node=target;DrawSheet();},false,29,"choice",Color.white);
                var caption=option.GetComponentInChildren<TMP_Text>();
                caption.margin=new Vector4(45,3,45,3);
                caption.enableAutoSizing=true;
                caption.fontSizeMin=17;
                caption.fontSizeMax=29;
            }
            float footer=y+count*110+18;
            if (start>0) sheet.Key("<",540,footer,148,58,()=>{DrawSheet(); BranchOverlay(focus,nodes,start-5);});
            if (start+count<rows.Length) sheet.Key(">",1232,footer,148,58,()=>{DrawSheet(); BranchOverlay(focus,nodes,start+5);});
            KedUIUtil.Focus(sheet.Key(T("닫기","Close"),803,footer,314,58,DrawSheet));
        }

        void DrawFlow()
        {
            if(_story?.Chapters.Count is not >0) return;
            chapter=Mathf.Clamp(chapter,0,_story.Chapters.Count-1);
            var book=_story.Chapters[chapter];
            var layers=Levels(book);
            var nodes=layers.SelectMany(v=>v).ToList();
            node=Mathf.Clamp(node,0,nodes.Count-1);
            var focus=nodes[node];
            var cards=ArchiveEntries(ArchiveKind.Scenes).ToDictionary(e=>e.Id);
            ArchiveEntry Card(EpisodeNode n) => cards.TryGetValue("scene:"+Uri.EscapeDataString(book.ChapterId)+"/"+n.EpisodeId,out var r)?r:null;
            string Title(EpisodeNode n) => Flag("spoilers",false) || Card(n)?.Unlocked==true ? (string.IsNullOrWhiteSpace(n.Title) ? n.EpisodeId : n.Title) : T("미열람","Unread");
            sheet.Stamp("inset",452,123,1111,855);
            sheet.Label($"CHAPTER  {chapter+1:00}     /     "+ChapterName(book),475,142,1010,68,32,TextAlignmentOptions.Left);
            sheet.Box(470,215,1000,3,Mist,0);
            var preview=Card(focus);
            sheet.Stamp("panel",46,182,394,694);
            sheet.Label(Title(focus),74,207,338,62,26);
            Art(preview,78,282,330,186);
            sheet.Label(preview?.Unlocked==true ? preview.Subtitle : T("본편에서 이 장면을 읽으면 열립니다.","Read this scene to unlock it."),88,492,310,124,22,TextAlignmentOptions.TopLeft);
            sheet.Key(T("장면 감상","Read scene"),90,701,306,59,preview?.Unlocked==true ? ()=>ReadCard(preview) : null);
            // Choice wording belongs to the path. The spoiler preference only controls scene titles.
            bool ShowChoices(EpisodeNode n) => n.NextOptions.Any(o=>!o.IsAuto);
            if (ShowChoices(focus))
                sheet.Key(T("선택지 보기","Choices"),90,625,306,58,()=>BranchOverlay(focus,nodes,0));
            if(IsPlayRoot && book==_launcher.CurrentChapter && Library.Scripts.TryGetEpisode(focus.DialogueEntryId,out var ep) && ep.IsBaked)
            {
                var entry=Features.Backlogs.FirstOrDefault(e=>ep.Lines.Any(l=>l.Id==e.lineId));
                if(!string.IsNullOrEmpty(entry.lineId)) sheet.Key(T("이 기록으로 이동","Jump to log"),90,777,306,59,()=>Jump(entry));
            }
            // A decision owns a separate row. Its labels remain visible after branches rejoin.
            int focusLevel=layers.FindIndex(l=>l.Contains(focus));
            float Step(int level)=>layers[level].Any(ShowChoices)?219:135;
            int firstLevel=focusLevel;
            float top=300;
            float below=Enumerable.Range(focusLevel,layers.Count-focusLevel-1).Sum(Step);
            while(firstLevel>0 && top+Step(firstLevel-1)<=660) top+=Step(--firstLevel);
            while(firstLevel>0 && top+Step(firstLevel-1)+below<=892)
                top+=Step(--firstLevel);
            var points=new Dictionary<EpisodeNode,Vector2>();
            var labels=new List<(EpisodeNode source,EpisodeNode target,string text,Vector2 pos,float width)>();
            float y=300;
            for(int j=firstLevel;j<layers.Count && y<=903;j++)
            {
                var layer=layers[j];
                for(int i=0;i<layer.Count;i++)
                    points[layer[i]]=new Vector2(968+(i-(layer.Count-1)*.5f)*336,y);
                if (y<=846)
                {
                    var decisions=layer.Where(ShowChoices).ToArray();
                    var rows=decisions.SelectMany(n=>n.NextOptions.Where(e=>!e.IsAuto).Select(e=>(source:n,edge:e))).ToArray();
                    // More than three choices share an expandable card per decision.
                    int count=rows.Length>3?decisions.Length:rows.Length;
                    for(int i=0;i<count;i++)
                    {
                        var source=rows.Length>3?decisions[i]:rows[i].source;
                        int total=source.NextOptions.Count(e=>!e.IsAuto);
                        bool bundle=rows.Length>3;
                        string text=bundle?T($"선택지 {total}개",$"{total} choices"):rows[i].edge.ChoiceLabel;
                        EpisodeNode dest=null;
                        if(!bundle) book.TryGetNode(rows[i].edge.TargetEpisodeId,out dest);
                        float spacing=count==2 ? 456 : 329;
                        labels.Add((source,dest,text,new Vector2(968+(i-(count-1)*.5f)*spacing,y+109),count<=2?429:310));
                    }
                }
                y+=Step(j);
            }
            foreach(var p in points)
            foreach(var edge in p.Key.NextOptions)
                if(edge.IsAuto && book.TryGetNode(edge.TargetEpisodeId,out var target) &&
                    points.TryGetValue(target,out var end))
                    sheet.Beam(p.Value,end,p.Key==focus ? Blue : Mist);
            foreach(var option in labels)
            {
                var tint=option.source==focus?Blue:Mist;
                sheet.Beam(points[option.source],option.pos,tint);
                if(option.target!=null)
                {
                    if(points.TryGetValue(option.target,out var end)) sheet.Beam(option.pos,end,tint);
                }
                else foreach(var edge in option.source.NextOptions.Where(e=>!e.IsAuto))
                    if(book.TryGetNode(edge.TargetEpisodeId,out var dest) && points.TryGetValue(dest,out var end))
                        sheet.Beam(option.pos,end,tint);
            }
            foreach(var p in points)
            {
                var n=p.Key;
                sheet.Key(Title(n),p.Value.x-151,p.Value.y-37,302,74,()=>{
                    if (focus==n && ShowChoices(n)) BranchOverlay(n,nodes,0);
                    else {node=nodes.IndexOf(n); DrawSheet();}
                },n==focus,23,n==focus ? "coral" : Card(n)?.Unlocked==true ? "pearl" : "inset");
            }
            foreach(var option in labels)
            {
                var key=sheet.Key(option.text,option.pos.x-option.width/2,option.pos.y-35,option.width,70,
                    ()=>BranchOverlay(option.source,nodes,0),false,22,"navy");
                var label=key.GetComponentInChildren<TMP_Text>();
                label.margin=new Vector4(24,4,24,4);
                label.enableAutoSizing=true;
                label.fontSizeMax=22;
                label.fontSizeMin=17;
            }
            sheet.Key("▲",1491,255,64,72,node>0?()=>MoveFlow(-1):null);
            sheet.Key("▼",1491,860,64,72,node+1<nodes.Count?()=>MoveFlow(1):null);
            sheet.Box(1521,334,4,517,Mist,0);
            sheet.Box(1511,334+490f*node/Math.Max(1,nodes.Count-1),24,27,Blue);
            int first=Mathf.Clamp(chapter-2,0,Math.Max(0,_story.Chapters.Count-5));
            for(int i=first;i<Math.Min(first+5,_story.Chapters.Count);i++)
            {
                int id=i;
                sheet.Key(ChapterName(_story.Chapters[i]),1610,149+(i-first)*78,266,68,()=>{chapter=id;node=0;DrawSheet();},chapter==i,22);
            }
            sheet.Stamp("panel",1606,563,269,401);
            sheet.Label("MINI MAP",1620,582,243,52,20);
            int steps=Math.Min(18,layers.Count);
            for(int i=0;i<steps;i++)
            {
                int l=i*layers.Count/steps;
                var row=layers[l];
                float step=Mathf.Min(48,261f/steps);
                float pos=661+i*step;
                for(int j=0;j<row.Count;j++)
                {
                    int target=nodes.IndexOf(row[j]);
                    float w=199f/row.Count;
                    sheet.Key("",1642+w*j,pos,w-5,Mathf.Min(34,step-1),()=>{node=target;DrawSheet();},target==node,9,
                        target==node?"coral":"lagoon");
                }
            }
            if(IsPlayRoot)
            {
                sheet.Key(T("타이틀","Title"),61,909,360,56,HandleTitleClicked);
                sheet.Key(T("대화 기록","Backlog"),1202,996,322,60,()=>{ClosePanel();OpenBacklog();});
            }
        }
    }
}
