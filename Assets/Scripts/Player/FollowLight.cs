using UnityEngine;

namespace ChapterZero
{
    // Keeps a light above the character and toward the camera, aimed at him.
    // It doesn't turn with the character, so turning around never swings it behind him or into a wall,
    // and it stays far enough away that walls next to him get a soft wash instead of a hot spot.
    public class FollowLight : MonoBehaviour
    {
        [Tooltip("Usually the character's Camera Target (his center).")]
        public Transform target;
        [Tooltip("World offset from the target: up, and toward the camera (negative Z).")]
        public Vector3 offset = new Vector3(0f, 3f, -2.5f);

        void LateUpdate()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(target.position - transform.position);
        }
    }
}
