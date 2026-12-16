using System.Collections.Generic;
using UnityEngine;

namespace ChapterZero
{
    // An invisible box in the level. While the character is inside it, the SideCamera
    // eases over to this zone's shot instead of its normal follow.
    // Move the child "Camera Shot" in the Scene view to set the framing; the gizmo shows what it sees.
    // Keep this object's scale at 1 and use Size instead.
    [ExecuteAlways]
    public class CameraZone : MonoBehaviour
    {
        public enum Mode
        {
            [Tooltip("Still follows left/right, but height, depth and angle come from the shot.")]
            LockHeight,
            [Tooltip("The camera stops at the shot; the character walks through the frame.")]
            FixedShot,
        }

        public Mode mode = Mode.FixedShot;
        [Tooltip("Size of the box (m). The character's center must be inside it.")]
        public Vector3 size = new Vector3(10f, 6f, 6f);
        [Tooltip("Where the camera goes. Created automatically as a child.")]
        public Transform shot;
        [Tooltip("Fixed Shot only: how much the camera drifts sideways with the character. 0 = locked, 1 = follows fully.")]
        [Range(0f, 1f)] public float horizontalFollow;
        [Header("Screen edges (at the character's depth)")]
        [Tooltip("Never show anything left of Left Edge X: the camera stops sliding left once that X reaches the screen edge.")]
        public bool clampLeft;
        public float leftEdgeX;
        [Tooltip("Never show anything right of Right Edge X.")]
        public bool clampRight;
        public float rightEdgeX;

        [Header("Lens")]
        [Tooltip("Field of view while in this zone.")]
        public float fieldOfView = 37f;
        [Tooltip("Seconds to ease into this zone (and back out of it).")]
        public float blendTime = 1.5f;
        [Tooltip("When zones overlap, the higher number wins.")]
        public int priority;

        public static readonly List<CameraZone> All = new List<CameraZone>();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        // Runs when the component is first added in the editor: make a shot to drag around.
        void Reset()
        {
            if (shot != null) return;
            var go = new GameObject("Camera Shot");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.5f, -11f);
            go.transform.localRotation = Quaternion.Euler(13f, 0f, 0f);
            shot = go.transform;
        }

        void OnDrawGizmos()
        {
            Color c = mode == Mode.FixedShot ? new Color(1f, 0.6f, 0.1f) : new Color(0.2f, 0.8f, 1f);

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(c.r, c.g, c.b, 0.06f);
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.color = c;
            Gizmos.DrawWireCube(Vector3.zero, size);

            Gizmos.matrix = Matrix4x4.identity;
            Vector3 half = size * 0.5f;
            if (clampLeft) Gizmos.DrawLine(new Vector3(leftEdgeX, transform.position.y - half.y, 0f), new Vector3(leftEdgeX, transform.position.y + half.y, 0f));
            if (clampRight) Gizmos.DrawLine(new Vector3(rightEdgeX, transform.position.y - half.y, 0f), new Vector3(rightEdgeX, transform.position.y + half.y, 0f));

            if (shot == null) return;
            Gizmos.DrawLine(transform.position, shot.position);
            Gizmos.matrix = Matrix4x4.TRS(shot.position, shot.rotation, Vector3.one);
            Gizmos.DrawFrustum(Vector3.zero, fieldOfView, 14f, 0.3f, 16f / 9f);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
