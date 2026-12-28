using UnityEngine;
using UnityEngine.XR;

namespace SignalChainLabVR
{
    /// <summary>
    /// Lets the owner try the studio in the Editor without a headset.
    /// WASD move, mouse look, left click stomp/select, right drag reorder.
    /// </summary>
    public class DesktopFallback : MonoBehaviour
    {
        StudioApp app;
        Camera cam;
        float yaw;
        float pitch;
        PedalActor dragging;
        Plane dragPlane;

        public void Bind(StudioApp studio, Camera camera)
        {
            app = studio;
            cam = camera;
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            if (XRSettings.isDeviceActive) return;
            if (app == null || cam == null) return;

            if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
            {
                yaw += Input.GetAxis("Mouse X") * 2.2f;
                pitch -= Input.GetAxis("Mouse Y") * 2.2f;
                pitch = Mathf.Clamp(pitch, -80f, 80f);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) move += transform.forward;
            if (Input.GetKey(KeyCode.S)) move -= transform.forward;
            if (Input.GetKey(KeyCode.A)) move -= transform.right;
            if (Input.GetKey(KeyCode.D)) move += transform.right;
            move.y = 0f;
            transform.position += move.normalized * Time.deltaTime * 1.6f;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            PedalActor hover = null;
            if (Physics.Raycast(ray, out hit, 8f))
            {
                hover = hit.collider.GetComponentInParent<PedalActor>();
            }

            if (Input.GetMouseButtonDown(0) && hover != null)
            {
                app.Stomp(hover.Id);
                dragging = hover;
                dragPlane = new Plane(Vector3.up, hover.transform.position);
            }

            if (Input.GetMouseButton(0) && dragging != null)
            {
                float enter;
                if (dragPlane.Raycast(ray, out enter))
                {
                    dragging.transform.position = ray.GetPoint(enter);
                }
            }

            if (Input.GetMouseButtonUp(0) && dragging != null)
            {
                app.OnReleased(dragging.Id);
                app.ReleaseDelay();
                dragging = null;
            }

            if (hover != null && hover.Id == PedalId.Wah)
            {
                app.SetWahRocker(Mathf.Clamp01(Input.mousePosition.y / Screen.height));
            }

            if (hover != null)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    app.NudgeHovered(hover.Id, new Vector2(scroll, scroll));
                }
            }
        }
    }
}
