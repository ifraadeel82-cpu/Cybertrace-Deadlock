using UnityEngine;

namespace Cybertrace.EditorTools
{
    /// <summary>
    /// The "shopping list" for the Headquarters scene. Drag prefabs/materials from your
    /// imported asset packs into these slots, then run CYBERTRACE > Apply HQ Dressing.
    /// Empty slots are skipped (no placeholder cubes).
    /// Rule for furniture: the prefab's blue Z arrow should point the way a person using it faces
    /// (chair: the way you face when seated; desk: toward the person sitting at it).
    /// </summary>
    [CreateAssetMenu(fileName = "HQ_Dressing", menuName = "CYBERTRACE/HQ Dressing Profile")]
    public class HQDressingProfile : ScriptableObject
    {
        [Header("Sky / city view through windows (Poly Haven HDRI)")]
        public Texture skyHdri;

        [Header("Surface materials (optional: tuned colours are used if empty)")]
        public Material plazaFloor;
        public Material receptionFloor;
        public Material corridorFloor;
        public Material officeFloor;
        public Material walls;
        public Material accentWall;
        public Material ceiling;
        public Material wood;

        [Header("Characters (Rocketbox prefabs prepared with Set Up NPC / Set Up Dead Body)")]
        [Tooltip("Alex's model (filled by Set Up Alex). New scenes such as ServerRoom use it automatically.")]
        public GameObject alexModel;
        public GameObject receptionist;
        public GameObject securityGuard;
        public GameObject adrianBody;
        [Tooltip("Chapter 2: Ethan Cole, senior security engineer (Set Up Ethan Cole).")]
        public GameObject ethan;
        [Tooltip("Chapter 3: masked attacker (Set Up Attacker).")]
        public GameObject attacker;
        [Tooltip("Chapter 4 suspects")]
        public GameObject victoria;
        public GameObject olivia;
        public GameObject marcus;

        [Header("Seated people (Apply Polish / Characters > 11)")]
        [Tooltip("Background staff typing at the IT and research desks (Characters > 11).")]
        public GameObject[] officeWorkers = new GameObject[0];
        [Tooltip("People standing by the coffee carts, sipping (Characters > 11, needs Drinking.fbx).")]
        public GameObject[] coffeeDrinkers = new GameObject[0];
        [Tooltip("Filled by Apply Polish when Typing.fbx is in Assets/Animations/Mixamo.")]
        public GameObject oliviaSeated;
        [Tooltip("Filled by Apply Polish when Sitting Idle.fbx is in Assets/Animations/Mixamo.")]
        public GameObject victoriaSeated;
        public GameObject marcusSeated;
        [Tooltip("Ethan sitting in the chair beside his desk (Apply Polish, Sitting Idle.fbx).")]
        public GameObject ethanSeated;
        [Tooltip("Chapter 5: Marcus with the fight animations (made by Build AI Lab / Apply AI Lab Characters).")]
        public GameObject marcusFighter;

        [Header("Reception")]
        public GameObject receptionDesk;
        public GameObject sofa;
        public GameObject coffeeTable;
        public GameObject plant;
        public GameObject wallScreen;

        [Header("Security checkpoint")]
        public GameObject securityDesk;
        public GameObject turnstile;

        [Header("Offices")]
        public GameObject executiveDesk;
        public GameObject executiveChair;
        public GameObject officeChair;
        public GameObject meetingTable;
        public GameObject monitor;
        public GameObject keyboard;
        public GameObject deskLamp;
        public GameObject bookshelf;
        public GameObject cabinet;
        public GameObject drinksCart;

        [Header("Chapter 2: IT department and research office")]
        public GameObject officeDesk;
        public GameObject serverRack;
        public GameObject whiteboard;

        [Header("Desk and table props (Poly Haven, filled by Apply Polish)")]
        public GameObject coffeeCup;
        public GameObject teaSet;
        public GameObject notepads;
        public GameObject stationery;
        public GameObject binder;
        public GameObject coffeeCart;
        public GameObject wallClock;
        [Tooltip("Cup held by the coffee drinkers.")]
        public GameObject handCup;
        [Tooltip("Armchair for visitors (reception, beside desks). Also used at desks if Office Chair is empty.")]
        public GameObject visitorChair;

        [Header("Evidence props")]
        public GameObject usbDrive;
        public GameObject tumbler;
        public GameObject paperStack;

        [Header("Audio")]
        public AudioClip officeAmbience;
        public AudioClip notificationSound;
        public AudioClip computerClick;
        [Tooltip("Chapter 2 ending: security alert sound (optional, falls back to the notification sound).")]
        public AudioClip alertSound;
        [Tooltip("Chapter 3 lockdown siren (optional, a siren made in code is used if empty).")]
        public AudioClip alarmSound;
    }
}
