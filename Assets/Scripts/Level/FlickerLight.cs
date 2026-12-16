using System.Collections;
using UnityEngine;

namespace ChapterZero
{
    // An old fluorescent light: off until TurnOn(), then it stutters on.
    // Photosensitivity: the pattern stays under 3 flashes per second, and every light in a room
    // should use the same timing (call TurnOn on all of them together) so flashes don't stack up.
    public class FlickerLight : MonoBehaviour
    {
        public Light lamp;
        [Tooltip("The glowing tube mesh, switched on and off with the light.")]
        public Renderer tube;
        public bool startOn;
        [Tooltip("After coming on, it briefly dips now and then. Use on one or two lights at most.")]
        public bool faulty;

        float onIntensity;

        void Awake()
        {
            onIntensity = lamp.intensity;
            Set(startOn, 1f);
        }

        public void TurnOn()
        {
            StopAllCoroutines();
            StartCoroutine(FlickerOn());
        }

        public void TurnOff()
        {
            StopAllCoroutines();
            Set(false, 1f);
        }

        IEnumerator FlickerOn()
        {
            // Two weak blips, then on for good: about 2 flashes per second.
            Set(true, 0.5f);
            yield return new WaitForSeconds(0.1f);
            Set(false, 1f);
            yield return new WaitForSeconds(0.45f);
            Set(true, 0.8f);
            yield return new WaitForSeconds(0.12f);
            Set(false, 1f);
            yield return new WaitForSeconds(0.5f);
            Set(true, 1f);

            if (faulty) StartCoroutine(Faulty());
        }

        IEnumerator Faulty()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(3f, 7f));
                Set(true, 0.3f);
                yield return new WaitForSeconds(0.12f);
                Set(true, 1f);
            }
        }

        void Set(bool on, float level)
        {
            lamp.enabled = on;
            lamp.intensity = onIntensity * level;
            if (tube != null) tube.enabled = on;
        }
    }
}
