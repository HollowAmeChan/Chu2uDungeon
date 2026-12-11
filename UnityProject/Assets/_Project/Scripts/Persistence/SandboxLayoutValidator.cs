using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.Persistence
{
    /// <summary>
    /// Validates and sanitizes SandboxLayoutDtoV1 instances, skipping unknown/null records
    /// and clamping out-of-bounds or non-finite parameters with structured warnings.
    /// </summary>
    public sealed class SandboxLayoutValidator : ISaveValidator<SandboxLayoutDtoV1>
    {
        public const float DefaultArenaHalfExtent = 10.0f;
        public const float DefaultMinScale = 0.5f;
        public const float DefaultMaxScale = 2.0f;
        public const int DefaultMaxAnimIndex = 64;
        public const int DefaultMaxExpressionIndex = 31;

        private readonly Func<string, bool> _isActorIdKnown;
        private readonly Func<string, int> _getMaxAnimIndexForActor;
        private readonly Func<string, int> _getMaxExprIndexForActor;
        private readonly float _arenaHalfExtent;
        private readonly float _minScale;
        private readonly float _maxScale;

        public SandboxLayoutValidator(
            Func<string, bool> isActorIdKnown = null,
            Func<string, int> getMaxAnimIndexForActor = null,
            Func<string, int> getMaxExprIndexForActor = null,
            float arenaHalfExtent = DefaultArenaHalfExtent,
            float minScale = DefaultMinScale,
            float maxScale = DefaultMaxScale)
        {
            _isActorIdKnown = isActorIdKnown;
            _getMaxAnimIndexForActor = getMaxAnimIndexForActor;
            _getMaxExprIndexForActor = getMaxExprIndexForActor;
            _arenaHalfExtent = Mathf.Max(1.0f, arenaHalfExtent);
            _minScale = Mathf.Max(0.1f, minScale);
            _maxScale = Mathf.Max(_minScale, maxScale);
        }

        public bool ValidateAndSanitize(SandboxLayoutDtoV1 dto, SaveDiagnosticLog log)
        {
            if (dto == null)
            {
                log?.AddError("NullLayoutDto", "Sandbox layout DTO is null.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(dto.layoutName))
                dto.layoutName = "Untitled";

            if (dto.gridSnapMode < 0 || dto.gridSnapMode > 2)
            {
                log?.AddWarning("GridSnapModeClamped", $"gridSnapMode {dto.gridSnapMode} clamped to [0, 2].");
                dto.gridSnapMode = Mathf.Clamp(dto.gridSnapMode, 0, 2);
            }

            if (dto.camera == null)
                dto.camera = new SandboxCameraBookmarkDto();
            else
                SanitizeCamera(dto.camera, log);

            if (dto.actors == null)
                dto.actors = new List<SandboxActorRecordDto>();

            if (dto.props == null)
                dto.props = new List<SandboxPlaceableRecordDto>();

            var sanitizedActors = new List<SandboxActorRecordDto>(dto.actors.Count);
            var seenInstanceIds = new HashSet<string>(StringComparer.Ordinal);
            int generatedSuffix = 1;

            for (int i = 0; i < dto.actors.Count; i++)
            {
                SandboxActorRecordDto actor = dto.actors[i];
                if (actor == null)
                {
                    log?.AddWarning("NullActorSkipped", $"Skipped null actor record at index {i}.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(actor.actorId))
                {
                    log?.AddWarning("EmptyActorIdSkipped", $"Skipped actor record at index {i} with empty actorId.");
                    continue;
                }

                if (_isActorIdKnown != null && !_isActorIdKnown(actor.actorId))
                {
                    log?.AddWarning("UnknownActorIdSkipped", $"Skipped unregistered actorId: '{actor.actorId}'.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(actor.instanceId))
                {
                    actor.instanceId = AllocateUniqueInstanceId(seenInstanceIds, ref generatedSuffix);
                    log?.AddWarning("EmptyInstanceIdRegenerated", $"Assigned new instanceId '{actor.instanceId}' for '{actor.actorId}'.");
                }
                else if (!seenInstanceIds.Add(actor.instanceId))
                {
                    string oldId = actor.instanceId;
                    actor.instanceId = AllocateUniqueInstanceId(seenInstanceIds, ref generatedSuffix);
                    log?.AddWarning(
                        "DuplicateInstanceIdRegenerated",
                        $"Duplicate instanceId '{oldId}' for '{actor.actorId}' reassigned to '{actor.instanceId}'.");
                }

                actor.localX = SanitizeCoordinate(actor.localX, "localX", actor.actorId, log);
                actor.localZ = SanitizeCoordinate(actor.localZ, "localZ", actor.actorId, log);

                if (actor.facingStep16 < 0 || actor.facingStep16 > 15)
                {
                    int wrapped = ((actor.facingStep16 % 16) + 16) % 16;
                    log?.AddWarning(
                        "FacingStepClamped",
                        $"Actor '{actor.actorId}' facingStep16 {actor.facingStep16} wrapped to {wrapped}.");
                    actor.facingStep16 = wrapped;
                }

                if (!IsFinite(actor.scale) || actor.scale <= 0f)
                {
                    log?.AddWarning("ScaleClamped", $"Actor '{actor.actorId}' invalid scale {actor.scale} reset to 1.0.");
                    actor.scale = 1.0f;
                }
                else if (actor.scale < _minScale || actor.scale > _maxScale)
                {
                    float clamped = Mathf.Clamp(actor.scale, _minScale, _maxScale);
                    log?.AddWarning("ScaleClamped", $"Actor '{actor.actorId}' scale {actor.scale:0.##} clamped to {clamped:0.##}.");
                    actor.scale = clamped;
                }

                int maxAnim = _getMaxAnimIndexForActor != null
                    ? Mathf.Max(0, _getMaxAnimIndexForActor(actor.actorId))
                    : DefaultMaxAnimIndex;
                if (actor.animIndex < 0 || actor.animIndex > maxAnim)
                {
                    int clampedAnim = Mathf.Clamp(actor.animIndex, 0, maxAnim);
                    log?.AddWarning(
                        "AnimIndexClamped",
                        $"Actor '{actor.actorId}' animIndex {actor.animIndex} clamped to {clampedAnim}.");
                    actor.animIndex = clampedAnim;
                }

                if (!IsFinite(actor.playbackSpeed) || actor.playbackSpeed <= 0f)
                {
                    log?.AddWarning("PlaybackSpeedClamped", $"Actor '{actor.actorId}' playbackSpeed reset to 1.0.");
                    actor.playbackSpeed = 1.0f;
                }
                else if (actor.playbackSpeed < 0.25f || actor.playbackSpeed > 3.0f)
                {
                    float clampedSpeed = Mathf.Clamp(actor.playbackSpeed, 0.25f, 3.0f);
                    log?.AddWarning(
                        "PlaybackSpeedClamped",
                        $"Actor '{actor.actorId}' playbackSpeed {actor.playbackSpeed:0.##} clamped to {clampedSpeed:0.##}.");
                    actor.playbackSpeed = clampedSpeed;
                }

                int maxExpr = _getMaxExprIndexForActor != null
                    ? Mathf.Max(-1, _getMaxExprIndexForActor(actor.actorId))
                    : DefaultMaxExpressionIndex;
                if (actor.expressionIndex < -1 || actor.expressionIndex > maxExpr)
                {
                    log?.AddWarning(
                        "ExpressionIndexClamped",
                        $"Actor '{actor.actorId}' expressionIndex {actor.expressionIndex} reset to -1.");
                    actor.expressionIndex = -1;
                }

                if (actor.emotionBubbleId < -1 || actor.emotionBubbleId > 8)
                {
                    log?.AddWarning(
                        "EmotionBubbleClamped",
                        $"Actor '{actor.actorId}' emotionBubbleId {actor.emotionBubbleId} reset to -1.");
                    actor.emotionBubbleId = -1;
                }

                if (actor.additiveOverlayId < 0 || actor.additiveOverlayId > 1)
                {
                    log?.AddWarning(
                        "AdditiveOverlayClamped",
                        $"Actor '{actor.actorId}' additiveOverlayId {actor.additiveOverlayId} clamped to 0.");
                    actor.additiveOverlayId = 0;
                }

                if (actor.castTargetSide < 0 || actor.castTargetSide > 1)
                    actor.castTargetSide = Mathf.Clamp(actor.castTargetSide, 0, 1);

                if (string.IsNullOrWhiteSpace(actor.brainModeId))
                    actor.brainModeId = "manual";

                sanitizedActors.Add(actor);
            }

            dto.actors = sanitizedActors;

            for (int i = dto.props.Count - 1; i >= 0; i--)
            {
                SandboxPlaceableRecordDto prop = dto.props[i];
                if (prop == null || string.IsNullOrWhiteSpace(prop.propId))
                {
                    dto.props.RemoveAt(i);
                    log?.AddWarning("InvalidPropRemoved", $"Removed invalid placeable record at index {i}.");
                    continue;
                }

                prop.localX = SanitizeCoordinate(prop.localX, "prop.localX", prop.propId, log);
                prop.localZ = SanitizeCoordinate(prop.localZ, "prop.localZ", prop.propId, log);
                prop.facingStep16 = ((prop.facingStep16 % 16) + 16) % 16;
            }

            return true;
        }

        private void SanitizeCamera(SandboxCameraBookmarkDto cam, SaveDiagnosticLog log)
        {
            if (!cam.hasValue)
                return;

            if (!IsFinite(cam.focusLocalX) || !IsFinite(cam.focusLocalZ) ||
                !IsFinite(cam.yawDegrees) || !IsFinite(cam.zoom))
            {
                cam.hasValue = false;
                cam.focusLocalX = 0f;
                cam.focusLocalZ = 0f;
                cam.yawDegrees = 0f;
                cam.zoom = 1.0f;
                log?.AddWarning("CameraBookmarkSanitized", "Camera bookmark contained non-finite values and was reset.");
                return;
            }

            cam.focusLocalX = Mathf.Clamp(cam.focusLocalX, -_arenaHalfExtent, _arenaHalfExtent);
            cam.focusLocalZ = Mathf.Clamp(cam.focusLocalZ, -_arenaHalfExtent, _arenaHalfExtent);
            cam.zoom = Mathf.Clamp(cam.zoom <= 0f ? 1.0f : cam.zoom, 0.5f, 3.0f);
        }

        private float SanitizeCoordinate(float value, string fieldName, string ownerId, SaveDiagnosticLog log)
        {
            if (!IsFinite(value))
            {
                log?.AddWarning("InvalidCoordinateClamped", $"'{ownerId}' {fieldName} was non-finite and reset to 0.");
                return 0f;
            }

            if (value < -_arenaHalfExtent || value > _arenaHalfExtent)
            {
                float clamped = Mathf.Clamp(value, -_arenaHalfExtent, _arenaHalfExtent);
                log?.AddWarning(
                    "OutOfBoundsCoordinateClamped",
                    $"'{ownerId}' {fieldName} ({value:0.##}) clamped to {clamped:0.##}.");
                return clamped;
            }

            return value;
        }

        private static string AllocateUniqueInstanceId(HashSet<string> seen, ref int counter)
        {
            while (true)
            {
                string candidate = $"inst_{counter++:D4}_{Guid.NewGuid().ToString("N").Substring(0, 4)}";
                if (seen.Add(candidate))
                    return candidate;
            }
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
