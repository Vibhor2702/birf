using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SantaChaos.EditorTools
{
    /// <summary>
    /// Menu: Santa Chaos > ...
    ///   Setup Project : creates the base materials in Resources/ (keeps URP shaders + emission variant in
    ///                   WebGL builds) and a Main scene added first in Build Settings.
    ///   Switch Build Target to Web : one click to WebGL.
    /// The game itself needs no scene setup: GameBootstrap builds everything when you press Play.
    /// </summary>
    public static class SantaChaosSetup
    {
        const string Root = "Assets/_SantaChaos";
        const string ResDir = Root + "/Resources";
        const string SceneDir = Root + "/Scenes";
        const string ScenePath = SceneDir + "/Main.unity";

        [MenuItem("Santa Chaos/Setup Project (materials + Main scene)", priority = 0)]
        public static void SetupProject()
        {
            Directory.CreateDirectory(ResDir);
            Directory.CreateDirectory(SceneDir);
            AssetDatabase.Refresh();

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (!lit || !unlit)
            {
                EditorUtility.DisplayDialog("Santa Chaos", "URP shaders not found. Is the Universal Render Pipeline active?", "OK");
                return;
            }

            CreateMat(ResDir + "/SantaChaos_BaseLit.mat", lit, false);
            CreateMat(ResDir + "/SantaChaos_BaseLitGlow.mat", lit, true);
            CreateMat(ResDir + "/SantaChaos_Unlit.mat", unlit, false);

            if (!File.Exists(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("[Santa Chaos] Setup done: materials in " + ResDir + ", Main scene at " + ScenePath + " (first in Build Settings). Press Play!");
        }

        static void CreateMat(string path, Shader shader, bool emission)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var m = new Material(shader);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            if (emission)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            }
            AssetDatabase.CreateAsset(m, path);
        }

        [MenuItem("Santa Chaos/Switch Build Target to Web", priority = 20)]
        public static void SwitchToWeb()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Santa Chaos", "The Web (WebGL) build module isn't installed.\nAdd it in Unity Hub > Installs > 6000.7.0f1 > Add modules > Web Build Support.", "OK");
                return;
            }
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            PlayerSettings.WebGL.decompressionFallback = true;
        }

        [MenuItem("Santa Chaos/Open Main Scene", priority = 40)]
        public static void OpenMain()
        {
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
