using UnityEngine;

namespace ChapterZero
{
    // A door the player can't open. Scripts call Open() / Close() when the story says so.
    // The "Panel" child slides by openOffset; anything parented to the panel (blood, signs) moves with it.
    public class SlidingDoor : MonoBehaviour
    {
        [Tooltip("The moving part. Give it a collider so it blocks the player.")]
        public Transform panel;
        [Tooltip("How far the panel slides when fully open (local space).")]
        public Vector3 openOffset = new Vector3(0f, 0f, 2.2f);
        [Tooltip("Seconds to open or close fully.")]
        public float moveTime = 1.5f;
        public bool startOpen;

        Vector3 closedPosition;
        float openness, goal;

        // 0 = closed, 1 = open.
        public float Openness => openness;
        public bool IsFullyOpen => openness >= 1f;
        public bool IsFullyClosed => openness <= 0f;

        void Awake()
        {
            closedPosition = panel.localPosition;
            openness = goal = startOpen ? 1f : 0f;
            Apply();
        }

        public void Open() { goal = 1f; }
        public void Close() { goal = 0f; }

        void Update()
        {
            if (openness == goal) return;
            openness = Mathf.MoveTowards(openness, goal, Time.deltaTime / Mathf.Max(0.01f, moveTime));
            Apply();
        }

        void Apply()
        {
            panel.localPosition = closedPosition + openOffset * Mathf.SmoothStep(0f, 1f, openness);
        }
    }
}
