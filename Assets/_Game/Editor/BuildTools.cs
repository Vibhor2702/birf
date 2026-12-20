using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SantaLost.EditorTools
{
    /// <summary>Project setup and builds, from the Santa Lost menu or headless with -executeMethod.</summary>
    public static class BuildTools
    {
        const string SceneDir = "Assets/_Game/Scenes";
        const string SmokeScene = SceneDir + "/Smoke.unity";
        const string MaterialDir = "Assets/_Game/Resources/Materials";
        const string DifficultyDir = "Assets/_Game/Resources/Difficulty";

        [MenuItem("Santa Lost/Setup/Phase 0 (smoke scene, settings)")]
        public static void SetupPhase0()
        {
            Directory.CreateDirectory(SceneDir);
            Directory.CreateDirectory(MaterialDir);
            Directory.CreateDirectory(DifficultyDir);
            AssetDatabase.Refresh();

            foreach (Difficulty d in System.Enum.GetValues(typeof(Difficulty)))
            {
                string path = DifficultyDir + "/" + d + ".asset";
                if (AssetDatabase.LoadAssetAtPath<DifficultyProfile>(path) == null)
                    AssetDatabase.CreateAsset(DifficultyProfile.CreateDefault(d), path);
            }

            PlayerSettings.companyName = "SantaLost";
            PlayerSettings.productName = "Santa Lost The Gifts";
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true; // free hosts often cannot send the right headers
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = true;

            BuildSmokeScene();

            var others = EditorBuildSettings.scenes.Where(s => s.path != SmokeScene)
                .Select(s => new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SmokeScene, true) }.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[SantaLost] Phase 0 setup complete.");
        }

        static void BuildSmokeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 6f, -9f), Quaternion.Euler(32f, 0f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.62f, 0.9f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = Vector3.one * 2f;
            ground.GetComponent<Renderer>().sharedMaterial = LitMaterial("Snow", new Color(0.9f, 0.94f, 1f));

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "SmokeCube";
            cube.transform.position = Vector3.up * 0.5f;
            cube.GetComponent<Renderer>().sharedMaterial = LitMaterial("Gift", new Color(0.86f, 0.12f, 0.16f));
            var smoke = cube.AddComponent<SmokeCube>();

            var canvas = new GameObject("Canvas").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var label = new GameObject("Readout").AddComponent<Text>();
            label.transform.SetParent(canvas.transform, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 22;
            label.color = Color.black;
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(16f, -16f);
            rt.sizeDelta = new Vector2(700f, 120f);
            smoke.readout = label;

            EditorSceneManager.SaveScene(scene, SmokeScene);
        }

        static Material LitMaterial(string name, Color color)
        {
            string path = MaterialDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("Santa Lost/Build/WebGL (development)")]
        public static void BuildWebGLDev() => Build(BuildTarget.WebGL, "Builds/WebGL-dev", BuildOptions.Development);

        [MenuItem("Santa Lost/Build/WebGL (release)")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/WebGL", BuildOptions.None);

        [MenuItem("Santa Lost/Build/Windows (release)")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/SantaLost.exe", BuildOptions.None);

        static void Build(BuildTarget target, string path, BuildOptions options)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = target,
                options = options,
            });
            var s = report.summary;
            bool ok = s.result == BuildResult.Succeeded;
            string line = "[SantaLost] Build " + target + ": " + s.result + ", " + (s.totalSize / 1048576f).ToString("0.0") +
                          " MB, " + s.totalTime.TotalSeconds.ToString("0") + " s, " + s.totalErrors + " errors";
            if (ok) Debug.Log(line); else Debug.LogError(line);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
