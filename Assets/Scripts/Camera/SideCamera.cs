using UnityEngine;

namespace ChapterZero
{
    // Inside-style side camera.
    // It sits on the character's right side (looking along +Z), a bit above him, tilted slightly down.
    // The player can't control it. It follows smoothly, and hands over to CameraZones placed in the level.
    // Runs in edit mode too, so the Game view shows the real framing while you tweak values.
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class SideCamera : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("What the camera follows. Use a point at the character's chest/center.")]
        public Transform target;

        [Header("Framing")]
        [Tooltip("How far above the character's center the camera sits (m).")]
        public float height = 2.5f;
        [Tooltip("How far back from the character the camera sits (m).")]
        public float distance = 11f;
        [Tooltip("Downward tilt in degrees.")]
        public float tilt = 13f;
        [Tooltip("Vertical field of view in degrees. Narrow = flatter, calmer, more cinematic.")]
        public float fieldOfView = 37f;

        [Header("Horizontal follow")]
        [Tooltip("Seconds the camera takes to catch up sideways. Higher = lazier.")]
        public float followTime = 0.3f;
        [Tooltip("How far ahead (m) the camera leads in the walking direction.")]
        public float lookAhead = 1.5f;
        [Tooltip("Seconds the lead takes to swing over when he turns around.")]
        public float lookAheadTime = 0.8f;

        [Header("Vertical follow (lazy)")]
        [Tooltip("He can rise this far above the camera's focus before it follows. Keeps jumps from moving the camera.")]
        public float deadZoneUp = 1.6f;
        [Tooltip("He can drop this far below the focus before it follows.")]
        public float deadZoneDown = 0.3f;
        [Tooltip("Seconds the camera takes to settle on a new floor height.")]
        public float verticalFollowTime = 0.25f;
        [Tooltip("While falling, the camera aims this many seconds ahead of the fall.")]
        public float fallLookAhead = 0.15f;
        [Tooltip("He can never get further than this below the camera's focus (m), so falls stay on screen.")]
        public float maxBelow = 1.5f;

        [Header("Zones")]
        [Tooltip("Blend time when leaving a zone that doesn't set its own.")]
        public float defaultBlendTime = 1.5f;

        struct Pose
        {
            public Vector3 position;
            public Quaternion rotation;
            public float fov;

            public static Pose Lerp(Pose a, Pose b, float t)
            {
                return new Pose
                {
                    position = Vector3.Lerp(a.position, b.position, t),
                    rotation = Quaternion.Slerp(a.rotation, b.rotation, t),
                    fov = Mathf.Lerp(a.fov, b.fov, t),
                };
            }
        }

        Camera cam;

        // Follow state
        float focusX, focusXVel;
        float focusY, focusYVel, focusGoalY;
        float lead, leadVel, leadGoal;
        float lastTargetX, lastTargetY, settledTime;
        float groundY; // height he last stood at

        // Zone / blend state
        CameraZone activeZone;
        Pose blendFrom, lastOutput;
        float blendT = 1f, blendDuration = 1f;

        public CameraZone ActiveZone => activeZone;

        // Seconds until the current zone blend carries the camera across world X = x.
        // 0 if no blend is running, or the camera has already passed it (or never will).
        // The blend eases with SmoothStep, so this solves SmoothStep(t) = how far along x is, for t.
        public float TimeUntilBlendCrossesX(float x)
        {
            if (blendT >= 1f) return 0f;
            float from = blendFrom.position.x;
            float to = DesiredPose().position.x;
            if (Mathf.Abs(to - from) < 0.001f) return 0f;
            float fraction = Mathf.Clamp01((x - from) / (to - from));
            float t = 0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * fraction) / 3f); // inverse of SmoothStep
            return Mathf.Max(0f, (t - blendT) * blendDuration);
        }

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            Snap();
        }

        void LateUpdate()
        {
            if (target == null) return;

            if (!Application.isPlaying)
            {
                // Edit mode: always show the settled framing for where the character stands.
                Snap();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateFollow(dt);
            UpdateZone();

            Pose desired = DesiredPose();
            Pose output = desired;
            if (blendT < 1f)
            {
                blendT = Mathf.Min(1f, blendT + dt / Mathf.Max(0.01f, blendDuration));
                output = Pose.Lerp(blendFrom, desired, Mathf.SmoothStep(0f, 1f, blendT));
            }
            Apply(output);
        }

        // Jump straight to the right framing, no smoothing or blend.
        // Call this after a teleport, a restart, or anything that should be a hard cut.
        public void Snap()
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (target == null) return;

            Vector3 p = target.position;
            focusX = p.x; focusXVel = 0f;
            focusY = focusGoalY = p.y; focusYVel = 0f;
            lead = leadGoal = 0f; leadVel = 0f;
            lastTargetX = p.x; lastTargetY = p.y; settledTime = 0f;
            groundY = p.y;

            activeZone = FindZone();
            focusX = ClampFocus(focusX);
            blendT = 1f;
            Apply(DesiredPose());
        }

        void UpdateFollow(float dt)
        {
            Vector3 p = target.position;
            float vx = (p.x - lastTargetX) / dt;
            float vy = (p.y - lastTargetY) / dt;
            lastTargetX = p.x;
            lastTargetY = p.y;

            // Lead in the walking direction. Standing still keeps the last lead, so the camera doesn't drift back.
            if (Mathf.Abs(vx) > 0.5f) leadGoal = Mathf.Sign(vx) * lookAhead;
            lead = Mathf.SmoothDamp(lead, leadGoal, ref leadVel, lookAheadTime);
            // The goal is clamped to the zone's edges BEFORE smoothing, so the camera eases to a stop
            // at a wall and eases back into motion when he walks away, instead of starting/stopping dead.
            focusX = Mathf.SmoothDamp(focusX, ClampFocus(p.x + lead), ref focusXVel, followTime);

            // Vertical: once he has stood at a height for a moment (landed on a floor), re-center on it.
            // In the air, only follow if he leaves the dead zone (big drops, tall climbs).
            if (Mathf.Abs(vy) < 0.1f) settledTime += dt; else settledTime = 0f;

            if (settledTime > 0.15f) focusGoalY = groundY = p.y;
            else if (p.y > focusGoalY + deadZoneUp) focusGoalY = p.y - deadZoneUp;
            else if (p.y < focusGoalY - deadZoneDown) focusGoalY = p.y + deadZoneDown;

            // Falling below where he last stood (not just coming down from a jump):
            // aim below him so the camera leads the fall instead of trailing it.
            if (vy < -3f && p.y < groundY - 0.5f) focusGoalY = Mathf.Min(focusGoalY, p.y + vy * fallLookAhead);

            focusY = Mathf.SmoothDamp(focusY, focusGoalY, ref focusYVel, verticalFollowTime);

            // Hard limit: never let him drop out of the bottom of the frame.
            if (focusY > p.y + maxBelow)
            {
                focusY = p.y + maxBelow;
                focusYVel = Mathf.Min(focusYVel, vy);
            }
        }

        void UpdateZone()
        {
            CameraZone zone = FindZone();
            if (zone == activeZone) return;

            // Blend from wherever the camera is right now, so switching mid-blend stays smooth.
            blendFrom = lastOutput;
            blendDuration = zone != null ? zone.blendTime
                          : activeZone != null ? activeZone.blendTime
                          : defaultBlendTime;
            blendT = 0f;
            activeZone = zone;
        }

        CameraZone FindZone()
        {
            if (target == null) return null;
            Vector3 p = target.position;
            CameraZone best = null;
            foreach (CameraZone z in CameraZone.All)
            {
                if (z.shot == null || !z.Contains(p)) continue;
                if (best == null || z.priority > best.priority) best = z;
            }
            return best;
        }

        Pose DesiredPose()
        {
            Pose follow = new Pose
            {
                position = new Vector3(focusX, focusY + height, target.position.z - distance),
                rotation = Quaternion.Euler(tilt, 0f, 0f),
                fov = fieldOfView,
            };

            if (activeZone == null) return follow;

            Transform shot = activeZone.shot;
            Pose zonePose;
            switch (activeZone.mode)
            {
                case CameraZone.Mode.LockHeight:
                    // Keep following sideways, but height, depth and angle come from the zone's shot.
                    zonePose = new Pose
                    {
                        position = new Vector3(focusX, shot.position.y, shot.position.z),
                        rotation = shot.rotation,
                        fov = activeZone.fieldOfView,
                    };
                    break;
                default: // FixedShot, optionally drifting a little with the character
                    zonePose = new Pose
                    {
                        position = shot.position + Vector3.right * ((focusX - shot.position.x) * activeZone.horizontalFollow),
                        rotation = shot.rotation,
                        fov = activeZone.fieldOfView,
                    };
                    break;
            }

            zonePose.position.x = ClampToZoneEdges(zonePose.position.x, zonePose.position.z, zonePose.fov);
            return zonePose;
        }

        // Keeps the zone's left/right edges at the edges of the screen (measured at the character's depth),
        // so the camera never shows what's past them, e.g. the room you just left.
        // Follow focus limits for Lock Height zones (there the camera's X is the focus X).
        float ClampFocus(float x)
        {
            if (activeZone == null || activeZone.mode != CameraZone.Mode.LockHeight || activeZone.shot == null) return x;
            return ClampToZoneEdges(x, activeZone.shot.position.z, activeZone.fieldOfView);
        }

        float ClampToZoneEdges(float x, float cameraZ, float fov)
        {
            if (!activeZone.clampLeft && !activeZone.clampRight) return x;

            float depth = Mathf.Abs(target.position.z - cameraZ);
            float aspect = cam != null ? cam.aspect : 16f / 9f;
            float halfWidth = depth * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspect;

            float min = activeZone.clampLeft ? activeZone.leftEdgeX + halfWidth : float.NegativeInfinity;
            float max = activeZone.clampRight ? activeZone.rightEdgeX - halfWidth : float.PositiveInfinity;
            if (min > max) return (activeZone.leftEdgeX + activeZone.rightEdgeX) * 0.5f; // space narrower than the view
            return Mathf.Clamp(x, min, max);
        }

        void Apply(Pose pose)
        {
            lastOutput = pose;
            // Only write when something changed, so edit mode doesn't keep dirtying the scene.
            if ((transform.position - pose.position).sqrMagnitude > 1e-8f) transform.position = pose.position;
            if (Quaternion.Angle(transform.rotation, pose.rotation) > 0.001f) transform.rotation = pose.rotation;
            if (cam != null && Mathf.Abs(cam.fieldOfView - pose.fov) > 0.001f) cam.fieldOfView = pose.fov;
        }
    }
}
