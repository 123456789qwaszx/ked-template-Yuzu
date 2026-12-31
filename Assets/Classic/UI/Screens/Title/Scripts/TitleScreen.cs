using System;
using UnityEngine;

namespace Ked.Samples.UI
{
    [UIViewKey("Ked.TitleScreen")]
    [RequireComponent(typeof(TitleMusic))]
    public sealed class TitleScreen : UIRoot<TitleScreen.Refs>, ILocalizedView
    {
        public enum Refs
        {
            Cover, SafeAreaRoot, Logo, TitleFallback, MenuShade, Menu, Status,
            NewGame, NewGameLabel,
            Load, LoadLabel,
            Continue, ContinueLabel,
            Flowchart, FlowchartLabel,
            OpenExtra, OpenExtraLabel,
            After, AfterLabel,
            OpenSettings, OpenSettingsLabel,
            Quit, QuitLabel,
            Language, LanguageLabel,
            TitleMusicButton, TitleMusicLabel
        }

        public sealed class Model
        {
            public Sprite Cover, Logo;
            public string WorkTitle, Status;
            public bool CanStart, CanLoad, CanContinue, CanRecover;
            public Refs FirstChoice;
        }

        public event Action StartClicked;
        public event Action LoadClicked;
        public event Action ContinueClicked;
        public event Action FlowchartClicked;
        public event Action ExtraClicked;
        public event Action AfterClicked;
        public event Action SettingsClicked;
        public event Action QuitClicked;
        public event Action LanguageClicked;

        private TitleMusic _music;
        private Localizer _texts;
        private bool _recover;

        protected override void OnInitialize()
        {
            KedUIUtil.OnClick(View.Button(Refs.NewGame), () => StartClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.Load), () => LoadClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.Continue), () => ContinueClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.Flowchart), () => FlowchartClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.OpenExtra), () => ExtraClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.After), () => AfterClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.OpenSettings), () => SettingsClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.Quit), () => QuitClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.Language), () => LanguageClicked?.Invoke());

            _music = GetComponent<TitleMusic>();
            _music.Changed += RefreshMusic;
            KedUIUtil.OnClick(View.Button(Refs.TitleMusicButton), _music.Toggle);
        }

        public void Present(Model model, bool entering)
        {
            SetArtwork(model.Cover, model.Logo, model.WorkTitle);
            KedUIUtil.SetText(View.Text(Refs.Status), model.Status);
            View.Button(Refs.NewGame).interactable = model.CanStart;
            View.Button(Refs.Load).interactable = model.CanLoad;
            View.Button(Refs.Continue).interactable = model.CanContinue || model.CanRecover;
            _recover = model.CanRecover;
            RefreshContinue();
            RefreshMusic();

            if (entering || KedUIUtil.CurrentFocus() == null)
                KedUIUtil.Focus(View.Button(model.FirstChoice));
        }

        // 프리팹에서 직접 지정한 이미지를 우선한다. 작품 이미지는 빈 칸에만 표시한다.
        private void SetArtwork(Sprite coverArt, Sprite logoArt, string workTitle)
        {
            var cover = View.Image(Refs.Cover);
            var logo = View.Image(Refs.Logo);
            cover.overrideSprite = cover.sprite ? null : coverArt;
            logo.overrideSprite = logo.sprite ? null : logoArt;
            logo.enabled = logo.overrideSprite != null;

            var fallback = View.Text(Refs.TitleFallback);
            KedUIUtil.SetActive(fallback, !logo.enabled);
            if (!string.IsNullOrWhiteSpace(workTitle))
                KedUIUtil.SetText(fallback, workTitle);
        }

        public void Relocalize(Localizer texts)
        {
            EnsureInitialized();
            _texts = texts;
            RefreshContinue();
            RefreshMusic();
        }

        private void RefreshContinue()
        {
            KedUIUtil.SetText(View.Text(Refs.ContinueLabel),
                KedUIUtil.Text(_texts, _recover ? "title.recover" : "title.continue"));
        }

        private void RefreshMusic()
        {
            var button = View.Button(Refs.TitleMusicButton);
            bool lostFocus = !_music.Available && KedUIUtil.CurrentFocus() == button.gameObject;
            KedUIUtil.SetActive(button, _music.Available);
            KedUIUtil.SetText(View.Text(Refs.TitleMusicLabel),
                KedUIUtil.Text(_texts, _music.Playing ? "title.musicOff" : "title.musicOn"));
            if (lostFocus) KedUIUtil.Focus(View.Button(Refs.Language));
        }

        protected override void OnDestroy()
        {
            if (_music != null) _music.Changed -= RefreshMusic;
            base.OnDestroy();
        }
    }
}
