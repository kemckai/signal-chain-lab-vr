using UnityEngine;

namespace SignalChainLabVR
{
    public class CableView : MonoBehaviour
    {
        public Transform guitarJack;
        public Transform ampJack;
        public PedalActor[] pedals;
        LineRenderer[] lines;
        ChainSnapshot snapshot;
        float pulse;

        static readonly Color Dry = new Color(0.75f, 0.88f, 1f);
        static readonly Color Bypass = new Color(0.25f, 0.28f, 0.34f);
        static readonly Color Amp = new Color(1f, 0.82f, 0.32f);
        static readonly Color Wah = new Color(0.15f, 0.92f, 1f);
        static readonly Color Fuzz = new Color(1f, 0.18f, 0.42f);
        static readonly Color Delay = new Color(0.22f, 1f, 0.52f);

        public void Build()
        {
            lines = new LineRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Cable_" + i);
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 12;
                lr.widthMultiplier = 0.012f;
                lr.material = MaterialUtil.Emissive(Dry, 1.4f);
                lr.useWorldSpace = true;
                lr.numCapVertices = 4;
                lines[i] = lr;
            }
        }

        public void Apply(ChainSnapshot snap)
        {
            snapshot = snap;
        }

        void LateUpdate()
        {
            if (lines == null || snapshot == null || guitarJack == null || ampJack == null) return;
            pulse += Time.deltaTime * (snapshot.playing ? 1.6f : 0.3f);

            var p0 = Find(snapshot.order[0]);
            var p1 = Find(snapshot.order[1]);
            var p2 = Find(snapshot.order[2]);
            Draw(0, guitarJack.position, Jack(p0, true), Dry);
            Draw(1, Jack(p0, false), Jack(p1, true), SegmentColor(0));
            Draw(2, Jack(p1, false), Jack(p2, true), SegmentColor(1));
            Draw(3, Jack(p2, false), ampJack.position, SegmentColor(2));
        }

        Color SegmentColor(int pedalIndex)
        {
            var id = snapshot.order[pedalIndex];
            var pedal = snapshot.Get(id);
            if (pedal != null && pedal.active)
            {
                if (id == PedalId.Wah) return Wah;
                if (id == PedalId.FuzzWar) return Fuzz;
                return Delay;
            }
            return pedalIndex == 2 ? Amp : Bypass;
        }

        void Draw(int index, Vector3 a, Vector3 b, Color color)
        {
            var lr = lines[index];
            lr.startColor = color;
            lr.endColor = color;
            if (lr.material != null)
            {
                if (lr.material.HasProperty("_Color")) lr.material.color = color;
                if (lr.material.HasProperty("_EmissionColor")) lr.material.SetColor("_EmissionColor", color * 1.6f);
            }

            Vector3 mid = (a + b) * 0.5f + Vector3.up * 0.04f;
            for (int i = 0; i < lr.positionCount; i++)
            {
                float t = i / (float)(lr.positionCount - 1);
                Vector3 p = Vector3.Lerp(Vector3.Lerp(a, mid, t), Vector3.Lerp(mid, b, t), t);
                float wave = snapshot.playing ? 0.006f * Mathf.Sin((t + pulse) * Mathf.PI * 6f) : 0f;
                p.y += wave;
                lr.SetPosition(i, p);
            }
        }

        PedalActor Find(PedalId id)
        {
            for (int i = 0; i < pedals.Length; i++)
            {
                if (pedals[i] != null && pedals[i].Id == id) return pedals[i];
            }
            return pedals[0];
        }

        static Vector3 Jack(PedalActor pedal, bool inputRight)
        {
            if (pedal == null) return Vector3.zero;
            float x = inputRight ? 0.06f : -0.06f;
            return pedal.transform.TransformPoint(new Vector3(x, 0.025f, 0.01f));
        }
    }
}
