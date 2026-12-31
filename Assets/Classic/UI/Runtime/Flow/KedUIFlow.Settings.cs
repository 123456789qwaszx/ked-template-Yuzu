using UnityEngine;

namespace Ked.Samples.UI
{
    // 설정 화면과 HUD가 같은 값을 바꾸고 재생에 즉시 반영한다.
    public sealed partial class KedUIFlow
    {
        // 본체 AudioVolumeSettings.DefaultVolume과 같은 값(그쪽은 상수를 내놓지 않는다).
        private const float DefaultChannelVolume = 0.8f;

        private readonly SettingsState _settings = new();

        private KedSettings SettingsValues => _settings.Values;

        // 기본값은 씬 · 본체에 적힌 값(출력 속도 · 자동 대기 · 배속)을 읽어 쓴다. 저장된 값이 있으면 그것을 적용한다.
        private void ConfigureSettings()
        {
            RestoreInterruptedDisplay();
            PlaybackSettings playback = _playbackState?.PlaybackSettings;

            _settings.SetDefaults(
                typeSpeed: _typewriter != null ? _typewriter.unitsPerSecond : 30f,
                autoDelay: playback != null ? playback.autoModeDelaySeconds : 1.5f,
                speedUp: playback != null ? playback.speedupModeMultiplier : 12f,
                minMultiplier: playback != null ? playback.speedupModeMinMultiplier : 2f,
                maxMultiplier: playback != null ? playback.speedupModeMaxMultiplier : 32f);

            _settings.Defaults.Scope = Library?.Scope ?? "";
            _settings.Adopt(KedSettings.Load(_settings.Defaults));
            ApplySettings();
        }

        private enum VolumeChannel { Master, Bgm, Sfx, Voice }

        private static Sprite SettingsArt() => ClassicLibrary.BackgroundArt("cover");

        private void HandleVolumeChanged(VolumeChannel channel, float value)
        {
            AudioVolumeSettings volume = Volume;

            switch (channel)
            {
                case VolumeChannel.Master:
                    _settings.SetMasterVolume(value);
                    ApplyMasterVolume();
                    SettingsValues.Store();
                    break;
                case VolumeChannel.Bgm:
                    volume?.SetBgmVolume(value);
                    break;
                case VolumeChannel.Sfx:
                    volume?.SetSfxVolume(value);
                    break;
                case VolumeChannel.Voice:
                    volume?.SetVoiceVolume(value);
                    break;
            }
        }

        private void HandleMuteChanged(bool muted)
        {
            _settings.SetMuted(muted);
            ApplyMasterVolume();
            SettingsValues.Store();
        }

        private void SetNarrationShade(float value)
        {
            SettingsValues.NarrationShade = Mathf.Clamp01(value);
            _playScreen.SetNarrationShade(SettingsValues.NarrationShade);
            SettingsValues.Store();
        }

        private void SetInstant(bool value)
        {
            SettingsValues.InstantText = value;
            ApplyTypeSpeed();
            SettingsValues.Store();
        }

        private void SetOutline(bool value)
        {
            SettingsValues.Outline = value;
            ApplyReadingOptions();
            SettingsValues.Store();
        }

        private void SetWaitForVoice(bool value)
        {
            SettingsValues.WaitForVoice = value;
            ApplyReadingOptions();
            SettingsValues.Store();
        }

        private void SetResumeAuto(bool value)
        {
            SettingsValues.ResumeAutoAfterChoice = value;
            SettingsValues.Store();
        }

        private void SetReadOnly(bool value)
        {
            if (!PlayerPrefs.HasKey(YuzuKey+"ctrlOnlyRead")) FlagSet("ctrlOnlyRead",OnlyRead);
            SettingsValues.ReadOnlySkip = value;
            SettingsValues.Store();
        }

        private void HandleTextScaleChanged(float scale)
        {
            _settings.SetTextScale(scale);
            ApplyTextScale();
            SettingsValues.Store();
        }

        private void HandleTypeSpeedChanged(float speed)
        {
            _settings.SetTypeSpeed(speed);
            ApplyTypeSpeed();
            SettingsValues.Store();
        }

        private void HandleBoxOpacityChanged(float opacity)
        {
            _settings.SetBoxOpacity(opacity);
            ApplyBoxOpacity();
            SettingsValues.Store();
        }

        private void HandleAutoDelayChanged(float seconds)
        {
            _settings.SetAutoDelay(seconds);
            ApplyPlaybackSettings();
            SettingsValues.Store();
        }

        #region 적용 — 엔진 · 본체

        private AudioVolumeSettings Volume => _audio != null ? _audio.Volume : null;

        // 지금 값을 엔진 · 본체에 모두 적용한다. 같은 값을 다시 적용해도 그대로다.
        private void ApplySettings()
        {
            ApplyMasterVolume();
            ApplyTextScale();
            ApplyTypeSpeed();
            ApplyBoxOpacity();
            _playScreen.SetNarrationShade(SettingsValues.NarrationShade);
            ApplyPlaybackSettings();
            ApplyReadingOptions();
        }

        private void ApplyMasterVolume()
        {
            AudioListener.volume = SettingsValues.Muted ? 0f : SettingsValues.MasterVolume;
        }

        // 글자 크기는 UIPF의 사용자 문맥(UIContext.TextScale)이다. 바꾸면 보이는 화면에 바로 다시 적용된다.
        private void ApplyTextScale()
        {
            UIContext context = _ui.Context;
            _ui.SetContext(context.With(context.ThemeId, context.LocaleId, SettingsValues.TextScale));
        }

        private void ApplyTypeSpeed()
        {
            if (_typewriter != null)
                _typewriter.unitsPerSecond = SettingsValues.InstantText ? 0f : SettingsValues.TypeSpeed;
        }

        // 대사창 불투명도는 재생 화면에 그린다.
        private void ApplyBoxOpacity()
        {
            _playScreen.SetDialogueOpacity(SettingsValues.BoxOpacity);
        }

        // 배속은 켜져 있어도 바로 바뀐다(SetSpeedUpMultiplier). 배속은 상태가 본체 범위 안의 보기로만 둔다.
        private void ApplyPlaybackSettings()
        {
            PlaybackSettings playback = _playbackState?.PlaybackSettings;
            if (playback == null)
                return;

            playback.autoModeDelaySeconds = SettingsValues.AutoDelay;

            if (Features != null)
                Features.SetSpeedUpMultiplier(SettingsValues.SpeedUpMultiplier);
            else
                playback.speedupModeMultiplier = SettingsValues.SpeedUpMultiplier;
        }

        #endregion
    }
}
