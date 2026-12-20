using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SantaChaos
{
    public enum GameState { CharacterSelect, City, InLevel, Victory }

    /// <summary>
    /// The game's brain. Owns the flow:
    ///   Character Select -> City (hub) -> Level 1..4 (via portals) -> back to City -> deliver gifts to Santa -> Victory.
    /// Levels are built procedurally at runtime (no scene switching = simple + fast in WebGL).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public static readonly string[] LevelNames =
        {
            "Construction Site", "Toy Factory Maze", "Lanky Arena", "Grinch's Lair"
        };

        public GameState State { get; private set; }
        public CharacterType SelectedCharacter { get; private set; }
        public readonly bool[] Gifts = new bool[4];
        public PlayerController Player { get; private set; }
        public ThirdPersonCamera Cam { get; private set; }
        public HUD Hud { get; private set; }
        public CityBuilder City { get; private set; }
        public LevelBase CurrentLevel { get; private set; }
        public bool Paused { get; private set; }

        int currentLevelIndex = -1;
        Vector3 cityReturnPoint;
        bool transitioning;

        public int GiftCount
        {
            get { int n = 0; foreach (var g in Gifts) if (g) n++; return n; }
        }

        public bool IsLevelUnlocked(int i) => i == 0 || Gifts[i - 1];

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            SetupWorldBasics();
            Hud = HUD.Create();
            ShowCharacterSelect();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Time.timeScale = 1f;
        }

        void SetupWorldBasics()
        {
            Application.targetFrameRate = 60;

            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = 65f;
            Cam = cam.GetComponent<ThirdPersonCamera>();
            if (Cam == null) Cam = cam.gameObject.AddComponent<ThirdPersonCamera>();

            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (var l in FindObjectsByType<Light>())
                    if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.shadows = LightShadows.Hard;
            RenderSettings.sun = sun;

            gameObject.AddComponent<RetroLook>();
            RetroLook.CityAtmosphere();
        }

        // ------------------------------------------------------------------ flow

        void ShowCharacterSelect()
        {
            State = GameState.CharacterSelect;
            SetCursorLocked(false);
            Hud.ShowCharacterSelect(true);
            Cam.transform.SetPositionAndRotation(new Vector3(0, 30, -60), Quaternion.Euler(20, 0, 0));
        }

        public void SelectCharacter(CharacterType type)
        {
            if (State != GameState.CharacterSelect) return;
            SelectedCharacter = type;
            Hud.ShowCharacterSelect(false);

            City = CityBuilder.Build();
            Player = CharacterFactory.Spawn(type, City.PlayerSpawn, Quaternion.identity);
            Player.Health.OnDied += OnPlayerDied;
            Cam.SetTarget(Player.transform, Player.Def.Height);
            Cam.SnapBehind();
            Hud.BindPlayer(Player);

            State = GameState.City;
            SetCursorLocked(true);
            UpdateCityObjective();
            Hud.BigMessage("SANTA LOST 4 GIFTS!\nGo find them.", 3f);
        }

        public void EnterLevel(int index)
        {
            if (transitioning || State == GameState.InLevel) return;
            if (!IsLevelUnlocked(index))
            {
                Hud.Toast("Locked! Find gift #" + index + " first.");
                return;
            }
            cityReturnPoint = Player.transform.position;
            BuildLevel(index);
        }

        void BuildLevel(int index)
        {
            Player.Ability.OnAreaChanged();
            if (CurrentLevel != null) Destroy(CurrentLevel.gameObject);
            City.gameObject.SetActive(false);
            Hud.SetTimer(-1);
            Hud.SetBoss(null, 0);

            currentLevelIndex = index;
            var root = new GameObject("Level" + (index + 1) + "_" + LevelNames[index]);
            CurrentLevel = LevelFactory.Add(index, root);
            CurrentLevel.Index = index;
            CurrentLevel.Build();

            Player.Teleport(CurrentLevel.SpawnPoint, CurrentLevel.SpawnRotation);
            Player.Health.ResetFull();
            Cam.SnapBehind();

            State = GameState.InLevel;
            CurrentLevel.Begin();
            Hud.SetObjective(CurrentLevel.Objective);
            Hud.BigMessage("LEVEL " + (index + 1) + "\n" + CurrentLevel.Title, 2.5f);
        }

        public void CompleteLevel(int index)
        {
            if (transitioning) return;
            Gifts[index] = true;
            Hud.SetGifts(GiftCount);
            StartCoroutine(Transition("GIFT #" + (index + 1) + " FOUND!", 2.5f, () => ExitLevel()));
        }

        public void FailLevel(string reason)
        {
            if (transitioning || State != GameState.InLevel) return;
            int idx = currentLevelIndex;
            StartCoroutine(Transition("FAILED\n" + reason, 2.5f, () => BuildLevel(idx)));
        }

        /// <summary>Leave the current level and go back to the city (also used by the pause menu).</summary>
        public void ExitLevel()
        {
            if (CurrentLevel != null) Destroy(CurrentLevel.gameObject);
            CurrentLevel = null;
            currentLevelIndex = -1;
            Player.Ability.OnAreaChanged();
            City.gameObject.SetActive(true);
            RetroLook.CityAtmosphere();
            Player.Teleport(cityReturnPoint + Vector3.back * 4f + Vector3.up, Quaternion.identity);
            Player.Health.ResetFull();
            Cam.SnapBehind();
            Hud.SetTimer(-1);
            Hud.SetBoss(null, 0);
            State = GameState.City;
            UpdateCityObjective();
        }

        void OnPlayerDied()
        {
            if (State == GameState.InLevel) FailLevel("You got absolutely cooked.");
            else if (State == GameState.City)
                StartCoroutine(Transition("WASTED", 2f, () =>
                {
                    Player.Ability.OnAreaChanged();
                    Player.Teleport(City.PlayerSpawn, Quaternion.identity);
                    Player.Health.ResetFull();
                }));
        }

        /// <summary>Called by Santa in the plaza when the player talks to him.</summary>
        public void TryDeliverGifts()
        {
            if (State != GameState.City) return;
            if (GiftCount < 4)
            {
                Hud.Toast("Santa: \"Ho ho NO. I still need " + (4 - GiftCount) + " more gift(s)!\"");
                return;
            }
            State = GameState.Victory;
            SetCursorLocked(false);
            Hud.ShowVictory();
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void UpdateCityObjective()
        {
            Hud.SetGifts(GiftCount);
            if (GiftCount >= 4) { Hud.SetObjective("Bring all 4 gifts back to Santa in the plaza! [E]"); return; }
            for (int i = 0; i < 4; i++)
                if (!Gifts[i]) { Hud.SetObjective("Go to the " + LevelNames[i] + " portal (follow the beam)"); return; }
        }

        IEnumerator Transition(string message, float delay, System.Action then)
        {
            transitioning = true;
            Hud.BigMessage(message, delay);
            yield return new WaitForSeconds(delay);
            then?.Invoke();
            transitioning = false;
        }

        // ------------------------------------------------------------------ loop

        void Update()
        {
            if (State == GameState.CharacterSelect)
            {
                for (int i = 1; i <= 4; i++)
                    if (GameInput.NumberDown(i)) SelectCharacter((CharacterType)(i - 1));
                return;
            }
            if (State == GameState.Victory) return;

            if (GameInput.PauseDown) SetPaused(!Paused);

            if (!Paused && !transitioning)
            {
                int dbg = GameInput.DebugLevelKey();
                if (dbg >= 0)
                {
                    if (State == GameState.City) cityReturnPoint = Player.transform.position;
                    BuildLevel(dbg);
                }
            }
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Hud.ShowPause(paused, State == GameState.InLevel);
            SetCursorLocked(!paused);
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
