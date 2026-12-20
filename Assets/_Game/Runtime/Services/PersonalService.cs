using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace SantaLost
{
    [Serializable]
    public sealed class PersonalData
    {
        public string birthdayPersonName = "Birthday Legend";
        public string nickname = "The Chosen One";
        public int age;
        public string message = "Santa dropped everything, but he did not drop you.";
        public string[] insideJokes = Array.Empty<string>();
        public string[] photoPaths = Array.Empty<string>();
        public string[] favoriteColors = Array.Empty<string>();
        public string closingLine = "Happy birthday!";
    }

    /// <summary>
    /// Reads StreamingAssets/personal.json. In a browser StreamingAssets is a URL, so this must go through
    /// UnityWebRequest. Defaults stay in place if the file is missing or broken: the game never blocks on it.
    /// </summary>
    public sealed class PersonalService : MonoBehaviour
    {
        public PersonalData Data { get; private set; } = new PersonalData();
        public bool Ready { get; private set; }

        IEnumerator Start()
        {
            string path = Application.streamingAssetsPath + "/personal.json";
            if (!path.Contains("://")) path = new Uri(path).AbsoluteUri;

            using (var req = UnityWebRequest.Get(path))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) Apply(req.downloadHandler.text);
                else Debug.LogWarning("personal.json not loaded, using defaults. " + req.error);
            }
            Ready = true;
        }

        void Apply(string json)
        {
            try
            {
                // Only overwrites fields present in the file, so missing fields keep their default.
                JsonUtility.FromJsonOverwrite(json.TrimStart('\uFEFF'), Data);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning("personal.json is not valid JSON, using defaults. " + e.Message);
            }
        }
    }
}
