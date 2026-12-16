using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChapterZero
{
    // Story beats for Level 1 (prep room -> corridor):
    // 1. Intro dialogue (placeholder: a timer, or press Enter to skip).
    // 2. The scientist leaves through the back-right door.
    // 3. The corridor door opens. The player can't open it himself.
    // 4. Once he's in the corridor, the door slides shut and the prep room's light dies with it.
    // 5. A moment of darkness, then the old lights stutter on and show the blood.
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
        public FlickerLight[] corridorLights;

        [Header("Timing")]
        [Tooltip("Stand-in for the dialogue until we have a dialogue system. Enter skips it.")]
        public float introDialogueSeconds = 4f;
        public float scientistSpeed = 1.4f;
        [Tooltip("The door closes once the player's center is past this world X.")]
        public float closeTriggerX = 6f;
        [Tooltip("Seconds of total darkness before the lights come on.")]
        public float darkSeconds = 2f;
        [Tooltip("Stop the player from walking on while the door shuts and the lights come on.")]
        public bool freezePlayerDuringReveal = true;

        [Header("Ambient light")]
        public Color prepAmbient = new Color(0.45f, 0.47f, 0.5f);
        public Color corridorAmbient = new Color(0.03f, 0.03f, 0.035f);

        bool dialogueDone;
        float[] prepIntensity;

        // The dialogue system will call this when the opening conversation ends.
        public void FinishDialogue() { dialogueDone = true; }

        IEnumerator Start()
        {
            prepIntensity = new float[prepLights.Length];
            for (int i = 0; i < prepLights.Length; i++) prepIntensity[i] = prepLights[i].intensity;
            RenderSettings.ambientLight = prepAmbient;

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

            // 3. Door opens
            corridorDoor.Open();
            while (!corridorDoor.IsFullyOpen) yield return null;

            // 4. Wait for the player to step into the corridor, then shut him in
            while (player.transform.position.x < closeTriggerX) yield return null;
            if (freezePlayerDuringReveal) player.inputEnabled = false;

            corridorDoor.Close();
            while (!corridorDoor.IsFullyClosed)
            {
                SetPrepLight(corridorDoor.Openness);
                yield return null;
            }
            SetPrepLight(0f);
            foreach (Renderer r in prepLightPanels) r.enabled = false;

            // 5. Darkness, then the lights stutter on
            yield return new WaitForSeconds(darkSeconds);
            foreach (FlickerLight l in corridorLights) l.TurnOn();
            yield return new WaitForSeconds(1.2f);
            RenderSettings.ambientLight = corridorAmbient;

            player.inputEnabled = true;
            Debug.Log("[Level 1] Lights on. Player has control.");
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

        // 1 = prep room fully lit, 0 = dark. Follows the door, so the light dies as it closes.
        void SetPrepLight(float amount)
        {
            for (int i = 0; i < prepLights.Length; i++) prepLights[i].intensity = prepIntensity[i] * amount;
            RenderSettings.ambientLight = Color.Lerp(Color.black, prepAmbient, amount);
        }
    }
}
