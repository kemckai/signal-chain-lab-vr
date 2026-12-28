using UnityEngine;

namespace SignalChainLabVR
{
    /// <summary>
    /// Real-time guitar chain: wah (swept band-pass), Fuzz War-style hard clip, and delay.
    /// Processes in the current slot order so reordering audibly changes the tone.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class GuitarChainDsp : MonoBehaviour
    {
        const int DelayBufferSize = 96000;

        ChainSnapshot snapshot;
        readonly object gate = new object();
        public float InputGain = 1f;

        float sampleRate = 48000f;
        float wahLow;
        float wahBand;
        float wahLowR;
        float wahBandR;
        float fuzzLp;
        float fuzzLpR;
        readonly float[] delayL = new float[DelayBufferSize];
        readonly float[] delayR = new float[DelayBufferSize];
        int delayWrite;
        float delaySmoothTime = 0.28f;

        public void Apply(ChainSnapshot snap)
        {
            lock (gate)
            {
                snapshot = snap;
            }
        }

        void Awake()
        {
            sampleRate = AudioSettings.outputSampleRate;
            if (sampleRate < 8000f) sampleRate = 48000f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            ChainSnapshot snap;
            lock (gate)
            {
                snap = snapshot;
            }
            if (snap == null || channels < 1)
            {
                return;
            }

            int frames = data.Length / channels;
            for (int i = 0; i < frames; i++)
            {
                float gain = InputGain;
                float l = data[i * channels] * gain;
                float r = (channels > 1 ? data[i * channels + 1] : l) * gain;

                for (int s = 0; s < snap.order.Length; s++)
                {
                    var id = snap.order[s];
                    var pedal = snap.Get(id);
                    if (pedal == null || !pedal.active)
                    {
                        continue;
                    }

                    float inten = Mathf.Clamp01(pedal.intensity / 100f);
                    if (id == PedalId.Wah)
                    {
                        ProcessWah(ref l, ref r, pedal.wahPosition, inten);
                    }
                    else if (id == PedalId.FuzzWar)
                    {
                        ProcessFuzz(ref l, ref r, inten);
                    }
                    else
                    {
                        ProcessDelay(ref l, ref r, pedal, inten);
                    }
                }

                data[i * channels] = Mathf.Clamp(l, -1f, 1f);
                if (channels > 1)
                {
                    data[i * channels + 1] = Mathf.Clamp(r, -1f, 1f);
                }
            }
        }

        void ProcessWah(ref float l, ref float r, float position, float intensity)
        {
            float freq = Mathf.Lerp(380f, 2200f, Mathf.Clamp01(position));
            float f = 2f * Mathf.Sin(Mathf.PI * freq / sampleRate);
            float q = Mathf.Lerp(0.55f, 0.12f, intensity);

            wahLow += f * wahBand;
            float high = l - wahLow - q * wahBand;
            wahBand += f * high;
            float wetL = wahBand * Mathf.Lerp(1.4f, 2.6f, intensity);

            wahLowR += f * wahBandR;
            float highR = r - wahLowR - q * wahBandR;
            wahBandR += f * highR;
            float wetR = wahBandR * Mathf.Lerp(1.4f, 2.6f, intensity);

            l = Mathf.Lerp(l, wetL, 0.35f + 0.65f * intensity);
            r = Mathf.Lerp(r, wetR, 0.35f + 0.65f * intensity);
        }

        void ProcessFuzz(ref float l, ref float r, float intensity)
        {
            float gain = Mathf.Lerp(2.5f, 28f, intensity);
            l = Distort(l, gain);
            r = Distort(r, gain);
            fuzzLp += 0.18f * (l - fuzzLp);
            fuzzLpR += 0.18f * (r - fuzzLpR);
            l = Mathf.Lerp(l, fuzzLp, 0.25f);
            r = Mathf.Lerp(r, fuzzLpR, 0.25f);
        }

        static float Distort(float x, float gain)
        {
            float driven = x * gain;
            float clipped = Mathf.Clamp(driven, -0.72f, 0.72f);
            return (float)System.Math.Tanh(clipped * 1.35f) * 0.85f;
        }

        void ProcessDelay(ref float l, ref float r, PedalRuntime pedal, float intensity)
        {
            delaySmoothTime = Mathf.Lerp(delaySmoothTime, pedal.delayTime, 0.002f);
            int delaySamples = Mathf.Clamp(Mathf.RoundToInt(delaySmoothTime * sampleRate), 32, DelayBufferSize - 2);
            int read = delayWrite - delaySamples;
            if (read < 0) read += DelayBufferSize;

            float delayedL = delayL[read];
            float delayedR = delayR[read];
            float mix = pedal.delayMix * (0.25f + 0.75f * intensity);
            float feedback = pedal.delayFeedback * (0.35f + 0.65f * intensity);

            delayL[delayWrite] = l + delayedL * feedback;
            delayR[delayWrite] = r + delayedR * feedback;
            delayWrite++;
            if (delayWrite >= DelayBufferSize) delayWrite = 0;

            l = l * (1f - mix) + delayedL * mix;
            r = r * (1f - mix) + delayedR * mix;
        }
    }
}
