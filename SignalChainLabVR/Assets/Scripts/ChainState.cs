using System;
using UnityEngine;

namespace SignalChainLabVR
{
    [Serializable]
    public class PedalRuntime
    {
        public bool active = true;
        [Range(0f, 100f)] public float intensity = 100f;
        [Range(0f, 1f)] public float wahPosition = 0.55f;
        [Range(0.05f, 0.8f)] public float delayTime = 0.28f;
        [Range(0f, 0.85f)] public float delayFeedback = 0.42f;
        [Range(0f, 1f)] public float delayMix = 0.38f;
    }

    public class ChainSnapshot
    {
        public PedalId[] order;
        public bool playing;
        public bool liveInput;
        public string chainText;
        public PedalRuntime wah;
        public PedalRuntime fuzz;
        public PedalRuntime delay;

        public PedalRuntime Get(PedalId id)
        {
            switch (id)
            {
                case PedalId.Wah: return wah;
                case PedalId.FuzzWar: return fuzz;
                default: return delay;
            }
        }
    }

    /// <summary>
    /// Owns slot order, bypass, and knob values. Port of the Lens SignalChainLabState.
    /// Default chain matches the owner's board: Wah (right) → Fuzz War → Delay → Amp.
    /// </summary>
    public class ChainState
    {
        readonly PedalId[] order = (PedalId[])PedalIds.DefaultOrder.Clone();
        readonly PedalRuntime[] pedals =
        {
            new PedalRuntime { active = true, intensity = 100f, wahPosition = 0.55f },
            new PedalRuntime { active = true, intensity = 78f },
            new PedalRuntime { active = false, intensity = 70f }
        };

        public bool Playing { get; private set; }
        public bool LiveInput { get; private set; }
        public PedalId? Selected { get; private set; }

        public event Action Changed;

        public PedalId[] GetSlotOrder()
        {
            return (PedalId[])order.Clone();
        }

        public PedalRuntime GetPedal(PedalId id)
        {
            return pedals[(int)id];
        }

        public int GetSlotIndex(PedalId id)
        {
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] == id) return i;
            }
            return -1;
        }

        public string ChainText()
        {
            return "Guitar → " + PedalIds.ChainLabel(order[0]) + " → " +
                   PedalIds.ChainLabel(order[1]) + " → " +
                   PedalIds.ChainLabel(order[2]) + " → Amp";
        }

        public ChainSnapshot Snapshot()
        {
            return new ChainSnapshot
            {
                order = GetSlotOrder(),
                playing = Playing,
                liveInput = LiveInput,
                chainText = ChainText(),
                wah = Clone(pedals[0]),
                fuzz = Clone(pedals[1]),
                delay = Clone(pedals[2])
            };
        }

        public void SetPlaying(bool playing)
        {
            Playing = playing;
            Raise();
        }

        public void SetLiveInput(bool live)
        {
            LiveInput = live;
            Raise();
        }

        public void Select(PedalId id)
        {
            Selected = id;
            Raise();
        }

        public void ClearSelection()
        {
            Selected = null;
            Raise();
        }

        public bool ToggleActive(PedalId id)
        {
            var p = pedals[(int)id];
            p.active = !p.active;
            Raise();
            return p.active;
        }

        public void SetActive(PedalId id, bool active)
        {
            pedals[(int)id].active = active;
            Raise();
        }

        public void SetIntensity(PedalId id, float percent)
        {
            pedals[(int)id].intensity = Mathf.Clamp(percent, 0f, 100f);
            Raise();
        }

        public void NudgeIntensity(PedalId id, float delta)
        {
            SetIntensity(id, pedals[(int)id].intensity + delta);
        }

        public void SetWahPosition(float position)
        {
            pedals[(int)PedalId.Wah].wahPosition = Mathf.Clamp01(position);
            Raise();
        }

        public void NudgeDelayTime(float delta)
        {
            var p = pedals[(int)PedalId.MomentaryDelay];
            p.delayTime = Mathf.Clamp(p.delayTime + delta, 0.05f, 0.8f);
            Raise();
        }

        public void NudgeDelayFeedback(float delta)
        {
            var p = pedals[(int)PedalId.MomentaryDelay];
            p.delayFeedback = Mathf.Clamp(p.delayFeedback + delta, 0f, 0.85f);
            Raise();
        }

        public void NudgeDelayMix(float delta)
        {
            var p = pedals[(int)PedalId.MomentaryDelay];
            p.delayMix = Mathf.Clamp01(p.delayMix + delta);
            Raise();
        }

        public bool SwapSlots(int a, int b)
        {
            if (a < 0 || b < 0 || a >= order.Length || b >= order.Length || a == b)
            {
                return false;
            }
            var tmp = order[a];
            order[a] = order[b];
            order[b] = tmp;
            Raise();
            return true;
        }

        public bool MovePedalToSlot(PedalId id, int targetSlot)
        {
            int current = GetSlotIndex(id);
            if (current < 0 || targetSlot < 0 || targetSlot >= order.Length || current == targetSlot)
            {
                return false;
            }
            return SwapSlots(current, targetSlot);
        }

        public void ResetBoard()
        {
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = PedalIds.DefaultOrder[i];
            }
            pedals[0] = new PedalRuntime { active = true, intensity = 100f, wahPosition = 0.55f };
            pedals[1] = new PedalRuntime { active = true, intensity = 78f };
            pedals[2] = new PedalRuntime { active = false, intensity = 70f };
            Selected = null;
            Raise();
        }

        void Raise()
        {
            Changed?.Invoke();
        }

        static PedalRuntime Clone(PedalRuntime src)
        {
            return new PedalRuntime
            {
                active = src.active,
                intensity = src.intensity,
                wahPosition = src.wahPosition,
                delayTime = src.delayTime,
                delayFeedback = src.delayFeedback,
                delayMix = src.delayMix
            };
        }
    }
}
