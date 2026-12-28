using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace SignalChainLabVR
{
    public class XrRig
    {
        public XROrigin Origin;
        public Camera Camera;
        public Transform LeftHand;
        public Transform RightHand;
        public XRRayInteractor LeftRay;
        public XRRayInteractor RightRay;
        public XRDirectInteractor LeftDirect;
        public XRDirectInteractor RightDirect;
        public XRInteractionManager Manager;
    }

    public static class XrRigFactory
    {
        public static XrRig Build()
        {
            var managerGo = new GameObject("XR Interaction Manager");
            var manager = managerGo.AddComponent<XRInteractionManager>();

            var originGo = new GameObject("XR Origin");
            var origin = originGo.AddComponent<XROrigin>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offset.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 40f;
            cam.stereoTargetEye = StereoTargetEyeMask.Both;
            camGo.AddComponent<AudioListener>();
            var pose = camGo.AddComponent<TrackedPoseDriver>();
            pose.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            pose.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            pose.positionInput = new InputActionProperty(MakeAction("HeadPos", "<XRHMD>/centerEyePosition", "Vector3"));
            pose.rotationInput = new InputActionProperty(MakeAction("HeadRot", "<XRHMD>/centerEyeRotation", "Quaternion"));

            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;

            var left = BuildHand("LeftHand", true, offset.transform, manager);
            var right = BuildHand("RightHand", false, offset.transform, manager);

            var events = new GameObject("EventSystem");
            events.AddComponent<UnityEngine.EventSystems.EventSystem>();
            events.AddComponent<XRUIInputModule>();

            return new XrRig
            {
                Origin = origin,
                Camera = cam,
                LeftHand = left.hand,
                RightHand = right.hand,
                LeftRay = left.ray,
                RightRay = right.ray,
                LeftDirect = left.direct,
                RightDirect = right.direct,
                Manager = manager
            };
        }

        struct HandBits
        {
            public Transform hand;
            public XRRayInteractor ray;
            public XRDirectInteractor direct;
        }

        static HandBits BuildHand(string name, bool left, Transform parent, XRInteractionManager manager)
        {
            string hand = left ? "{LeftHand}" : "{RightHand}";
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var pose = go.AddComponent<TrackedPoseDriver>();
            pose.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            pose.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            pose.positionInput = new InputActionProperty(MakeAction(name + "Pos", "<XRController>" + hand + "/devicePosition", "Vector3", "<ViveController>" + hand + "/devicePosition"));
            pose.rotationInput = new InputActionProperty(MakeAction(name + "Rot", "<XRController>" + hand + "/deviceRotation", "Quaternion", "<ViveController>" + hand + "/deviceRotation"));

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "WandVisual";
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.035f, 0.035f, 0.16f);
            visual.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            Object.Destroy(visual.GetComponent<Collider>());
            visual.GetComponent<MeshRenderer>().sharedMaterial = MaterialUtil.ColorMat(left ? new Color(0.2f, 0.55f, 0.95f) : new Color(0.95f, 0.45f, 0.2f), 0.4f, 0.5f);

            var directGo = new GameObject("Direct");
            directGo.transform.SetParent(go.transform, false);
            var sphere = directGo.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.08f;
            var rb = directGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var direct = directGo.AddComponent<XRDirectInteractor>();
            direct.interactionManager = manager;
            direct.selectInput = new XRInputButtonReader("Select", "SelectValue", false, XRInputButtonReader.InputSourceMode.InputAction)
            {
                inputActionPerformed = MakeAction(name + "Grip", "<XRController>" + hand + "/gripButton", "Button", "<ViveController>" + hand + "/gripButton"),
                inputActionValue = MakeFloat(name + "GripValue", "<XRController>" + hand + "/grip", "<ViveController>" + hand + "/grip")
            };

            var ray = go.AddComponent<XRRayInteractor>();
            ray.interactionManager = manager;
            ray.maxRaycastDistance = 8f;
            ray.selectInput = new XRInputButtonReader("RaySelect", "RaySelectValue", false, XRInputButtonReader.InputSourceMode.InputAction)
            {
                inputActionPerformed = MakeAction(name + "Trigger", "<XRController>" + hand + "/triggerPressed", "Button", "<ViveController>" + hand + "/triggerPressed"),
                inputActionValue = MakeFloat(name + "TriggerValue", "<XRController>" + hand + "/trigger", "<ViveController>" + hand + "/trigger")
            };
            ray.uiPressInput = new XRInputButtonReader("UiPress", "UiPressValue", false, XRInputButtonReader.InputSourceMode.InputAction)
            {
                inputActionPerformed = MakeAction(name + "UiTrigger", "<XRController>" + hand + "/triggerPressed", "Button", "<ViveController>" + hand + "/triggerPressed"),
                inputActionValue = MakeFloat(name + "UiTriggerValue", "<XRController>" + hand + "/trigger", "<ViveController>" + hand + "/trigger")
            };

            var line = go.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.005f;
            line.positionCount = 2;
            line.material = MaterialUtil.Emissive(new Color(0.7f, 0.9f, 1f), 1.2f);

            return new HandBits { hand = go.transform, ray = ray, direct = direct };
        }

        static InputAction MakeAction(string name, string binding, string type, string fallback = null)
        {
            var action = new InputAction(name, type == "Button" ? InputActionType.Button : InputActionType.Value, binding);
            if (!string.IsNullOrEmpty(fallback)) action.AddBinding(fallback);
            if (type == "Vector3") action.expectedControlType = "Vector3";
            if (type == "Quaternion") action.expectedControlType = "Quaternion";
            action.Enable();
            return action;
        }

        static InputAction MakeFloat(string name, string binding, string fallback = null)
        {
            var action = new InputAction(name, InputActionType.Value, binding);
            if (!string.IsNullOrEmpty(fallback)) action.AddBinding(fallback);
            action.expectedControlType = "Axis";
            action.Enable();
            return action;
        }
    }
}
