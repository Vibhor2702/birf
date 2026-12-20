using System;
using UnityEngine;

namespace SantaLost
{
    [Serializable]
    public sealed class SettingsData
    {
        public float music = 0.7f;
        public float sfx = 0.9f;
        public float ui = 0.9f;
        public float voice = 1f;
        public float cameraShake = 1f;
        public float lookSensitivity = 1f;
        public RetroMode retroMode = RetroMode.Soft;
        public bool brainrotEvents = true;
        public Difficulty difficulty = Difficulty.Medium;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveService.CurrentVersion;
        public bool[] gifts = new bool[4];
        public int brainTokens;
        public CharacterId character = CharacterId.KungFuCat;
        public SettingsData settings = new SettingsData();
    }

    /// <summary>
    /// One JSON blob in PlayerPrefs. In a browser PlayerPrefs is backed by IndexedDB, so it survives reloads.
    /// </summary>
    public sealed class SaveService
    {
        public const int CurrentVersion = 1;
        const string Key = "santalost.save";

        public SaveData Data { get; private set; } = new SaveData();

        public void Load()
        {
            Data = new SaveData();
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var loaded = JsonUtility.FromJson<SaveData>(json);
                if (loaded != null && loaded.version == CurrentVersion) Data = Sanitise(loaded);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning("Save data was unreadable, starting fresh. " + e.Message);
            }
        }

        public void Write()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        /// <summary>Clears progress but keeps the player's settings.</summary>
        public void ResetProgress()
        {
            Data = new SaveData { settings = Data.settings };
            Write();
        }

        static SaveData Sanitise(SaveData d)
        {
            if (d.settings == null) d.settings = new SettingsData();
            if (d.gifts == null || d.gifts.Length != 4) Array.Resize(ref d.gifts, 4);
            return d;
        }
    }
}
