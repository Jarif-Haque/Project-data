using System.Collections.Generic;
using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Central progression + persistence for Task 2.7.
    /// - Saves/loads the player profile (cash, cleaned rooms, owned upgrades) as JSON.
    /// - The PROFILE is the single source of truth for cash; the VRMenuTablet is only a DISPLAY.
    ///   So cash is never lost to Awake/Start ordering and always persists to the save file.
    /// </summary>
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        [Header("New-Game Starting Cash")]
        [SerializeField] private float startingCash = 150f;

        [Header("Upgrades (assign in Inspector)")]
        [SerializeField] private List<UpgradeDef> availableUpgrades = new List<UpgradeDef>();

        private PlayerProfile profile;
        private bool applied = false;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            profile = SaveSystem.Load();

            // ONLY grant starting cash when there is genuinely NO save file yet.
            bool isNewGame = !SaveSystem.HasSave();
            if (isNewGame)
                profile.cash = startingCash;

            DontDestroyOnLoad(gameObject); // persist across scenes (Level 2/3 later)

            // Write the save file immediately on first launch so progress persists from the start.
            if (isNewGame) SaveSystem.Save(profile);
        }

        private void Update()
        {
            // Apply saved (or starting) cash to the tablet AFTER all Start()s have run,
            // so we override VRMenuTablet's own editor-default init. Runs once.
            if (!applied)
            {
                applied = true;
                if (VRMenuTablet.Instance != null)
                {
                    VRMenuTablet.Instance.SetCash(profile.cash);
                    VRMenuTablet.Instance.UpdateProgress(ComputeProgress());
                }
            }
        }

        // ---------------- Cash (profile is the source of truth) ----------------
        public float GetCash() => profile.cash;

        /// <summary>Set cash directly (used on load / purchase). Updates the tablet display + saves.</summary>
        public void SetCash(float amount)
        {
            profile.cash = Mathf.Max(0f, amount);
            VRMenuTablet.Instance?.SetCash(profile.cash);
            Save();
        }

        /// <summary>Add or subtract cash. Updates the tablet display + saves.</summary>
        public void AddCash(float amount)
        {
            profile.cash = Mathf.Max(0f, profile.cash + amount);
            VRMenuTablet.Instance?.SetCash(profile.cash);
            Save();
        }

        // ---------------- Rooms ----------------
        public void MarkRoomCleaned(string roomName)
        {
            if (!profile.cleanedRooms.Contains(roomName))
                profile.cleanedRooms.Add(roomName);
            VRMenuTablet.Instance?.UpdateProgress(ComputeProgress());
            Save();
        }

        public bool IsRoomCleaned(string roomName) => profile.cleanedRooms.Contains(roomName);
        public int CleanedRoomCount => profile.cleanedRooms.Count;
        public int TotalItemsCleaned => profile.totalItemsCleaned;

        /// <summary>Increments the lifetime-cleaned-item counter and saves.</summary>
        public void RegisterItemCleaned()
        {
            profile.totalItemsCleaned++;
            Save();
        }

        // ---------------- Upgrades (shop) ----------------
        public bool OwnsUpgrade(string id) => profile.ownedUpgrades.Contains(id);

        public bool PurchaseUpgrade(string id)
        {
            UpgradeDef def = availableUpgrades.Find(u => u.id == id);
            if (def == null) return false;                       // unknown id
            if (profile.ownedUpgrades.Contains(id)) return false; // already owned
            if (profile.cash < def.cost) return false;            // not enough cash

            profile.cash -= def.cost;
            profile.ownedUpgrades.Add(id);
            VRMenuTablet.Instance?.SetCash(profile.cash);
            VRMenuTablet.Instance?.UpdateProgress(ComputeProgress());
            Save();
            return true;
        }

        public List<UpgradeDef> AvailableUpgrades => availableUpgrades;

        // ---------------- Progress (4 rooms = 100% of Level 1) ----------------
        private float ComputeProgress()
        {
            const int totalRooms = 4;
            return Mathf.Clamp01((float)profile.cleanedRooms.Count / totalRooms);
        }

        // ---------------- Save / Load ----------------
        public void Save() => SaveSystem.Save(profile);

        private void OnApplicationPause(bool pause) { if (pause) Save(); }
        private void OnApplicationQuit() => Save();
    }

    [System.Serializable]
    public class UpgradeDef
    {
        public string id;
        public string displayName;
        public float cost;
        [TextArea(2, 4)] public string description;
    }
}
