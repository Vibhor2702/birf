using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SantaLost.EditorTools
{
    /// <summary>
    /// Phase 1 greybox: a movement and camera test yard. Every feature is measured so tuning has references:
    /// ramps at 20/35/55 degrees (the last is too steep to walk), gaps of 3-9 m, ledges of 1-3 m,
    /// long walls for wall-running, a 3 m wall-jump shaft, a low tunnel and a pillar maze for camera collision.
    /// </summary>
    public static class TestYardBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/TestYard.unity";

        static readonly Color Floor = new Color(0.78f, 0.8f, 0.84f);
        static readonly Color Grey = new Color(0.55f, 0.57f, 0.6f);
        static readonly Color Orange = new Color(1f, 0.55f, 0.1f);
        static readonly Color Blue = new Color(0.25f, 0.45f, 0.95f);
        static readonly Color Pink = new Color(1f, 0.35f, 0.7f);
        static readonly Color Green = new Color(0.35f, 0.75f, 0.35f);
        static readonly Color Yellow = new Color(1f, 0.85f, 0.2f);

        [MenuItem("Santa Lost/Setup/Phase 1 (characters, test yard)")]
        public static void SetupPhase1()
        {
            Greybox.CreateBaseMaterials();
            WriteCharacterAssets();
            BuildScene();
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[SantaLost] Phase 1 setup complete.");
        }

        static void WriteCharacterAssets()
        {
            const string dir = "Assets/_Game/Resources/Characters";
            Directory.CreateDirectory(dir);
            foreach (CharacterId id in System.Enum.GetValues(typeof(CharacterId)))
            {
                string path = dir + "/" + id + ".asset";
                if (AssetDatabase.LoadAssetAtPath<AbilitySet>(path) == null)
                    AssetDatabase.CreateAsset(CharacterLibrary.CreateDefault(id), path);
            }
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var cam = Camera.main;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.72f, 0.95f);
            cam.farClipPlane = 400f;
            var sun = Object.FindAnyObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.shadows = LightShadows.Hard;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 220f;
            RenderSettings.fogColor = cam.backgroundColor;

            var root = new GameObject("TestYard").transform;
            Greybox.Box(root, "Ground", new Vector3(0f, -0.5f, 40f), new Vector3(140f, 1f, 160f), Floor);
            for (int i = -6; i <= 6; i++) // 10 m grid lines for judging distance
            {
                Object.DestroyImmediate(Greybox.Box(root, "GridX", new Vector3(i * 10f, 0.005f, 40f), new Vector3(0.1f, 0.01f, 160f), Grey).GetComponent<Collider>());
                Object.DestroyImmediate(Greybox.Box(root, "GridZ", new Vector3(0f, 0.005f, 40f + i * 10f), new Vector3(140f, 0.01f, 0.1f), Grey).GetComponent<Collider>());
            }

            // ramps: 20, 35, 55 degrees
            Greybox.Ramp(root, "Ramp20", new Vector3(-30f, 0f, 10f), 11f, 4f, 4f, 0f, Green);
            Greybox.Ramp(root, "Ramp35", new Vector3(-24f, 0f, 10f), 5.7f, 4f, 4f, 0f, Yellow);
            Greybox.Ramp(root, "Ramp55", new Vector3(-18f, 0f, 10f), 2.8f, 4f, 4f, 0f, Orange);
            Greybox.Box(root, "RampTop", new Vector3(-24f, 2f, 24f), new Vector3(16f, 4f, 6f), Grey);

            // stairs (0.25 m steps) and ledges 1 / 2 / 3 m
            for (int i = 0; i < 12; i++) Greybox.Box(root, "Step", new Vector3(-8f, 0.125f + i * 0.125f, 8f + i * 0.4f), new Vector3(3f, 0.25f + i * 0.25f, 0.4f), Grey);
            for (int i = 0; i < 3; i++) Greybox.Box(root, "Ledge" + (i + 1) + "m", new Vector3(0f + i * 4f, (i + 1) * 0.5f, 10f), new Vector3(3f, i + 1f, 3f), Blue);

            // gap course: platforms 2 m high, gaps 3..9 m
            float z = 30f;
            for (int gap = 3; gap <= 9; gap++)
            {
                Greybox.Box(root, "GapPlatform", new Vector3(20f, 1f, z), new Vector3(4f, 2f, 4f), gap % 2 == 0 ? Pink : Blue);
                z += 4f + gap;
            }
            Greybox.Box(root, "GapPlatform", new Vector3(20f, 1f, z), new Vector3(4f, 2f, 4f), Green);

            // wall-run walls (long, tall) and a wall-jump shaft (3 m apart, 16 m high)
            Greybox.Box(root, "WallRunA", new Vector3(-40f, 4f, 45f), new Vector3(1f, 8f, 40f), Orange);
            Greybox.Box(root, "WallRunB", new Vector3(-30f, 4f, 70f), new Vector3(1f, 8f, 30f), Orange, 30f);
            Greybox.Box(root, "ShaftL", new Vector3(36f, 8f, 20f), new Vector3(1f, 16f, 6f), Pink);
            Greybox.Box(root, "ShaftR", new Vector3(40f, 8f, 20f), new Vector3(1f, 16f, 6f), Pink);
            Greybox.Box(root, "ShaftTop", new Vector3(44f, 15.5f, 20f), new Vector3(7f, 1f, 6f), Green);

            // camera torture: low tunnel (2.2 m), pillar maze, building with a doorway
            Greybox.Box(root, "TunnelRoof", new Vector3(0f, 2.45f, 60f), new Vector3(4f, 0.5f, 20f), Grey);
            Greybox.Box(root, "TunnelL", new Vector3(-2.25f, 1.1f, 60f), new Vector3(0.5f, 2.2f, 20f), Grey);
            Greybox.Box(root, "TunnelR", new Vector3(2.25f, 1.1f, 60f), new Vector3(0.5f, 2.2f, 20f), Grey);
            for (int x = 0; x < 5; x++)
                for (int k = 0; k < 5; k++)
                    Greybox.Box(root, "Pillar", new Vector3(-15f + x * 3.5f, 3f, 45f + k * 3.5f), new Vector3(1f, 6f, 1f), (x + k) % 2 == 0 ? Blue : Yellow);
            Greybox.Box(root, "HouseBack", new Vector3(30f, 4f, 85f), new Vector3(16f, 8f, 1f), Pink);
            Greybox.Box(root, "HouseL", new Vector3(22.5f, 4f, 80f), new Vector3(1f, 8f, 10f), Pink);
            Greybox.Box(root, "HouseR", new Vector3(37.5f, 4f, 80f), new Vector3(1f, 8f, 10f), Pink);
            Greybox.Box(root, "HouseRoof", new Vector3(30f, 8.25f, 80f), new Vector3(16f, 0.5f, 11f), Grey);
            Greybox.Box(root, "HouseFrontL", new Vector3(25f, 4f, 75f), new Vector3(6f, 8f, 1f), Pink);
            Greybox.Box(root, "HouseFrontR", new Vector3(35f, 4f, 75f), new Vector3(6f, 8f, 1f), Pink);
            Greybox.Box(root, "HouseLintel", new Vector3(30f, 6f, 75f), new Vector3(4f, 4f, 1f), Pink);

            // tower to look from
            Greybox.Box(root, "Tower", new Vector3(0f, 12f, 100f), new Vector3(8f, 24f, 8f), Grey);

            var spawn = new GameObject("PlayerSpawner").AddComponent<PlayerSpawner>();
            spawn.transform.position = new Vector3(0f, 0.2f, 0f);
            var rules = new GameObject("CameraRules").AddComponent<CameraRules>();
            rules.defaultMode = CameraMode.Orbit;
            rules.allowed = System.Enum.GetValues(typeof(CameraMode)).Cast<CameraMode>().ToList();
            var anchor = new GameObject("AnchorTunnel").transform;
            anchor.SetParent(rules.transform);
            anchor.position = new Vector3(3.5f, 6f, 48f);
            var anchor2 = new GameObject("AnchorHouse").transform;
            anchor2.SetParent(rules.transform);
            anchor2.position = new Vector3(30f, 7f, 83f);
            rules.anchors.Add(anchor);
            rules.anchors.Add(anchor2);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
