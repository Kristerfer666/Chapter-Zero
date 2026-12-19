using UnityEngine;

namespace ChapterZero
{
    // A door the player can't open. Scripts call Open() / Close() when the story says so.
    // Each leaf (panel) slides by its own openOffset, so one leaf makes a single sliding door and two leaves
    // sliding apart make a double door. Anything parented to a panel (blood, signs) moves with it.
    public class SlidingDoor : MonoBehaviour
    {
        [System.Serializable]
        public class Leaf
        {
            [Tooltip("The moving part. Give it a collider so it blocks the player.")]
            public Transform panel;
            [Tooltip("How far this panel slides when fully open (local space).")]
            public Vector3 openOffset;
            [HideInInspector] public Vector3 closedPosition;
        }

        public Leaf[] leaves;
        [Tooltip("Seconds to open fully.")]
        public float openTime = 1.5f;
        [Tooltip("Seconds to close fully.")]
        public float closeTime = 4f;
        public bool startOpen;

        float openness, goal;

        // 0 = closed, 1 = open.
        public float Openness => openness;
        public bool IsFullyOpen => openness >= 1f;
        public bool IsFullyClosed => openness <= 0f;

        void Awake()
        {
            foreach (Leaf leaf in leaves) leaf.closedPosition = leaf.panel.localPosition;
            openness = goal = startOpen ? 1f : 0f;
            Apply();
        }

        public void Open() { goal = 1f; }
        public void Close() { goal = 0f; }

        void Update()
        {
            if (openness == goal) return;
            float time = goal > openness ? openTime : closeTime;
            openness = Mathf.MoveTowards(openness, goal, Time.deltaTime / Mathf.Max(0.01f, time));
            Apply();
        }

        void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, openness);
            foreach (Leaf leaf in leaves)
                leaf.panel.localPosition = leaf.closedPosition + leaf.openOffset * eased;
        }
    }
}
