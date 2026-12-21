using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SantaLost.EditorTools
{
    /// <summary>
    /// Phase 2: writes the attack and car data assets, updates the character assets, and adds a combat and
    /// traversal corner to the test yard: training dummies, light crates, heavy-only walls, swing gantries over
    /// a run-up lane, a parked car, and a ground-pound switch that raises a platform.
    /// </summary>
    public static class Phase2Setup
    {
        [MenuItem("Santa Lost/Setup/Phase 2 (combat data, test yard additions)")]
        public static void Run()
        {
            WriteAttackAssets();
            WriteCarAsset();
            var baby = AssetDatabase.LoadAssetAtPath<AbilitySet>("Assets/_Game/Resources/Characters/BabySmash.asset");
            if (baby != null) { baby.customGroundJump = true; EditorUtility.SetDirty(baby); }

            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/TestYard.unity");
            var old = GameObject.Find("Phase2");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Phase2").transform;
            BuildArena(root);
            BuildSwingPark(root);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SantaLost] Phase 2 setup complete.");
        }

        static void WriteAttackAssets()
        {
            const string dir = "Assets/_Game/Resources/Attacks";
            Directory.CreateDirectory(dir);
            foreach (var name in AttackLibrary.All)
            {
                string path = dir + "/" + name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<AttackDef>(path) == null)
                    AssetDatabase.CreateAsset(AttackLibrary.CreateDefault(name), path);
            }
            AssetDatabase.SaveAssets();
            // link combos now that every asset exists
            void Link(string a, string b) { var x = AssetDatabase.LoadAssetAtPath<AttackDef>(dir + "/" + a + ".asset"); x.next = AssetDatabase.LoadAssetAtPath<AttackDef>(dir + "/" + b + ".asset"); EditorUtility.SetDirty(x); }
            Link("cat_jab1", "cat_jab2"); Link("cat_jab2", "cat_spin");
            Link("lanky_punch1", "lanky_punch2");
            Link("baby_punch1", "baby_punch2"); Link("baby_punch2", "baby_slam");
        }

        static void WriteCarAsset()
        {
            const string dir = "Assets/_Game/Resources/Cars";
            Directory.CreateDirectory(dir);
            if (AssetDatabase.LoadAssetAtPath<CarHandling>(dir + "/Default.asset") == null)
                AssetDatabase.CreateAsset(CarHandling.Default(), dir + "/Default.asset");
        }

        static GameObject WithHealth(GameObject go, float hp, Team team, float minimum = 0f, bool heavyOnly = false)
        {
            var h = go.AddComponent<Health>();
            h.max = hp; h.team = team; h.minimumHit = minimum; h.heavyOnly = heavyOnly;
            return go;
        }

        static void BuildArena(Transform root)
        {
            // combat corner east of spawn: x 46..64, z -6..14
            var c = new Vector3(55f, 0f, 4f);
            for (int i = 0; i < 5; i++)
            {
                var dummy = Greybox.Box(root, "Dummy", c + new Vector3(-6f + i * 3f, 1f, 0f), new Vector3(0.7f, 2f, 0.7f), new Color(0.9f, 0.85f, 0.6f));
                GameObjectUtility.SetStaticEditorFlags(dummy, 0);
                WithHealth(dummy, 120f, Team.Enemy).AddComponent<TrainingDummy>();
            }
            for (int i = 0; i < 6; i++)
            {
                var crate = Greybox.Box(root, "Crate", c + new Vector3(-6f + i * 2.2f, 0.5f, 6f), Vector3.one, new Color(0.65f, 0.45f, 0.25f));
                GameObjectUtility.SetStaticEditorFlags(crate, 0);
                WithHealth(crate, 15f, Team.Neutral).AddComponent<Breakable>().respawnAfter = 8f;
            }
            for (int i = 0; i < 3; i++)
            {
                var wall = Greybox.Box(root, "HeavyWall", c + new Vector3(-5f + i * 5f, 1.5f, 11f), new Vector3(4f, 3f, 0.6f), new Color(0.6f, 0.3f, 0.3f));
                GameObjectUtility.SetStaticEditorFlags(wall, 0);
                var b = WithHealth(wall, 40f, Team.Neutral, 20f, heavyOnly: true).AddComponent<Breakable>();
                b.debrisColor = new Color(0.6f, 0.3f, 0.3f); b.debrisCount = 10; b.respawnAfter = 10f;
            }
            var car = new GameObject("CarSpawn").AddComponent<CarSpawnPoint>();
            car.transform.SetParent(root);
            car.transform.SetPositionAndRotation(new Vector3(8f, 0.2f, -6f), Quaternion.Euler(0f, 90f, 0f));

            // ground-pound switch: pound it to raise a platform you can then super-jump from
            var sw = Greybox.Box(root, "PoundSwitch", new Vector3(-10f, 0.15f, -8f), new Vector3(2f, 0.3f, 2f), new Color(1f, 0.85f, 0.2f));
            GameObjectUtility.SetStaticEditorFlags(sw, 0);
            var plate = sw.AddComponent<GroundPoundSwitch>();
            var lift = Greybox.Box(root, "PoundLift", new Vector3(-14f, -1f, -8f), new Vector3(3f, 2f, 3f), new Color(0.35f, 0.75f, 0.35f));
            GameObjectUtility.SetStaticEditorFlags(lift, 0);
            var mover = lift.AddComponent<RaiseOnEvent>();
            mover.raiseBy = 6f;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(plate.onPound, mover.Raise);
        }

        static void BuildSwingPark(Transform root)
        {
            // gantries north of the tower: beams 20 m up every 18 m along z 115..205, over a long open lane
            for (int i = 0; i < 6; i++)
            {
                float z = 115f + i * 18f;
                float x = (i % 2 == 0) ? -6f : 6f;
                Greybox.Box(root, "GantryPost", new Vector3(x - 7f, 10f, z), new Vector3(1f, 20f, 1f), new Color(0.45f, 0.45f, 0.5f));
                Greybox.Box(root, "GantryPost", new Vector3(x + 7f, 10f, z), new Vector3(1f, 20f, 1f), new Color(0.45f, 0.45f, 0.5f));
                Greybox.Box(root, "GantryBeam", new Vector3(x, 20.5f, z), new Vector3(15f, 1f, 1f), new Color(1f, 0.55f, 0.1f));
            }
            Greybox.Box(root, "SwingLane", new Vector3(0f, -0.49f, 160f), new Vector3(40f, 1f, 110f), new Color(0.7f, 0.72f, 0.78f));
        }
    }
}
