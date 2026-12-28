using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SignalChainLabVR
{
    public class PedalActor : MonoBehaviour
    {
        public PedalId Id;
        public Transform MeshRoot;
        public Transform Treadle;
        public Renderer Led;
        public Transform[] Knobs;
        public XRGrabInteractable Grab;

        Vector3 meshBaseLocal;
        float stompUntil;
        Color ledOn;
        Color ledOff;

        public void Setup(PedalId id, Color on, Color off)
        {
            Id = id;
            ledOn = on;
            ledOff = off;
            if (MeshRoot != null) meshBaseLocal = MeshRoot.localPosition;
        }

        public void Apply(PedalRuntime runtime)
        {
            if (Led != null)
            {
                var mat = Led.material;
                Color c = runtime.active ? ledOn : ledOff;
                if (mat.HasProperty("_Color")) mat.color = c;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", runtime.active ? c * 2.4f : Color.black);
                }
            }

            float norm = Mathf.Clamp01(runtime.intensity / 100f);
            if (Knobs != null)
            {
                float angle = Mathf.Lerp(-135f, 135f, norm);
                for (int i = 0; i < Knobs.Length; i++)
                {
                    if (Knobs[i] != null) Knobs[i].localRotation = Quaternion.Euler(0f, angle, 0f);
                }
            }

            if (Id == PedalId.Wah && Treadle != null)
            {
                float tilt = Mathf.Lerp(-12f, 14f, runtime.wahPosition);
                Treadle.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            }
        }

        public void TriggerStomp()
        {
            stompUntil = Time.time + 0.16f;
        }

        void Update()
        {
            if (MeshRoot == null) return;
            if (Time.time < stompUntil)
            {
                float t = 1f - (stompUntil - Time.time) / 0.16f;
                float dip = t < 0.3f ? Mathf.Lerp(0f, -0.008f, t / 0.3f) : Mathf.Lerp(-0.008f, 0f, (t - 0.3f) / 0.7f);
                MeshRoot.localPosition = meshBaseLocal + new Vector3(0f, dip, 0f);
            }
            else
            {
                MeshRoot.localPosition = meshBaseLocal;
            }
        }
    }
}
