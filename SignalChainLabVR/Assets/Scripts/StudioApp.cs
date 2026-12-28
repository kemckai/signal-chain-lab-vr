using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace SignalChainLabVR
{
    public class StudioApp : MonoBehaviour
    {
        public static StudioApp Instance { get; private set; }

        readonly ChainState state = new ChainState();
        StudioBuild studio;
        XrRig rig;
        ViveInput vive;
        DesktopFallback desktop;
        bool boardOnTable = true;
        bool seated;
        float chainPulseUntil;
        PedalId? grabbed;
        bool delayHeld;

        void Awake()
        {
            Instance = this;
        }

        IEnumerator Start()
        {
            rig = XrRigFactory.Build();
            studio = null;
            var buildTask = StudioBuilder.Build(this);
            while (!buildTask.IsCompleted) yield return null;
            if (buildTask.IsFaulted)
            {
                Debug.LogError("Signal Chain Lab VR failed to build studio: " + buildTask.Exception);
                yield break;
            }
            studio = buildTask.Result;

            vive = gameObject.AddComponent<ViveInput>();
            vive.Bind(this, rig.LeftHand, rig.RightHand, rig.Camera);

            desktop = rig.Camera.gameObject.AddComponent<DesktopFallback>();
            desktop.Bind(this, rig.Camera);

            yield return studio.Audio.LoadAssets();
            state.Changed += OnStateChanged;
            PlaceBoard();
            ApplySlots(false);
            OnStateChanged();
            studio.Hud.SetHelp("Grip: grab pedal   Trigger: stomp   Touchpad: knobs   Wah: tilt wand   Menu: recenter   Instrument: Loop/Instrument then play");
            SetBoardOnTable(true);
            SetSeated(false);
        }

        void Update()
        {
            if (studio == null) return;
            if (studio.Hud != null && studio.Hud.chainText != null && Time.time > chainPulseUntil)
            {
                studio.Hud.SetChain(state.ChainText(), false);
            }
            RefreshStatus();
        }

        public void TogglePlay()
        {
            studio.Audio.PlayClick();
            bool next = !state.Playing;
            state.SetPlaying(next);
            studio.Audio.SetPlaying(next);
        }

        public void ToggleLive()
        {
            studio.Audio.PlayClick();
            bool next = !state.LiveInput;
            studio.Audio.SetLive(next);
            state.SetLiveInput(studio.Audio.IsLive);
            if (state.LiveInput && !state.Playing)
            {
                state.SetPlaying(true);
                studio.Audio.SetPlaying(true);
            }
        }

        public void CycleInput()
        {
            studio.Audio.PlayClick();
            studio.Audio.CycleInputDevice();
        }

        public void NudgeGain(float delta)
        {
            studio.Audio.PlayClick();
            studio.Audio.NudgeInputGain(delta);
        }

        public void Stomp(PedalId id)
        {
            var actor = FindPedal(id);
            if (actor != null) actor.TriggerStomp();
            studio.Audio.PlayStomp();
            state.Select(id);

            if (id == PedalId.MomentaryDelay)
            {
                delayHeld = true;
                state.SetActive(id, true);
            }
            else
            {
                state.ToggleActive(id);
            }
        }

        public void ReleaseDelay()
        {
            if (!delayHeld) return;
            delayHeld = false;
            state.SetActive(PedalId.MomentaryDelay, false);
        }

        public void SetWahRocker(float position)
        {
            state.SetWahPosition(position);
        }

        public void NudgeHovered(PedalId id, Vector2 stick)
        {
            if (id == PedalId.Wah)
            {
                state.SetWahPosition(state.GetPedal(id).wahPosition + stick.y * Time.deltaTime * 0.8f);
            }
            else if (id == PedalId.FuzzWar)
            {
                state.NudgeIntensity(id, stick.x * 40f * Time.deltaTime);
            }
            else
            {
                if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y))
                    state.NudgeDelayTime(stick.x * 0.25f * Time.deltaTime);
                else
                    state.NudgeDelayMix(stick.y * 0.4f * Time.deltaTime);
                state.NudgeIntensity(id, stick.y * 20f * Time.deltaTime);
            }
        }

        public void OnGrabbed(PedalId id)
        {
            grabbed = id;
            state.Select(id);
        }

        public void OnReleased(PedalId id)
        {
            grabbed = null;
            var actor = FindPedal(id);
            if (actor == null) return;
            int slot = NearestSlot(actor.transform.position);
            bool changed = state.MovePedalToSlot(id, slot);
            ApplySlots(true);
            if (changed) studio.Audio.PlayReorder();
        }

        public void SetBoardOnTable(bool table)
        {
            boardOnTable = table;
            PlaceBoard();
        }

        public void SetSeated(bool value)
        {
            seated = value;
            if (rig == null || rig.Origin == null) return;
            if (seated)
            {
                rig.Origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
                if (rig.Origin.CameraFloorOffsetObject != null)
                {
                    rig.Origin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                }
            }
            else
            {
                rig.Origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
                if (rig.Origin.CameraFloorOffsetObject != null)
                {
                    rig.Origin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
                }
            }
        }

        public void ResetBoard()
        {
            studio.Audio.PlayClick();
            state.ResetBoard();
            ApplySlots(true);
        }

        public void Recenter()
        {
            studio.Audio.PlayClick();
            if (rig == null || rig.Camera == null || rig.Origin == null) return;
            var cam = rig.Camera.transform;
            float yaw = cam.eulerAngles.y;
            rig.Origin.transform.rotation = Quaternion.Euler(0f, rig.Origin.transform.eulerAngles.y - yaw, 0f);
            Vector3 offset = rig.Origin.transform.position - cam.position;
            offset.y = 0f;
            rig.Origin.transform.position += offset;
        }

        void OnStateChanged()
        {
            if (studio == null) return;
            var snap = state.Snapshot();
            studio.Audio.Apply(snap);
            studio.Cables.Apply(snap);
            for (int i = 0; i < studio.Pedals.Length; i++)
            {
                var actor = studio.Pedals[i];
                actor.Apply(state.GetPedal(actor.Id));
            }
            studio.Hud.SetChain(snap.chainText, true);
            chainPulseUntil = Time.time + 0.45f;
        }

        void ApplySlots(bool animate)
        {
            var order = state.GetSlotOrder();
            for (int i = 0; i < order.Length; i++)
            {
                var actor = FindPedal(order[i]);
                if (actor == null) continue;
                if (grabbed.HasValue && grabbed.Value == actor.Id) continue;
                actor.transform.SetParent(studio.Slots[i], true);
                actor.transform.localPosition = Vector3.zero;
                actor.transform.localRotation = Quaternion.identity;
            }
        }

        void PlaceBoard()
        {
            if (studio == null) return;
            if (boardOnTable)
            {
                studio.BoardRoot.SetParent(studio.Table, false);
                studio.BoardRoot.localPosition = new Vector3(0f, 0.78f, 0f);
                studio.BoardRoot.localRotation = Quaternion.Euler(12f, 180f, 0f);
            }
            else
            {
                studio.BoardRoot.SetParent(studio.Root, false);
                studio.BoardRoot.position = new Vector3(0f, 0.02f, 0.7f);
                studio.BoardRoot.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        int NearestSlot(Vector3 world)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < studio.Slots.Length; i++)
            {
                float d = Vector3.Distance(world, studio.Slots[i].position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        PedalActor FindPedal(PedalId id)
        {
            for (int i = 0; i < studio.Pedals.Length; i++)
            {
                if (studio.Pedals[i].Id == id) return studio.Pedals[i];
            }
            return null;
        }

        void RefreshStatus()
        {
            if (studio == null || studio.Hud == null) return;
            string source = state.LiveInput
                ? "Instrument: " + studio.Audio.MicDeviceName + "   gain " + studio.Audio.InputGain.ToString("0.0")
                : "Built-in guitar loop";
            string play = state.Playing ? "Playing" : "Paused";
            string pose = (seated ? "Seated" : "Room-scale") + " · " + (boardOnTable ? "table" : "floor");
            studio.Hud.SetStatus(play + "  ·  " + source + "  ·  " + pose);
        }
    }
}
