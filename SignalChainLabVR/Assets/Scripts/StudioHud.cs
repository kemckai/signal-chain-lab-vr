using UnityEngine;
using UnityEngine.UI;

namespace SignalChainLabVR
{
    public class StudioHud : MonoBehaviour
    {
        public Text chainText;
        public Text statusText;
        public Text helpText;
        public Button playButton;
        public Button liveButton;
        public Button inputButton;
        public Button gainDownButton;
        public Button gainUpButton;
        public Button tableButton;
        public Button floorButton;
        public Button seatedButton;
        public Button roomButton;
        public Button resetButton;
        public Button recenterButton;

        public void SetChain(string text, bool pulse)
        {
            if (chainText == null) return;
            chainText.text = text;
            chainText.color = pulse ? new Color(1f, 0.92f, 0.45f) : new Color(0.95f, 0.96f, 0.98f);
        }

        public void SetStatus(string text)
        {
            if (statusText != null) statusText.text = text;
        }

        public void SetHelp(string text)
        {
            if (helpText != null) helpText.text = text;
        }
    }
}
