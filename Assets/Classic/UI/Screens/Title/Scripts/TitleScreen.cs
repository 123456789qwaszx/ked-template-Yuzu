using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [UIViewKey("Ked.TitleScreen")]
    public sealed class TitleScreen : UIRoot<TitleScreen.Refs>, ILocalizedView
    {
        public enum Refs
        {
            SafeAreaRoot, Cover, Logo, TitleFallback, Status,
            NewGame, Load, Continue, Flowchart, OpenExtra, After, OpenSettings, Quit,
            Language, TitleMusicButton
        }

        public sealed class Model
        {
            public string WorkTitle, Status;
            public Func<AudioClip> LoadMusic;
            public Sprite Cover, Logo;
            public bool CanStart, CanContinue, ShowLoad, ShowExtra, PreferLoad, PreferExtra;
            public Action Recover;
        }

        private TitleMusic _music;
        private Model _model;
        private bool _english;
        public Button SettingsButton => View.Button(Refs.OpenSettings);

        protected override void OnInitialize()
        {
            _music = GetComponent<TitleMusic>();
            _music.Changed += UpdateMusic;
            KedUIUtil.OnClick(View.Button(Refs.TitleMusicButton), _music.Toggle);
        }

        public void Bind(Refs id, Action action)
        {
            EnsureInitialized();
            var button = View.Button(id);
            button.onClick.RemoveAllListeners();
            if (id == Refs.Continue)
                button.onClick.AddListener(() => (_model.Recover ?? action)());
            else button.onClick.AddListener(() => action());
        }

        public void Present(Model model)
        {
            _model = model;
            _music.Configure(model.LoadMusic);
            // overrideSprite keeps the designer's Source Image intact across project reloads.
            var cover = View.Image(Refs.Cover);
            var logo = View.Image(Refs.Logo);
            cover.overrideSprite = cover.sprite ? null : model.Cover;
            logo.overrideSprite = logo.sprite ? null : model.Logo;
            logo.enabled = logo.overrideSprite != null;
            var fallback = View.Text(Refs.TitleFallback);
            fallback.gameObject.SetActive(!logo.enabled);
            if (!logo.enabled && !Application.isEditor && !string.IsNullOrWhiteSpace(model.WorkTitle))
                fallback.text = model.WorkTitle;
            KedUIUtil.SetText(View.Text(Refs.Status), model.Status);
            View.Button(Refs.NewGame).interactable = model.CanStart;
            View.Button(Refs.Continue).interactable = model.CanContinue || model.Recover != null;
            View.Button(Refs.Load).interactable = model.ShowLoad;
            UpdateLanguage();
            var first = model.Recover != null || model.CanContinue ? Refs.Continue :
                model.PreferLoad && model.ShowLoad ? Refs.Load :
                model.PreferExtra && model.ShowExtra ? Refs.OpenExtra :
                model.CanStart ? Refs.NewGame : Refs.OpenSettings;
            KedUIUtil.Focus(View.Button(first));
        }

        public void Relocalize(Localizer localizer)
        {
            _english = localizer.Locale.StartsWith("en", StringComparison.OrdinalIgnoreCase);
            if (_model != null) UpdateLanguage();
        }

        void UpdateLanguage()
        {
            bool recover = _model.Recover != null;
            Label(Refs.NewGame, "처음부터", "NEW GAME");
            Label(Refs.Load, "불러오기", "LOAD");
            Label(Refs.Continue, recover ? "기록 복구" : "이어하기", recover ? "RECOVER" : "CONTINUE");
            Label(Refs.Flowchart, "분기표", "FLOWCHART");
            Label(Refs.OpenExtra, "감상실", "EXTRA");
            Label(Refs.After, "후일담", "AFTER");
            Label(Refs.OpenSettings, "환경설정", "SETTINGS");
            Label(Refs.Quit, "종료", "EXIT");
            Label(Refs.Language, "English", "한국어");
            UpdateMusic();
        }

        void Label(Refs id, string ko, string en) =>
            View.Button(id).GetComponentInChildren<TMPro.TMP_Text>(true).text = _english ? en : ko;

        void UpdateMusic()
        {
            var button = View.Button(Refs.TitleMusicButton);
            bool lostFocus = !_music.Available && KedUIUtil.CurrentFocus() == button.gameObject;
            button.gameObject.SetActive(_music.Available);
            Label(Refs.TitleMusicButton, _music.Playing ? "음악 끄기" : "음악", _music.Playing ? "BGM OFF" : "BGM");
            if (lostFocus) KedUIUtil.Focus(SettingsButton);
        }

        protected override void OnDestroy()
        {
            if (_music != null) _music.Changed -= UpdateMusic;
            base.OnDestroy();
        }
    }
}
