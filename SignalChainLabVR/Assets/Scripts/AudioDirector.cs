using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace SignalChainLabVR
{
    /// <summary>
    /// Plays either the built-in guitar loop or a live instrument plugged into the
    /// Windows PC sound card / audio interface. Unity exposes those inputs through
    /// Microphone.devices (USB interfaces, line-in, Hi-Z instrument jacks).
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public AudioSource guitarSource;
        public AudioSource sfxSource;
        public GuitarChainDsp dsp;

        AudioClip loopClip;
        AudioClip micClip;
        AudioClip stompClip;
        AudioClip reorderClip;
        AudioClip clickClip;
        string micDevice;
        bool live;
        bool playing;
        float inputGain = 1.6f;
        readonly List<string> devices = new List<string>();

        public bool IsPlaying => playing;
        public bool IsLive => live;
        public float InputGain => inputGain;
        public string MicDeviceName => string.IsNullOrEmpty(micDevice) ? "(none)" : micDevice;
        public bool HasMicrophone => devices.Count > 0;
        public IReadOnlyList<string> Devices => devices;

        public void Bind(AudioSource guitar, AudioSource sfx, GuitarChainDsp chain)
        {
            guitarSource = guitar;
            sfxSource = sfx;
            dsp = chain;
            if (dsp != null) dsp.InputGain = inputGain;
        }

        public IEnumerator LoadAssets()
        {
            PreferLowLatency();
            RefreshDevices();

            stompClip = LoadWav("StompClick");
            reorderClip = LoadWav("PedalReorder");
            clickClip = LoadWav("ButtonClick");

            string loopPath = Path.Combine(Application.streamingAssetsPath, "Audio", "GuitarLoop.mp3");
            string uri = loopPath.Contains("://") ? loopPath : "file://" + loopPath;

            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    loopClip = DownloadHandlerAudioClip.GetContent(req);
                    loopClip.name = "GuitarLoop";
                }
                else
                {
                    Debug.LogWarning("Signal Chain Lab VR: guitar loop failed to load (" + req.error + "). Using a generated riff.");
                    loopClip = BuildFallbackLoop();
                }
            }
        }

        public void RefreshDevices()
        {
            devices.Clear();
            var found = Microphone.devices;
            if (found != null)
            {
                for (int i = 0; i < found.Length; i++)
                {
                    if (!string.IsNullOrEmpty(found[i])) devices.Add(found[i]);
                }
            }

            if (devices.Count == 0)
            {
                micDevice = null;
                return;
            }

            if (string.IsNullOrEmpty(micDevice) || !devices.Contains(micDevice))
            {
                micDevice = PickPreferredDevice(devices);
            }
        }

        public void CycleInputDevice()
        {
            RefreshDevices();
            if (devices.Count == 0) return;
            int index = devices.IndexOf(micDevice);
            index = (index + 1) % devices.Count;
            micDevice = devices[index];
            if (live && playing) StartGuitar();
        }

        public void SetInputDevice(string device)
        {
            if (string.IsNullOrEmpty(device)) return;
            micDevice = device;
            if (live && playing) StartGuitar();
        }

        public void NudgeInputGain(float delta)
        {
            inputGain = Mathf.Clamp(inputGain + delta, 0.2f, 8f);
            if (dsp != null) dsp.InputGain = live ? inputGain : 1f;
        }

        public void Apply(ChainSnapshot snap)
        {
            if (dsp != null)
            {
                dsp.InputGain = live ? inputGain : 1f;
                dsp.Apply(snap);
            }
        }

        public void SetPlaying(bool on)
        {
            playing = on;
            if (guitarSource == null) return;
            if (on) StartGuitar();
            else StopGuitar();
        }

        public void SetLive(bool on)
        {
            if (on)
            {
                RefreshDevices();
                if (!HasMicrophone)
                {
                    Debug.LogWarning("Signal Chain Lab VR: no recording device found. Plug the instrument into the sound card and check Windows input devices.");
                    live = false;
                    return;
                }
            }

            live = on;
            if (dsp != null) dsp.InputGain = live ? inputGain : 1f;
            if (playing) StartGuitar();
            else if (!live) StopMic();
        }

        public void PlayStomp() => PlaySfx(stompClip, 0.9f);
        public void PlayReorder() => PlaySfx(reorderClip, 0.8f);
        public void PlayClick() => PlaySfx(clickClip, 0.7f);

        void StartGuitar()
        {
            if (guitarSource == null) return;
            guitarSource.Stop();
            StopMic();

            if (live && HasMicrophone)
            {
                int minFreq;
                int maxFreq;
                Microphone.GetDeviceCaps(micDevice, out minFreq, out maxFreq);
                int rate = 48000;
                if (maxFreq > 0) rate = Mathf.Clamp(rate, minFreq > 0 ? minFreq : rate, maxFreq);
                if (rate <= 0) rate = 44100;

                micClip = Microphone.Start(micDevice, true, 1, rate);
                guitarSource.clip = micClip;
                guitarSource.loop = true;
                guitarSource.spatialBlend = 0f;
                StartCoroutine(WaitForMicThenPlay());
            }
            else
            {
                guitarSource.clip = loopClip != null ? loopClip : BuildFallbackLoop();
                guitarSource.loop = true;
                guitarSource.spatialBlend = 0f;
                guitarSource.Play();
            }
        }

        void StopGuitar()
        {
            if (guitarSource != null) guitarSource.Pause();
            StopMic();
        }

        void StopMic()
        {
            if (!string.IsNullOrEmpty(micDevice) && Microphone.IsRecording(micDevice))
            {
                Microphone.End(micDevice);
            }
        }

        IEnumerator WaitForMicThenPlay()
        {
            int safety = 0;
            while (!string.IsNullOrEmpty(micDevice) && Microphone.GetPosition(micDevice) <= 0 && safety < 180)
            {
                safety++;
                yield return null;
            }
            if (guitarSource != null && playing && live)
            {
                guitarSource.Play();
            }
        }

        void PlaySfx(AudioClip clip, float volume)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, volume);
        }

        static AudioClip LoadWav(string name)
        {
            return Resources.Load<AudioClip>("Audio/" + name);
        }

        static void PreferLowLatency()
        {
            var config = AudioSettings.GetConfiguration();
            if (config.dspBufferSize > 256)
            {
                config.dspBufferSize = 256;
                AudioSettings.Reset(config);
            }
        }

        static string PickPreferredDevice(List<string> list)
        {
            int best = 0;
            int bestScore = int.MinValue;
            for (int i = 0; i < list.Count; i++)
            {
                int score = ScoreDevice(list[i]);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return list[best];
        }

        static int ScoreDevice(string name)
        {
            string n = name.ToLowerInvariant();
            int score = 0;
            if (ContainsAny(n, "focusrite", "scarlett", "clarett", "behringer", "umc", "steinberg", "ur22", "ur12", "motu", "presonus", "audiobox", "audient", "ssl", "native instruments", "kompletei", "komplete", "apollo", "volt", "ssl2", "ssl 2", "yamaha", "steinberg"))
                score += 80;
            if (ContainsAny(n, "line in", "line-in", "linein", "instrument", "hi-z", "hiz", "guitar", "input 1", "input1", "analog"))
                score += 50;
            if (ContainsAny(n, "usb audio", "usb pnp", "codec"))
                score += 20;
            if (ContainsAny(n, "vive", "headset", "hmd"))
                score -= 40;
            if (ContainsAny(n, "webcam", "camera"))
                score -= 20;
            if (ContainsAny(n, "stereo mix", "what u hear", "wave out", "loopback"))
                score -= 100;
            return score;
        }

        static bool ContainsAny(string haystack, params string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                if (haystack.Contains(needles[i])) return true;
            }
            return false;
        }

        static AudioClip BuildFallbackLoop()
        {
            const int rate = 44100;
            const float seconds = 8f;
            int samples = Mathf.RoundToInt(rate * seconds);
            var clip = AudioClip.Create("FallbackRiff", samples, 1, rate, false);
            var data = new float[samples];
            float[] notes = { 82.41f, 98.00f, 110.00f, 123.47f, 146.83f, 110.00f, 98.00f, 82.41f };
            int noteLen = samples / notes.Length;
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < noteLen; i++)
                {
                    int idx = n * noteLen + i;
                    if (idx >= samples) break;
                    float t = i / (float)rate;
                    float env = Mathf.Exp(-t * 3.2f);
                    float s = Mathf.Sin(2f * Mathf.PI * freq * t);
                    s += 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                    s += 0.12f * Mathf.Sin(2f * Mathf.PI * freq * 3f * t);
                    data[idx] = s * env * 0.28f;
                }
            }
            clip.SetData(data, 0);
            return clip;
        }

        void OnDestroy()
        {
            StopMic();
        }
    }
}
