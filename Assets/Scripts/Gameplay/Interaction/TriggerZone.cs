using UnityEngine;
using Cybertrace.Core;

namespace Cybertrace.Gameplay
{
    /// <summary>Sets a story flag when the player walks into this trigger box (e.g. the emergency exit).</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class TriggerZone : MonoBehaviour
    {
        [SerializeField] private string setsFlag = "";

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) StoryFlags.Set(setsFlag);
        }
    }
}
