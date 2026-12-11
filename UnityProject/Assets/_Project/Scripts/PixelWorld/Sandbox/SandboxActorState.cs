using System;
using Chu2uDungeon.Persistence;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    [Serializable]
    public sealed class SandboxActorState
    {
        public string instanceId;
        public string actorId;
        public string customLabel = "";
        public Vector2 localPosition;
        public int facingStep16;
        public float scale = 1.0f;
        public int animIndex;
        public bool loopAnim = true;
        public bool paused;
        public float playbackSpeed = 1.0f;
        public int expressionIndex = -1;
        public int emotionBubbleId = -1;
        public int additiveOverlayId;
        public bool showRightHandProp = true;
        public bool showOverheadItem;
        public int castTargetSide;
        public bool specialToggleA;
        public bool specialToggleB;
        public string brainModeId = "manual";

        public SandboxActorState Clone(string newInstanceId = null)
        {
            return new SandboxActorState
            {
                instanceId = string.IsNullOrEmpty(newInstanceId) ? instanceId : newInstanceId,
                actorId = actorId,
                customLabel = customLabel,
                localPosition = localPosition,
                facingStep16 = facingStep16,
                scale = scale,
                animIndex = animIndex,
                loopAnim = loopAnim,
                paused = paused,
                playbackSpeed = playbackSpeed,
                expressionIndex = expressionIndex,
                emotionBubbleId = emotionBubbleId,
                additiveOverlayId = additiveOverlayId,
                showRightHandProp = showRightHandProp,
                showOverheadItem = showOverheadItem,
                castTargetSide = castTargetSide,
                specialToggleA = specialToggleA,
                specialToggleB = specialToggleB,
                brainModeId = string.IsNullOrEmpty(brainModeId) ? "manual" : brainModeId
            };
        }

        public SandboxActorRecordDto ToDto()
        {
            return new SandboxActorRecordDto
            {
                instanceId = instanceId,
                actorId = actorId,
                customLabel = customLabel ?? string.Empty,
                localX = localPosition.x,
                localZ = localPosition.y,
                facingStep16 = ((facingStep16 % 16) + 16) % 16,
                scale = scale,
                animIndex = animIndex,
                loopAnim = loopAnim,
                paused = paused,
                playbackSpeed = playbackSpeed,
                expressionIndex = expressionIndex,
                emotionBubbleId = emotionBubbleId,
                additiveOverlayId = additiveOverlayId,
                showRightHandProp = showRightHandProp,
                showOverheadItem = showOverheadItem,
                castTargetSide = castTargetSide,
                specialToggleA = specialToggleA,
                specialToggleB = specialToggleB,
                brainModeId = string.IsNullOrEmpty(brainModeId) ? "manual" : brainModeId
            };
        }

        public static SandboxActorState FromDto(SandboxActorRecordDto dto)
        {
            return new SandboxActorState
            {
                instanceId = dto.instanceId,
                actorId = dto.actorId,
                customLabel = dto.customLabel ?? string.Empty,
                localPosition = new Vector2(dto.localX, dto.localZ),
                facingStep16 = ((dto.facingStep16 % 16) + 16) % 16,
                scale = dto.scale,
                animIndex = dto.animIndex,
                loopAnim = dto.loopAnim,
                paused = dto.paused,
                playbackSpeed = dto.playbackSpeed,
                expressionIndex = dto.expressionIndex,
                emotionBubbleId = dto.emotionBubbleId,
                additiveOverlayId = dto.additiveOverlayId,
                showRightHandProp = dto.showRightHandProp,
                showOverheadItem = dto.showOverheadItem,
                castTargetSide = dto.castTargetSide,
                specialToggleA = dto.specialToggleA,
                specialToggleB = dto.specialToggleB,
                brainModeId = string.IsNullOrEmpty(dto.brainModeId) ? "manual" : dto.brainModeId
            };
        }
    }
}
