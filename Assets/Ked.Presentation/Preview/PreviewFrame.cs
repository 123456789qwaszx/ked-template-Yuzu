using System;
using System.Collections.Generic;
using System.Linq;
using Ked.Presentation.Core;

namespace Ked.Presentation.Preview
{
    public sealed class PreviewFrame
    {
        public StageState State { get; }
        public IReadOnlyList<PreviewSlot> Slots { get; }
        // 촬영소의 인물이 본편 무대에 한 번 더 나타나지 않게 분리한다.
        public PreviewSlot StudioPortrait { get; }

        internal PreviewFrame(StageState state, IReadOnlyDictionary<string, string> images, LayerProfileCurve profile)
        {
            State = state;
            if (state.TryGetAttachment(StageRoles.PortraitSlotKey, out var portrait) &&
                portrait.StageKey == StageRoles.StudioStageKey)
                StudioPortrait = new PreviewSlot(state, StageRoles.PortraitSlotKey, images, profile);
            Slots = state.Slots.Where(id => state.GetAttachment(id).StageKey != StageRoles.StudioStageKey)
                .Select(id => new PreviewSlot(state, id, images, profile))
                .OrderBy(item => item.Depth).ToArray();
        }
    }

    /// <summary>Projected sprite corners use a centered, Y-up canvas, in reference pixels.</summary>
    public sealed class PreviewSlot
    {
        public string Id { get; }
        public string Stage { get; }
        public string Character { get; }
        public string Variant { get; }
        public string Sprite { get; }
        public bool Background => Character == null && !string.IsNullOrEmpty(Sprite);
        public float Depth { get; }
        public float Alpha { get; }
        public Vec2 Position { get; }
        public float Scale { get; }
        public float Rotation { get; }
        public Vec2 TopLeft { get; }
        public Vec2 TopRight { get; }
        public Vec2 BottomLeft { get; }

        internal PreviewSlot(StageState state, string slot, IReadOnlyDictionary<string, string> images, LayerProfileCurve profile)
        {
            Id = slot;
            Stage = state.GetAttachment(slot).StageKey;
            if (state.TryGetCharacter(slot, out var character)) Character = character;
            Variant = state.GetVariant(slot);
            if (images.TryGetValue(slot, out var sprite)) Sprite = sprite;
            Depth = state.GetSlotDepth(slot);
            string Key(string node) => StageState.NodeKeyOf(slot, node);
            var tree = state.Nodes;
            Alpha = state.GetAlpha(Key(NodeTargets.PortraitParentNodeId));
            Position = tree.GetState(Key(NodeTargets.SlotTrackNodeId)).AnchoredPosition;
            Scale = tree.GetState(Key("CharacterPortrait_ActingScale")).LocalScale.X;
            Rotation = tree.GetState(Key("CharacterPortrait_SwayPivot")).LocalEulerAngles.Z;
            string image = Key(NodeTargets.PortraitImageNodeId);
            var pivot = tree.GetState(image).Pivot;
            var size = tree.GetRectSize(image);
            var shot = StageRoles.Of(Stage) == StageRole.Main ? state.Shot : ShotIntentState.Default;
            var camera = ShotLayoutMath.SolveCamera(shot);
            var layer = ShotLayoutMath.SolveLayer(shot, Depth, profile);
            Vec2 Project(float x, float y)
            {
                var local = new Vec3((x - pivot.X) * size.X, (y - pivot.Y) * size.Y, 0);
                var point = tree.TransformPoint(image, local).XY;
                return ShotLayoutMath.ProjectToRigSpace(point, camera, layer);
            }
            TopLeft = Project(0,1);
            TopRight = Project(1,1);
            BottomLeft = Project(0,0);
        }
    }
}
