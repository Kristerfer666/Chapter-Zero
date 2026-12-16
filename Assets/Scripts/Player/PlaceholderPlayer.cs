using UnityEngine;
using UnityEngine.InputSystem;

namespace ChapterZero
{
    // Throwaway character for testing the camera. The real controller replaces it later.
    // A/D or arrows to run, Space/W/Up to jump. Falling far respawns you at the start.
    // Pressing jump in the air queues another jump for the moment you land; holding it keeps jumping.
    [RequireComponent(typeof(CharacterController))]
    public class PlaceholderPlayer : MonoBehaviour
    {
        public float runSpeed = 4.5f;
        public float acceleration = 30f;
        public float jumpHeight = 1.2f;
        public float gravity = -25f;
        [Tooltip("Below this height you respawn at the start.")]
        public float killHeight = -15f;
        [Tooltip("Story scripts turn this off to freeze the player during a moment.")]
        public bool inputEnabled = true;

        CharacterController cc;
        SideCamera sideCamera;
        Vector3 velocity;
        Vector3 spawnPoint;
        float planeZ;
        bool jumpQueued;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            sideCamera = FindAnyObjectByType<SideCamera>();
            spawnPoint = transform.position;
            planeZ = transform.position.z;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Keyboard kb = Keyboard.current;

            float input = 0f;
            bool jump = false;
            if (!inputEnabled) jumpQueued = false;
            if (kb != null && inputEnabled)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input += 1f;
                jump = kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;
                if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                    jumpQueued = true;
            }

            velocity.x = Mathf.MoveTowards(velocity.x, input * runSpeed, acceleration * dt);

            if (cc.isGrounded && velocity.y < 0f) velocity.y = -2f;
            if (cc.isGrounded && (jump || jumpQueued))
            {
                velocity.y = Mathf.Sqrt(2f * -gravity * jumpHeight);
                jumpQueued = false;
            }
            velocity.y += gravity * dt;

            CollisionFlags hit = cc.Move(velocity * dt);
            if ((hit & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;

            // Stay on the 2.5D plane.
            Vector3 p = transform.position;
            if (Mathf.Abs(p.z - planeZ) > 0.001f)
            {
                p.z = planeZ;
                Teleport(p);
            }

            if (input != 0f) transform.rotation = Quaternion.LookRotation(new Vector3(input, 0f, 0f));

            if (transform.position.y < killHeight)
            {
                Teleport(spawnPoint);
                velocity = Vector3.zero;
                jumpQueued = false;
                if (sideCamera != null) sideCamera.Snap(); // restart = hard cut
            }
        }

        void Teleport(Vector3 position)
        {
            cc.enabled = false;
            transform.position = position;
            cc.enabled = true;
        }
    }
}
