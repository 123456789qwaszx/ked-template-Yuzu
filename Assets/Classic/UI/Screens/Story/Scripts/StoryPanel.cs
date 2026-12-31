using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    public enum StorySection { Flow, Extra, After }

    // 고정된 UI는 설정 화면과 같은 틀을 쓴다. 작품마다 달라지는 목록과 분기만 Content 안에 그린다.
    [UIViewKey("Ked.StoryPanel")]
    [RequireComponent(typeof(AudioSource))]
    public sealed class StoryPanel : UIPanel<StoryPanel.Refs>
    {
        public enum Refs
        {
            SafeAreaRoot, StoryFrame, GallerySurface, HeadingIcon, HeadingText, Back,
            GalleryTab, SceneTab, ProfilesTab, VoiceTab, Content,
            GalleryTabLabel, SceneTabLabel, ProfilesTabLabel, VoiceTabLabel,
            MusicRoom, MusicHeading, Track1, Track2, Track3, Track4, Track5, Track6, Track7, Track8,
            MusicPagePrevious, MusicPageNext, MusicPageNumber, MusicPrevious, MusicStop,
            MusicPlayback, MusicNext, MusicVolume, MusicVolumeValue
        }

        [SerializeField] private Sprite flowIcon, galleryIcon, afterIcon;

        private static readonly Refs[] Tabs =
            { Refs.GalleryTab, Refs.SceneTab, Refs.ProfilesTab, Refs.VoiceTab };

        private static readonly Refs[] TabLabels =
            { Refs.GalleryTabLabel, Refs.SceneTabLabel, Refs.ProfilesTabLabel, Refs.VoiceTabLabel };

        public string TabLabel(int index) => View.Text(TabLabels[index]).text;
        public RectTransform Content => View.Rect(Refs.Content);
        public event Action BackClicked;
        public event Action<int> TabClicked;

        public YuzuButton[] Tracks { get; private set; }
        public YuzuButton PreviousPage => View.Component<YuzuButton>(Refs.MusicPagePrevious);
        public YuzuButton NextPage => View.Component<YuzuButton>(Refs.MusicPageNext);
        public YuzuButton PreviousTrack => View.Component<YuzuButton>(Refs.MusicPrevious);
        public YuzuButton NextTrack => View.Component<YuzuButton>(Refs.MusicNext);
        public YuzuButton Stop => View.Component<YuzuButton>(Refs.MusicStop);
        public YuzuButton Playback => View.Component<YuzuButton>(Refs.MusicPlayback);
        public YuzuUI.RangeRow MusicVolume { get; private set; }

        protected override void OnInitialize()
        {
            Refs[] tracks = { Refs.Track1, Refs.Track2, Refs.Track3, Refs.Track4,
                Refs.Track5, Refs.Track6, Refs.Track7, Refs.Track8 };
            Tracks = Array.ConvertAll(tracks, id => View.Component<YuzuButton>(id));
            MusicVolume = new YuzuUI.RangeRow
            {
                slider = View.Component<Slider>(Refs.MusicVolume),
                output = View.Text(Refs.MusicVolumeValue)
            };
            KedUIUtil.OnClick(View.Button(Refs.Back), () => BackClicked?.Invoke(), UISound.Cancel);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                KedUIUtil.OnClick(View.Button(Tabs[i]), () => TabClicked?.Invoke(index), UISound.Toggle);
            }
        }

        public void Present(StorySection section, int activeTab, string back)
        {
            bool gallery = section == StorySection.Extra;
            View.Rect(Refs.MusicRoom).gameObject.SetActive(gallery && activeTab != 3);
            View.Rect(Refs.GallerySurface).gameObject.SetActive(section != StorySection.Flow);
            View.Text(Refs.HeadingText).text = section switch
            {
                StorySection.Flow => "FLOWCHART",
                StorySection.After => "AFTER STORIES",
                _ => "EXTRA"
            };
            var icon = View.Image(Refs.HeadingIcon);
            icon.sprite = section switch
            {
                StorySection.Flow => flowIcon,
                StorySection.After => afterIcon,
                _ => galleryIcon
            };
            icon.enabled = icon.sprite;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var button = View.Component<YuzuButton>(Tabs[i]);
                button.gameObject.SetActive(gallery);
                if (!gallery) continue;
                bool selected = i == activeTab;
                button.SetAppearance(selected ? "tabOn" : "tab",
                    selected ? Color.white : YuzuUI.Ink, selected);
            }
            View.Component<YuzuButton>(Refs.Back).SetAppearance(back, "pearl", YuzuUI.Ink, false);
        }

        public void PresentMusic(int page, int count, bool available, bool playing, bool canStop)
        {
            int pages = Mathf.Max(1, (count + Tracks.Length - 1) / Tracks.Length);
            View.Text(Refs.MusicPageNumber).text = $"{page + 1} / {pages}";
            PreviousPage.interactable = page > 0;
            NextPage.interactable = page + 1 < pages;
            PreviousTrack.interactable = NextTrack.interactable = Playback.interactable = available;
            Stop.interactable = canStop;
            Playback.SetAppearance(playing ? "II" : ">", "pearl", YuzuUI.Ink, false);
        }

        public void FocusBack() => KedUIUtil.Focus(View.Button(Refs.Back));

        private void LateUpdate() => YuzuUI.Fit(View.Rect(Refs.StoryFrame));
    }
}
