using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Persistence
{
    public static class SandboxSaveFormats
    {
        public const string LayoutFormatId = "chu2u.sandbox.layout";
        public const int CurrentLayoutSchemaVersion = 1;
    }

    [Serializable]
    public sealed class SandboxCameraBookmarkDto
    {
        public bool hasValue;
        public float focusLocalX;
        public float focusLocalZ;
        public float yawDegrees;
        public int tiltPresetIndex;
        public float zoom = 1.0f;
    }

    [Serializable]
    public sealed class SandboxActorRecordDto
    {
        public string instanceId;
        public string actorId;
        public string customLabel;
        public float localX;
        public float localZ;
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
    }

    [Serializable]
    public sealed class SandboxPlaceableRecordDto
    {
        public string instanceId;
        public string propId;
        public float localX;
        public float localZ;
        public int facingStep16;
        public string poiRole;
    }

    [Serializable]
    public sealed class SandboxLayoutDtoV1
    {
        public string layoutName = "Untitled";
        public int gridSnapMode; // 0=Off, 1=0.5m, 2=1.0m
        public bool showGridLines = true;
        public SandboxCameraBookmarkDto camera = new SandboxCameraBookmarkDto();
        public List<SandboxActorRecordDto> actors = new List<SandboxActorRecordDto>();
        public List<SandboxPlaceableRecordDto> props = new List<SandboxPlaceableRecordDto>();
    }
}
