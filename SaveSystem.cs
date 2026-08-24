using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HoarderHero.Core
{
    /// <summary>
    /// Serializable player profile saved as JSON to Application.persistentDataPath/profile.json (Task 2.7).
    /// </summary>
    [System.Serializable]
    public class PlayerProfile
    {
        public float cash = 0f;
        public List<string> cleanedRooms = new List<string>();
        public List<string> ownedUpgrades = new List<string>();
        public int totalItemsCleaned = 0;
    }

    /// <summary>
    /// Tiny, dependency-free JSON save/load helper for the player profile.
    /// Path: Application.persistentDataPath + "/profile.json" (persists across sessions on Quest).
    /// </summary>
    public static class SaveSystem
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath, "profile.json");

        /// <summary>True if a profile save file already exists on disk.</summary>
        public static bool HasSave() => File.Exists(SavePath);

        public static void Save(PlayerProfile profile)
        {
            try
            {
                string json = JsonUtility.ToJson(profile, true);
                File.WriteAllText(SavePath, json);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveSystem] Failed to save profile: {e.Message}");
            }
        }

        public static PlayerProfile Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    PlayerProfile profile = JsonUtility.FromJson<PlayerProfile>(json);
                    if (profile != null) return profile;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveSystem] Failed to load profile: {e.Message}");
            }
            return new PlayerProfile();
        }

        public static void Delete()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch (System.Exception) { /* ignore */ }
        }
    }
}
