using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChapterZero
{
    // Story beats for Level 1 (prep room -> corridor):
    // 1. Intro dialogue (placeholder: a timer, or press Enter to skip).
    // 2. The scientist leaves through the back-right door.
    // 3. The corridor door opens. The player can't open it himself.
    // 4. He steps into the hall. That switches the camera to the hall zone (the camera's hotspot) and it
    //    starts its move. We work out how long that move takes to carry the camera through the dividing
    //    wall, and on that frame the hall goes dark and the beam through the doorway appears.
    //    The door slides shut, squeezing the beam to nothing.
    // 5. A moment of near-total darkness, then the hall's dim light stutters on (no visible lamps),
    //    together with a soft light around the player, and shows the blood.
    //
    // Runs after SideCamera (execution order 100), so LateUpdate sees this frame's camera zone and blend.
    [DefaultExecutionOrder(100)]
    public class Level1Sequence : MonoBehaviour
    {
        [Header("References")]
        public PlaceholderPlayer player;
        public SlidingDoor corridorDoor;
        public Transform scientist;
        [Tooltip("Points the scientist walks through on his way out. He disappears at the last one.")]
        public Transform[] scientistPath;
        public Light[] prepLights;
        public Renderer[] prepLightPanels;
        [Tooltip("Shadowed spot aimed through the doorway. The closing door squeezes its beam to nothing.")]
        public Light doorwayLight;
        [Tooltip("Everything that comes on at the reveal: the hall's dim fill light and the light around the player.")]
        public FlickerLight[] hallLights;
        public SideCamera sideCamera;
        [Tooltip("The camera zone of the hall. Entering it starts the camera's move.")]
        public CameraZone hallCameraZone;

        [Header("Timing")]
        [Tooltip("Stand-in for the dialogue until we have a dialogue system. Enter skips it.")]
        public float introDialogueSeconds = 4f;
        public float scientistSpeed = 1.4f;
        [Tooltip("World X of the middle of the dividing wall. The lighting changes as the camera passes it.")]
        public float wallX = 4.2f;
        [Tooltip("The door closes once the player's center is past this world X.")]
        public float closeTriggerX = 6f;
        [Tooltip("Seconds of total darkness before the lights come on.")]
        public float darkSeconds = 2f;
        [Tooltip("Stop the player from walking on while the door shuts and the lights come on.")]
        public bool freezePlayerDuringReveal = true;

        [Header("Ambient light")]
        public Color prepAmbient = new Color(0.45f, 0.47f, 0.5f);
        [Tooltip("Ambient light in the hall once its light is on.")]
        public Color hallAmbient = new Color(0.08f, 0.085f, 0.085f);

        bool dialogueDone;
        float[] prepIntensity;

        // Watching the camera.
        bool watchCamera;     // true from the door opening until it has shut
        bool allowSwitchBack; // while he can still walk back into the prep room
        bool hallLook;        // dark ambient + doorway beam
        CameraZone lastZone;
        float switchAt = -1f; // Time.time of the pending lighting switch, -1 = none
        bool switchTo;

        // The dialogue system will call this when the opening conversation ends.
        public void FinishDialogue() { dialogueDone = true; }

        IEnumerator Start()
        {
            prepIntensity = new float[prepLights.Length];
            for (int i = 0; i < prepLights.Length; i++) prepIntensity[i] = prepLights[i].intensity;
            RenderSettings.ambientLight = prepAmbient;
            if (doorwayLight != null) doorwayLight.enabled = false;

            // 1. Dialogue
            Debug.Log("[Level 1] Intro dialogue (placeholder). Press Enter to skip.");
            float t = 0f;
            while (!dialogueDone && t < introDialogueSeconds)
            {
                if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) break;
                t += Time.deltaTime;
                yield return null;
            }

            // 2. Scientist leaves
            yield return WalkScientistOut();

            // 3. Door opens. From now on LateUpdate swaps the lighting whenever the camera passes the wall,
            // both ways, so lingering in the prep room (or walking back) looks normal.
            corridorDoor.Open();
            lastZone = sideCamera != null ? sideCamera.ActiveZone : null;
            watchCamera = true;
            allowSwitchBack = true;
            while (!corridorDoor.IsFullyOpen) yield return null;

            // 4. Wait for the player to step into the corridor, then shut him in.
            while (player.transform.position.x < closeTriggerX) yield return null;
            if (freezePlayerDuringReveal) player.inputEnabled = false;
            allowSwitchBack = false;

            corridorDoor.Close();
            while (!corridorDoor.IsFullyClosed)
            {
                SetPrepLight(corridorDoor.Openness);
                yield return null;
            }
            watchCamera = false;
            SetHallLook(true);
            SetPrepLight(0f);
            foreach (Renderer r in prepLightPanels) r.enabled = false;
            // The beam stays at full strength while closing: only the door shrinks it. Off once shut.
            if (doorwayLight != null) doorwayLight.enabled = false;

            // 5. Darkness, then the hall's light (and the light around the player) stutter on together
            yield return new WaitForSeconds(darkSeconds);
            foreach (FlickerLight l in hallLights) l.TurnOn();
            yield return new WaitForSeconds(1.2f);
            RenderSettings.ambientLight = hallAmbient;

            player.inputEnabled = true;
            Debug.Log("[Level 1] Lights on. Player has control.");
        }

        void LateUpdate()
        {
            if (!watchCamera || sideCamera == null) return;

            // The camera just changed zone (he crossed the hall zone's edge, either way): it has started
            // moving. Schedule the switch for when its move takes it through the wall.
            if (sideCamera.ActiveZone != lastZone)
            {
                lastZone = sideCamera.ActiveZone;
                bool toHall = lastZone == hallCameraZone;
                if (toHall == hallLook || (!toHall && !allowSwitchBack))
                {
                    switchAt = -1f; // turned back before the camera reached the wall: nothing to change
                }
                else
                {
                    float delay = sideCamera.TimeUntilBlendCrossesX(wallX);
                    switchAt = Time.time + delay;
                    switchTo = toHall;
                    Debug.Log($"[Level 1] Camera reaches the wall in {delay:0.00} s");
                }
            }

            // Time.time >= switchAt is true on the first frame drawn with the camera at or past the wall.
            if (switchAt >= 0f && Time.time >= switchAt)
            {
                switchAt = -1f;
                SetHallLook(switchTo);
            }
        }

        // Hall look: no ambient light (the hall is pitch black) and the beam through the doorway.
        // Prep look: the room's normal ambient light, no beam.
        void SetHallLook(bool on)
        {
            hallLook = on;
            RenderSettings.ambientLight = on ? Color.black : prepAmbient;
            if (doorwayLight != null) doorwayLight.enabled = on;
        }

        IEnumerator WalkScientistOut()
        {
            if (scientist == null) yield break;
            foreach (Transform point in scientistPath)
            {
                while ((scientist.position - point.position).sqrMagnitude > 0.0004f)
                {
                    Vector3 dir = point.position - scientist.position;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.0001f) scientist.rotation = Quaternion.LookRotation(dir);
                    scientist.position = Vector3.MoveTowards(scientist.position, point.position, scientistSpeed * Time.deltaTime);
                    yield return null;
                }
            }
            scientist.gameObject.SetActive(false);
        }

        // 1 = prep room fully lit, 0 = dark. Follows the door, so the light spilling through dies as it closes.
        void SetPrepLight(float amount)
        {
            for (int i = 0; i < prepLights.Length; i++) prepLights[i].intensity = prepIntensity[i] * amount;
        }
    }
}
