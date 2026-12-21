using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SantaLost.EditorTools
{
    /// <summary>Overwrites the character and car tuning assets with the defaults in code. Discards hand edits.</summary>
    public static class TuningTools
    {
        [MenuItem("Santa Lost/Setup/Reset movement tuning to code defaults")]
        public static void Reset()
        {
            foreach (CharacterId id in System.Enum.GetValues(typeof(CharacterId)))
                Overwrite("Assets/_Game/Resources/Characters/" + id + ".asset", CharacterLibrary.CreateDefault(id));
            Overwrite("Assets/_Game/Resources/Cars/Default.asset", CarHandling.Default());
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/TestYard.unity");
            int lines = 0;
            foreach (var c in Object.FindObjectsByType<BoxCollider>())
                if (c.name == "GridX" || c.name == "GridZ") { Object.DestroyImmediate(c); lines++; }
            if (lines > 0) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SantaLost] Movement tuning reset. Solid floor lines removed: " + lines);
        }

        static void Overwrite(string path, ScriptableObject fresh)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (asset == null) { AssetDatabase.CreateAsset(fresh, path); return; }
            string name = asset.name;
            EditorUtility.CopySerialized(fresh, asset);
            asset.name = name;
            EditorUtility.SetDirty(asset);
        }
    }
}
