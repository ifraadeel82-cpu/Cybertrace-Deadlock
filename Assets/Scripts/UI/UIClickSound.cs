using UnityEngine;
using UnityEngine.UI;

namespace Cybertrace.UI
{
    /// <summary>Plays the UI click (via UIAudio) when this button is pressed. Added by UIFactory.CreateButton.</summary>
    [RequireComponent(typeof(Button))]
    public class UIClickSound : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(UIAudio.PlayClick);
        }
    }
}
