using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace SignalChainLabVR
{
    /// <summary>
    /// Original Vive wand mapping:
    /// Grip grabs and rearranges, trigger stomps, touchpad turns knobs,
    /// wah rocker follows wand pitch while pointing at the Cry Baby,
    /// menu recenters.
    /// </summary>
    public class ViveInput : MonoBehaviour
    {
        public StudioApp App;
        public Transform LeftHand;
        public Transform RightHand;
        public Camera Head;

        InputAction leftTrigger;
        InputAction rightTrigger;
        InputAction leftGrip;
        InputAction rightGrip;
        InputAction leftPad;
        InputAction rightPad;
        InputAction leftMenu;
        InputAction rightMenu;
        InputAction leftTriggerValue;
        InputAction rightTriggerValue;

        bool leftTriggerWas;
        bool rightTriggerWas;
        bool leftMenuWas;
        bool rightMenuWas;
        PedalActor hoverLeft;
        PedalActor hoverRight;

        public void Bind(StudioApp app, Transform left, Transform right, Camera head)
        {
            App = app;
            LeftHand = left;
            RightHand = right;
            Head = head;

            leftTrigger = Button("<XRController>{LeftHand}/triggerPressed", "<ViveController>{LeftHand}/triggerPressed");
            rightTrigger = Button("<XRController>{RightHand}/triggerPressed", "<ViveController>{RightHand}/triggerPressed");
            leftGrip = Button("<XRController>{LeftHand}/gripButton", "<ViveController>{LeftHand}/gripButton");
            rightGrip = Button("<XRController>{RightHand}/gripButton", "<ViveController>{RightHand}/gripButton");
            leftPad = Stick("<XRController>{LeftHand}/trackpad", "<ViveController>{LeftHand}/trackpad");
            rightPad = Stick("<XRController>{RightHand}/trackpad", "<ViveController>{RightHand}/trackpad");
            leftMenu = Button("<XRController>{LeftHand}/menuButton", "<ViveController>{LeftHand}/menu");
            rightMenu = Button("<XRController>{RightHand}/menuButton", "<ViveController>{RightHand}/menu");
            leftTriggerValue = Axis("<XRController>{LeftHand}/trigger", "<ViveController>{LeftHand}/trigger");
            rightTriggerValue = Axis("<XRController>{RightHand}/trigger", "<ViveController>{RightHand}/trigger");
        }

        void Update()
        {
            if (App == null) return;

            hoverLeft = Probe(LeftHand);
            hoverRight = Probe(RightHand);

            HandleHand(LeftHand, hoverLeft, leftTrigger, leftGrip, leftPad, leftTriggerValue, ref leftTriggerWas);
            HandleHand(RightHand, hoverRight, rightTrigger, rightGrip, rightPad, rightTriggerValue, ref rightTriggerWas);

            bool menu = Pressed(leftMenu) || Pressed(rightMenu) || Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
            bool menuWas = leftMenuWas || rightMenuWas;
            if (menu && !menuWas) App.Recenter();
            leftMenuWas = Pressed(leftMenu);
            rightMenuWas = Pressed(rightMenu);

            if (Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame) App.TogglePlay();
                if (Keyboard.current.lKey.wasPressedThisFrame) App.ToggleLive();
                if (Keyboard.current.iKey.wasPressedThisFrame) App.CycleInput();
            }
        }

        void HandleHand(Transform hand, PedalActor hover, InputAction trigger, InputAction grip, InputAction pad, InputAction triggerValue, ref bool triggerWas)
        {
            bool triggerNow = Pressed(trigger);
            bool gripNow = Pressed(grip);

            if (hover != null && hover.Id == PedalId.Wah && hand != null)
            {
                float pitch = Vector3.Dot(hand.forward, Vector3.up);
                float rocker = Mathf.InverseLerp(-0.55f, 0.45f, pitch);
                if (triggerValue != null) rocker = Mathf.Clamp01(Mathf.Max(rocker, triggerValue.ReadValue<float>()));
                App.SetWahRocker(rocker);
            }

            if (hover != null && pad != null)
            {
                Vector2 stick = pad.ReadValue<Vector2>();
                if (stick.sqrMagnitude > 0.04f)
                {
                    App.NudgeHovered(hover.Id, stick);
                }
            }

            if (triggerNow && !triggerWas && hover != null && !gripNow)
            {
                App.Stomp(hover.Id);
            }

            if (!triggerNow && triggerWas && hover != null && hover.Id == PedalId.MomentaryDelay)
            {
                App.ReleaseDelay();
            }

            triggerWas = triggerNow;
        }

        PedalActor Probe(Transform hand)
        {
            if (hand == null) return null;
            RaycastHit hit;
            if (Physics.Raycast(hand.position, hand.forward, out hit, 3.5f))
            {
                return hit.collider.GetComponentInParent<PedalActor>();
            }
            if (Physics.SphereCast(hand.position, 0.05f, hand.forward, out hit, 0.25f))
            {
                return hit.collider.GetComponentInParent<PedalActor>();
            }
            return null;
        }

        static bool Pressed(InputAction action)
        {
            return action != null && action.IsPressed();
        }

        static InputAction Button(string primary, string fallback)
        {
            var action = new InputAction("btn", InputActionType.Button);
            action.AddBinding(primary);
            action.AddBinding(fallback);
            action.Enable();
            return action;
        }

        static InputAction Stick(string primary, string fallback)
        {
            var action = new InputAction("pad", InputActionType.Value);
            action.expectedControlType = "Vector2";
            action.AddBinding(primary);
            action.AddBinding(fallback);
            action.Enable();
            return action;
        }

        static InputAction Axis(string primary, string fallback)
        {
            var action = new InputAction("axis", InputActionType.Value);
            action.expectedControlType = "Axis";
            action.AddBinding(primary);
            action.AddBinding(fallback);
            action.Enable();
            return action;
        }
    }
}
