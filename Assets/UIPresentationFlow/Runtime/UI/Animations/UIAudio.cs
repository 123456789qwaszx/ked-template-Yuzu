using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public enum UISound
{
    Hover, Navigate, Press, Confirm, Cancel, Toggle, ValueChanged, Denied, Open, Close, Silent
}

public interface IUISounds : IButtonSounds
{
    void Play(UISound cue, AudioClip clip);
}

public static class UIAudio
{
    public static void Play(UISound cue, AudioClip clip = null)
    {
        if (cue == UISound.Silent) return;

        var sounds = ButtonFeedback.Sounds;
        if (sounds is IUISounds provider)
            provider.Play(cue, clip);
        else if (cue == UISound.Hover || cue == UISound.Navigate)
            sounds?.PlayHover();
        else if (cue == UISound.Confirm)
            sounds?.PlayClick();
    }
}

// 호스트가 공통음을 지정한다. 별도 오디오 시스템이 있는 앱은 IUISounds만 구현해도 된다.
[Serializable]
public sealed class UISoundBank : IUISounds
{
    [SerializeField] private AudioMixerGroup output;
    [Tooltip("같은 클립의 최소 재생 간격(초). 0이면 제한하지 않는다.")]
    [SerializeField, Min(0)] private float repeatInterval = 0.05f;
    [SerializeField] private AudioClip hover, navigate, press, confirm, cancel;
    [SerializeField] private AudioClip toggle, valueChanged, denied, open, close;

    private readonly Dictionary<AudioClip, double> _lastPlayed = new();
    private GameObject _host;
    private AudioSource _source;
    private IButtonSounds _previous;

    public void Attach(GameObject host)
    {
        if (host == null) throw new ArgumentNullException(nameof(host));
        if (_host != null || ReferenceEquals(ButtonFeedback.Sounds, this)) return;
        _host = host;
        _previous = ButtonFeedback.Sounds;
        ButtonFeedback.Sounds = this;
    }

    public void Detach()
    {
        _host = null;
        _lastPlayed.Clear();
        if (_source != null)
        {
            _source.Stop();
            UnityEngine.Object.Destroy(_source);
            _source = null;
        }

        // 씬을 겹쳐 전환하면 이전 호스트가 먼저 사라질 수 있다.
        if (ReferenceEquals(ButtonFeedback.Sounds, this))
            ButtonFeedback.Sounds = _previous;
        else
            for (var bank = ButtonFeedback.Sounds as UISoundBank; bank != null; bank = bank._previous as UISoundBank)
            {
                if (!ReferenceEquals(bank._previous, this)) continue;
                bank._previous = _previous;
                break;
            }
        _previous = null;
    }

    public void PlayHover() => Play(UISound.Hover);
    public void PlayClick() => Play(UISound.Confirm);

    public void Play(UISound cue, AudioClip clip = null)
    {
        if (cue == UISound.Silent || _host == null || !_host.activeInHierarchy) return;
        if (clip == null) clip = ClipFor(cue);
        if (clip == null) return;

        // 포인터와 키보드가 같은 클립을 쓰더라도 짧은 시간 안에 두 번 울리지 않는다.
        double now = Time.unscaledTimeAsDouble;
        if (_lastPlayed.TryGetValue(clip, out double last) && now - last < repeatInterval) return;
        _lastPlayed[clip] = now;

        if (_source == null)
        {
            _source = _host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }
        _source.outputAudioMixerGroup = output;
        _source.PlayOneShot(clip);
    }

    private AudioClip ClipFor(UISound cue) => cue switch
    {
        UISound.Hover => hover,
        UISound.Navigate => navigate,
        UISound.Press => press,
        UISound.Confirm => confirm,
        UISound.Cancel => cancel,
        UISound.Toggle => toggle,
        UISound.ValueChanged => valueChanged,
        UISound.Denied => denied,
        UISound.Open => open,
        UISound.Close => close,
        _ => null
    };
}
