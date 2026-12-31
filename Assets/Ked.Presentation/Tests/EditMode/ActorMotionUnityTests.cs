using System;
using System.Collections;
using System.Collections.Generic;
using Ked.Presentation.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ked.Presentation.Tests
{
    public sealed class ActorMotionUnityTests
    {
        private sealed class Pace : ICommandCompressionPolicy
        {
            public bool ShouldCompress { get; set; }
        }

        private RectTransform _canvas;
        private PresentationStage _stage;
        private PresentationControlCommandFactory _factory;
        private readonly Pace _pace = new();

        [SetUp]
        public void SetUp()
        {
            _stage = new PresentationStage();
            _factory = new PresentationControlCommandFactory(_stage);
            _canvas = (RectTransform)new GameObject("Canvas", typeof(RectTransform)).transform;
            _canvas.sizeDelta = new Vector2(1920, 1080);
            _pace.ShouldCompress = false;
        }

        [TearDown]
        public void TearDown()
        {
            _stage.Clear();
            Object.DestroyImmediate(_canvas.gameObject);
        }

        private RectTransform Window()
        {
            var window = (RectTransform)new GameObject("Window", typeof(RectTransform), typeof(CanvasGroup)).transform;
            window.SetParent(_canvas, false);
            window.anchorMin = new Vector2(.1f, 0);
            window.anchorMax = new Vector2(.9f, .3f);
            window.pivot = new Vector2(.25f, .75f);
            window.anchoredPosition = new Vector2(10, 80);
            window.localScale = new Vector3(.8f, .7f, 1);
            window.GetComponent<CanvasGroup>().alpha = .75f;
            return window;
        }

        private static ActorMotionCommandSpec Read(string name, params string[] args)
        {
            var parser = new StageCommandBridge(null);
            var result = new List<CommandSpecBase>();
            Assert.IsTrue(parser.TryParse(new StageCommand(name, args), result));
            return (ActorMotionCommandSpec)result[0];
        }

        private ISequenceCommand Play(ActorMotionCommandSpec spec)
        {
            Assert.IsTrue(_factory.TryCreate(spec, out var command));
            Run(command);
            return command;
        }

        private void Run(ISequenceCommand command)
        {
            var run = command.Execute(new CommandRunScope(_pace));
            while (run.MoveNext())
                if (run.Current is IEnumerator inner) Assert.IsFalse(inner.MoveNext());
        }

        [Test]
        public void WrapperKeepsOriginalGeometryAndDoesNotCompeteWithUiAlpha()
        {
            var window = Window();
            var position = window.position;
            var size = window.rect.size;
            using (_stage.actorMotion.Register("Main", window))
            {
                Assert.Less(Vector3.Distance(position, window.position), .001f);
                Assert.AreEqual(size, window.rect.size);
                Play(Read("actor_move", "Main", "0u", "2u"));
                Play(Read("actor_scale", "Main", "2"));
                Play(Read("actor_alpha", "Main", "0"));
                Play(Read("actor_rotate", "Main", "90"));
                CommandTweens.TickMicroseconds(200000);
                Assert.Less(Vector3.Distance(position + Vector3.up * 40, window.position), .001f);
                Assert.AreEqual(.5f, window.parent.GetComponent<CanvasGroup>().alpha);
                Assert.AreEqual(.75f, window.GetComponent<CanvasGroup>().alpha);
                Assert.AreEqual(new Vector3(.8f, .7f, 1), window.localScale);
                Assert.AreEqual(1.5f, window.parent.localScale.x);
                Assert.That(window.parent.localEulerAngles.z, Is.EqualTo(45f).Within(.001));
                _stage.Clear();
                Assert.AreEqual(Vector3.one, window.parent.localScale);
                Assert.AreEqual(1, window.parent.GetComponent<CanvasGroup>().alpha);
                Assert.Less(Vector3.Distance(position, window.position), .001f);
            }
            Assert.AreSame(_canvas, window.parent);
            Assert.AreEqual(1, _canvas.childCount);
            Assert.AreEqual(new Vector2(10, 80), window.anchoredPosition);
        }

        [Test]
        public void ClaimReplacesOnlyOneChannelAndCaptureCanRestoreTheSameInstance()
        {
            _stage.actorMotion.Register("choice.Default", Window());
            var move = Read("actor_move", "choice.Default", "0u", "2u");
            var capture = new PreviewStageCapture(_stage, null, null, null).Capture(move);
            Play(move);
            Play(Read("actor_alpha", "choice.Default", "0"));
            CommandTweens.TickMicroseconds(200000);
            Play(Read("actor_move", "choice.Default", "0u", "-1u", ".2s", "InQuad"));
            CommandTweens.TickMicroseconds(100000);
            Assert.IsTrue(_stage.actorMotion.TryGet("choice.Default", out var now));
            Assert.That(now.Offset.Y, Is.EqualTo(20).Within(.001));
            Assert.That(now.Alpha, Is.EqualTo(.25).Within(.001));
            CommandTweens.TickMicroseconds(100000);
            capture();
            Assert.IsTrue(_stage.actorMotion.TryGet("choice.Default", out var restored));
            Assert.AreEqual(ActorMotionState.Identity, restored);
            _pace.ShouldCompress = true;
            Play(move);
            Assert.IsTrue(_stage.actorMotion.TryGet("choice.Default", out var skipped));
            Assert.AreEqual(80, skipped.Offset.Y);
        }

        [Test]
        public void LateSkipCannotCommitIntoAReplacedChannelOrReusedWrapper()
        {
            var wrapper = Window();
            var firstRegistration = _stage.actorMotion.RegisterWrapper("Main", wrapper);
            var first = Play(Read("actor_move", "Main", "0u", "2u"));
            CommandTweens.TickMicroseconds(100000);
            var second = Play(Read("actor_move", "Main", "0u", "-2u"));
            _pace.ShouldCompress = true;
            Run(first); // 이전 명령의 OnSkip이 뒤늦게 도착해도 새 연출의 출발점을 건드리지 않는다.
            Assert.That(wrapper.anchoredPosition.y, Is.EqualTo(100).Within(.001));

            firstRegistration.Dispose();
            using (_stage.actorMotion.RegisterWrapper("Main", wrapper))
            {
                Play(Read("actor_move", "Main", "0u", "3u"));
                Run(second); // 같은 ID, 같은 Transform까지 재사용한 경우.
                CommandTweens.TickMicroseconds(400000);
                Assert.That(wrapper.anchoredPosition.y, Is.EqualTo(200).Within(.001));
            }
            Assert.AreEqual(80, wrapper.anchoredPosition.y);
        }

        [Test]
        public void StaleRegistrationAndCaptureCannotTouchAReplacement()
        {
            var old = _stage.actorMotion.Register("Bubble", Window());
            var move = Read("actor_move", "Bubble", "2u", "0u");
            var restore = new PreviewStageCapture(_stage, null, null, null).Capture(move);
            Play(move);
            _stage.actorMotion.Unregister("Bubble");
            _stage.actorMotion.Register("Bubble", Window());
            old.Dispose();
            CommandTweens.TickMicroseconds(400000);
            Assert.Throws<InvalidOperationException>(() => restore());
            Assert.IsTrue(_stage.actorMotion.TryGet("Bubble", out var current));
            Assert.AreEqual(ActorMotionState.Identity, current);
        }

        [Test]
        public void ReplacingThePictureUsesTheNewCenterForTheExistingScale()
        {
            var stages = new StageRigRegistry(new StageRigBuilder()) { OverlayMount = _canvas };
            var popups = new PopupLayer(stages, _stage.actorMotion);
            popups.Open("Photo", null, new Vector2(24, 30), 1, 0, 0);
            Play(Read("actor_scale", "popup.photo", "2", "0s"));
            popups.Open("photo", null, new Vector2(100, 50), 1, 0, 0);
            var root = _canvas.GetChild(0);
            Assert.AreEqual(1, root.childCount);
            var wrapper = (RectTransform)root.GetChild(0);
            Assert.AreEqual(new Vector2(-100, -50), wrapper.anchoredPosition);
            Assert.IsTrue(popups.Close("Photo", 0));
        }

        [Test]
        public void PopupCanReopenWhileItsPreviousInstanceIsFadingOut()
        {
            var stages = new StageRigRegistry(new StageRigBuilder()) { OverlayMount = _canvas };
            var popups = new PopupLayer(stages, _stage.actorMotion);
            popups.Open("photo", null, new Vector2(24, 30), 1.5f, 0, 0);
            Play(Read("actor_scale", "popup.photo", "2", "0s"));
            Assert.IsTrue(popups.Close("photo", .3f));
            Assert.IsFalse(_stage.actorMotion.TryGet("popup.photo", out _));
            popups.Open("photo", null, Vector2.zero, 1, 0, 0);
            CommandTweens.TickMicroseconds(300000);
            Assert.IsTrue(_stage.actorMotion.TryGet("popup.photo", out var fresh));
            Assert.AreEqual(1, fresh.Scale);
            Assert.AreEqual(1, _canvas.GetChild(0).childCount);
            popups.Clear();
            Assert.IsFalse(_stage.actorMotion.TryGet("popup.photo", out _));
            Assert.AreEqual(0, _canvas.GetChild(0).childCount);
        }
    }
}
