using System;
using System.Collections.Generic;
using System.IO;
using Ked.Progression.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    public sealed partial class ClassicLibrary
    {
        internal PresentationStage LogStage => SlotStage?.Invoke();
        internal string LogCache => Path.Combine(Path.GetDirectoryName(_file),"classic","log-scenes.json");
    }

    // Copy the final screen pose, never seek the live player for a hover.
    // Sprites belong to ProjectPictures. No frame-sized textures or live rigs are cloned.
    internal sealed class YuzuLogScene
    {
        [Serializable]
        internal struct Layer
        {
            [NonSerialized] public Sprite Art;
            public string Path;
            public Color Tint;
            public Vector2 Centre, Size;
            public float Angle;
            public int Depth;
            public bool Preserve;

            internal Layer(Image image, Vector3[] corners, float opacity)
            {
                Art=image.overrideSprite;
                Path=Art.name;
                Tint=image.color * image.canvasRenderer.GetColor() * new Color(1,1,1,opacity);
                Depth=image.canvasRenderer.absoluteDepth;
                Preserve=image.preserveAspect;
                image.rectTransform.GetWorldCorners(corners);
                var canvas=image.canvas.rootCanvas;
                Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                Vector2 Point(int i)=>RectTransformUtility.WorldToScreenPoint(cam,corners[i]);
                var bottom=Point(0);
                Vector2 right=Point(3)-bottom, up=Point(1)-bottom;
                var design=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
                Centre=((bottom+Point(2))*.5f-new Vector2(Screen.width,Screen.height)*.5f)/design;
                Size=new Vector2(right.magnitude,up.magnitude * Mathf.Sign(right.x*up.y-right.y*up.x))/design;
                Angle=Mathf.Atan2(right.y,right.x)*Mathf.Rad2Deg;
            }
        }

        readonly List<CharacterRigRefs> rigs=new();
        readonly List<Image> images=new();
        readonly List<CanvasGroup> groups=new();
        readonly Vector3[] corners=new Vector3[4];
        [Serializable] sealed class Frame
        {
            public int sequence;
            public string id;
            public Layer[] layers;
        }
        [Serializable] sealed class FileData { public List<Frame> frames=new(); }

        const int Limit=300;
        readonly Dictionary<(int,string),Frame> shots=new();
        readonly Queue<(int,string)> order=new();
        string cache;
        bool dirty;
        double nextFlush;

        // The cache is disposable. A missing or outdated picture never blocks loading a save.
        internal void Load(string path)
        {
            cache=path;
            try
            {
                var file=new FileInfo(path);
                if (!file.Exists || file.Length>4*1024*1024) return;
                var data=JsonUtility.FromJson<FileData>(File.ReadAllText(path));
                if (data?.frames==null || data.frames.Count>Limit) return;
                var files=new HashSet<string>(ProjectPictures.Files,StringComparer.OrdinalIgnoreCase);
                foreach(var frame in data.frames)
                {
                    if (frame==null || string.IsNullOrWhiteSpace(frame.id) || frame.layers==null ||
                        frame.layers.Length is 0 or >128 || Array.Exists(frame.layers,l=>!files.Contains(l.Path))) continue;
                    Add(frame);
                }
            }
            catch (Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("[Yuzu] 장면 미리보기 기록을 읽지 못했습니다. "+e.Message);
            }
        }

        void Add(Frame frame)
        {
            var key=(frame.sequence,frame.id);
            if(!shots.ContainsKey(key)) order.Enqueue(key);
            shots[key]=frame;
            while(order.Count>Limit) shots.Remove(order.Dequeue());
        }

        internal void Flush(bool force=false)
        {
            if(!dirty || cache==null || (!force && Time.realtimeSinceStartupAsDouble<nextFlush)) return;
            nextFlush=Time.realtimeSinceStartupAsDouble+5;
            try
            {
                var data=new FileData();
                foreach(var key in order) data.frames.Add(shots[key]);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(cache));
                AtomicFile.WriteAllText(cache,JsonUtility.ToJson(data));
                dirty=false;
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("[Yuzu] 장면 미리보기 기록을 쓸 수 없습니다. "+e.Message);
            }
        }
        readonly List<Image> pool=new();
        RectTransform root;

        internal void Record(PresentationStage stage, DialogueLogEntry entry)
        {
            if(stage==null || Screen.height<1 || Screen.width<1 || string.IsNullOrEmpty(entry.lineId)) return;
            var frames=new List<Layer>();
            rigs.Clear();
            stage.characterRigs.CollectAliveRigs(rigs);
            foreach(var rig in rigs)
            {
                if (!rig.RigRoot || !rig.RigRoot.gameObject.activeInHierarchy) continue;
                rig.RigRoot.GetComponentsInChildren(false,images);
                foreach(var img in images)
                {
                    if(!img.isActiveAndEnabled || !img.canvas || !img.overrideSprite || img.color.a<=0) continue;
                    float opacity=1;
                    img.GetComponentsInParent(false,groups);
                    foreach(var g in groups)
                    {
                        if (!g.enabled) continue;
                        opacity*=g.alpha;
                        if(g.ignoreParentGroups) break;
                    }
                    if(opacity>.001f) frames.Add(new Layer(img,corners,opacity));
                }
            }
            rigs.Clear();
            images.Clear();
            groups.Clear();
            frames.Sort((a,b)=>a.Depth.CompareTo(b.Depth));
            if (frames.Count==0) return;
            Add(new Frame{sequence=entry.lineSequence,id=entry.lineId,layers=frames.ToArray()});
            dirty=true;
        }

        internal bool Has(DialogueLogEntry entry) =>
            shots.ContainsKey((entry.lineSequence,entry.lineId));

        internal void Show(BacklogPanel panel,DialogueLogEntry entry)
        {
            panel.SetScenePreview(false);
            if(!Has(entry)) { Hide(); return; }
            if(!root || root.parent!=panel.transform)
            {
                pool.Clear();
                root=YuzuUI.Rect(panel.transform,"Backlog Stage",0,0,0,0);
                root.anchorMin=Vector2.zero;
                root.anchorMax=Vector2.one;
                root.pivot=Vector2.one*.5f;
                root.offsetMin=root.offsetMax=Vector2.zero;
                root.SetAsFirstSibling();
                var matte=root.gameObject.AddComponent<Image>();
                matte.color=KedColors.Charcoal;
                matte.raycastTarget=false;
            }
            root.gameObject.SetActive(true);
            var layers=shots[(entry.lineSequence,entry.lineId)].layers;
            for(int i=0;i<layers.Length;i++)
            {
                if (!layers[i].Art) layers[i].Art=ProjectPictures.ResolveFile(layers[i].Path);
                if (!layers[i].Art) { Hide(); return; }
            }
            var scale=Mathf.Min(root.rect.width/1920f,root.rect.height/1080f);
            while(pool.Count<layers.Length)
            {
                var t=YuzuUI.Rect(root,"Stage layer",0,0,0,0);
                t.anchorMin=t.anchorMax=t.pivot=Vector2.one*.5f;
                var img=t.gameObject.AddComponent<Image>();
                img.raycastTarget=false;
                pool.Add(img);
            }
            for(int i=0;i<pool.Count;i++)
            {
                Image image=pool[i];
                image.gameObject.SetActive(i<layers.Length);
                if(i>=layers.Length) continue;
                var pose=layers[i];
                image.sprite=pose.Art;
                image.color=pose.Tint;
                image.preserveAspect=pose.Preserve;
                var t=image.rectTransform;
                t.anchoredPosition=pose.Centre*scale;
                t.sizeDelta=new Vector2(pose.Size.x,Mathf.Abs(pose.Size.y))*scale;
                t.localScale=new Vector3(1,Mathf.Sign(pose.Size.y),1);
                t.localRotation=Quaternion.Euler(0,0,pose.Angle);
            }
            panel.SetScenePreview(true);
        }

        internal void Hide()
        {
            if(root) root.gameObject.SetActive(false);
            foreach(var image in pool) if(image) image.sprite=null;
        }
    }
}
