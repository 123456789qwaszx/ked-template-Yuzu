using NUnit.Framework;
using UnityEngine;

namespace UIPresentationFlow.Tests
{
    public sealed class UIAudioTests
    {
        private class LegacySounds : IButtonSounds
        {
            public int Hovers, Clicks;
            public void PlayHover() => Hovers++;
            public void PlayClick() => Clicks++;
        }

        private sealed class Sounds : LegacySounds, IUISounds
        {
            public UISound Last;
            public int Count;

            public void Play(UISound cue, AudioClip clip)
            {
                Last = cue;
                Count++;
            }
        }

        private IButtonSounds _previous;

        [SetUp]
        public void SetUp() => _previous = ButtonFeedback.Sounds;

        [TearDown]
        public void TearDown() => ButtonFeedback.Sounds = _previous;

        [Test]
        public void LegacyClickOnlyFiresOnConfirmation()
        {
            var sounds = new LegacySounds();
            ButtonFeedback.Sounds = sounds;
            UIAudio.Play(UISound.Navigate);
            UIAudio.Play(UISound.Hover);
            UIAudio.Play(UISound.Press);
            UIAudio.Play(UISound.Confirm);
            UIAudio.Play(UISound.Cancel);
            Assert.AreEqual(2, sounds.Hovers);
            Assert.AreEqual(1, sounds.Clicks);
        }

        [Test]
        public void ProviderReceivesOnlyTheRequestedCue()
        {
            var sounds = new Sounds();
            ButtonFeedback.Sounds = sounds;
            UIAudio.Play(UISound.Confirm);
            UIAudio.Play(UISound.Silent);
            Assert.AreEqual(1, sounds.Count);
            Assert.AreEqual(UISound.Confirm, sounds.Last);
            Assert.AreEqual(0, sounds.Clicks);
        }

        [Test]
        public void EmptyClipsAreSilentAndRemovingThePreviousHostPreservesTheNewOne()
        {
            var original = new LegacySounds();
            ButtonFeedback.Sounds = original;
            var host = new GameObject("UI");
            try
            {
                var first = new UISoundBank();
                var second = new UISoundBank();
                first.Attach(host);
                second.Attach(host);
                first.Detach();
                Assert.AreSame(second, ButtonFeedback.Sounds);
                UIAudio.Play(UISound.Confirm);
                Assert.IsNull(host.GetComponent<AudioSource>());
                second.Detach();
                Assert.AreSame(original, ButtonFeedback.Sounds);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
