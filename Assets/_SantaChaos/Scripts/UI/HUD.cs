using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SantaChaos
{
    /// <summary>
    /// All on-screen UI: character select, in-game HUD (health, gifts, objective, timer, boss bar,
    /// ability meter, prompts, toasts), pause menu and victory screen.
    /// Gameplay code talks to it only through the public methods below.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        GameObject selectPanel, hudRoot, pausePanel, victoryPanel, bossRoot, crosshair, leaveButton;
        Text objective, gifts, timer, toast, big, prompt, controls, bossName, charName;
        RectTransform hpFill, meterFill, bossFill;
        float toastUntil, bigUntil;
        int promptFrame = -1;
        PlayerController player;

        public static HUD Create()
        {
            var canvas = UIFactory.ScreenCanvas("[HUD]", 10);
            var hud = canvas.gameObject.AddComponent<HUD>();
            hud.Build(canvas.transform);

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
            return hud;
        }

        // ------------------------------------------------------------------ public API

        public void ShowCharacterSelect(bool show)
        {
            selectPanel.SetActive(show);
            hudRoot.SetActive(!show);
        }

        public void BindPlayer(PlayerController p)
        {
            player = p;
            controls.text = p.Ability.ControlsHint + "\nWASD move · Shift sprint · Space jump · E interact · Esc pause";
            charName.text = p.Def.DisplayName.ToUpper();
            charName.color = p.Def.MenuColor;
        }

        public void SetObjective(string text) => objective.text = text;
        public void SetGifts(int n) => gifts.text = "GIFTS  " + n + " / 4";

        /// <summary>Seconds left, or negative to hide.</summary>
        public void SetTimer(float seconds)
        {
            timer.gameObject.SetActive(seconds >= 0f);
            if (seconds < 0f) return;
            int s = Mathf.CeilToInt(seconds);
            timer.text = (s / 60) + ":" + (s % 60).ToString("00");
            timer.color = seconds < 15f ? Color.red : Color.white;
        }

        /// <summary>name null = hide the boss bar.</summary>
        public void SetBoss(string name, float fraction)
        {
            bossRoot.SetActive(name != null);
            if (name == null) return;
            bossName.text = name;
            UIFactory.SetBar(bossFill, fraction);
        }

        public void Toast(string msg, float duration = 2f)
        {
            toast.text = msg;
            toastUntil = Time.unscaledTime + duration;
        }

        public void BigMessage(string msg, float duration = 2f)
        {
            big.text = msg;
            bigUntil = Time.unscaledTime + duration;
        }

        /// <summary>Call every frame while an interaction is available (portals, Santa...).</summary>
        public void RequestPrompt(string text)
        {
            prompt.text = text;
            promptFrame = Time.frameCount;
        }

        public void ShowPause(bool show, bool inLevel)
        {
            pausePanel.SetActive(show);
            leaveButton.SetActive(inLevel);
        }

        public void ShowVictory()
        {
            hudRoot.SetActive(false);
            victoryPanel.SetActive(true);
        }

        // ------------------------------------------------------------------ per frame

        void LateUpdate()
        {
            if (player)
            {
                UIFactory.SetBar(hpFill, player.Health.Fraction);
                float m = player.Ability.Meter;
                meterFill.parent.gameObject.SetActive(m >= 0f);
                if (m >= 0f) UIFactory.SetBar(meterFill, m);
                crosshair.SetActive(player.Ability.UsesCrosshair);
            }
            float now = Time.unscaledTime;
            toast.enabled = now < toastUntil;
            big.enabled = now < bigUntil;
            prompt.enabled = promptFrame == Time.frameCount;
        }

        // ------------------------------------------------------------------ build

        void Build(Transform root)
        {
            BuildHud(root);
            BuildSelect(root);
            BuildPause(root);
            BuildVictory(root);
            big = UIFactory.Label(root, "BigMessage", "", 72, TextAnchor.MiddleCenter, Palette.GiftGold,
                new Vector2(0, 0.55f), new Vector2(1, 0.8f));
            big.enabled = false;
        }

        void BuildHud(Transform root)
        {
            hudRoot = UIFactory.Rect(root, "HUD", Vector2.zero, Vector2.one).gameObject;
            var t = hudRoot.transform;

            // top-left: character + health + ability meter
            charName = UIFactory.Label(t, "CharName", "", 30, TextAnchor.UpperLeft, Color.white, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -70), new Vector2(600, -20));
            hpFill = UIFactory.Bar(t, "HP", new Color(0, 0, 0, 0.6f), new Color(0.3f, 0.9f, 0.35f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -110), new Vector2(430, -78));
            meterFill = UIFactory.Bar(t, "Meter", new Color(0, 0, 0, 0.6f), Palette.NeonCyan, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -132), new Vector2(330, -116));
            gifts = UIFactory.Label(t, "Gifts", "GIFTS  0 / 4", 36, TextAnchor.UpperLeft, Palette.GiftGold, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -190), new Vector2(600, -140));

            // top-center: objective, boss
            objective = UIFactory.Label(t, "Objective", "", 30, TextAnchor.UpperCenter, Color.white, new Vector2(0.2f, 1), new Vector2(0.8f, 1), new Vector2(0, -80), new Vector2(0, -20));
            bossRoot = UIFactory.Rect(t, "Boss", new Vector2(0.25f, 1), new Vector2(0.75f, 1), new Vector2(0, -170), new Vector2(0, -95)).gameObject;
            bossName = UIFactory.Label(bossRoot.transform, "BossName", "", 30, TextAnchor.UpperCenter, Palette.GrinchGreen, new Vector2(0, 0.5f), Vector2.one);
            bossFill = UIFactory.Bar(bossRoot.transform, "BossBar", new Color(0, 0, 0, 0.7f), new Color(0.85f, 0.15f, 0.15f), Vector2.zero, new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);
            bossRoot.SetActive(false);

            // top-right: timer
            timer = UIFactory.Label(t, "Timer", "", 56, TextAnchor.UpperRight, Color.white, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-330, -100), new Vector2(-30, -20));
            timer.gameObject.SetActive(false);

            // center
            crosshair = UIFactory.Label(t, "Crosshair", "+", 48, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, -30), new Vector2(30, 30)).gameObject;
            prompt = UIFactory.Label(t, "Prompt", "", 36, TextAnchor.MiddleCenter, Color.white, new Vector2(0.25f, 0.3f), new Vector2(0.75f, 0.38f));
            toast = UIFactory.Label(t, "Toast", "", 30, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.7f), new Vector2(0.15f, 0.18f), new Vector2(0.85f, 0.26f));

            // bottom-right: controls
            controls = UIFactory.Label(t, "Controls", "", 22, TextAnchor.LowerRight, new Color(1, 1, 1, 0.85f), new Vector2(0.55f, 0), new Vector2(1, 0.2f), new Vector2(0, 20), new Vector2(-30, 0));
            hudRoot.SetActive(false);
        }

        void BuildSelect(Transform root)
        {
            var bg = UIFactory.Panel(root, "CharacterSelect", Vector2.zero, Vector2.one, new Color(0.05f, 0.03f, 0.1f, 0.92f));
            selectPanel = bg.gameObject;
            var t = bg.transform;
            UIFactory.Label(t, "Title", "SANTA CHAOS", 110, TextAnchor.MiddleCenter, Palette.SantaRed, new Vector2(0, 0.8f), new Vector2(1, 0.95f));
            UIFactory.Label(t, "Lore", "Santa lost ALL the gifts across town. He needs them for one very special person.\nFind the 4 gifts. Pick your fighter:",
                30, TextAnchor.MiddleCenter, Color.white, new Vector2(0.1f, 0.68f), new Vector2(0.9f, 0.8f));

            var roster = CharacterRoster.All;
            for (int i = 0; i < roster.Length; i++)
            {
                var def = roster[i];
                float x0 = 0.06f + i * 0.225f;
                var card = UIFactory.Panel(t, "Card_" + def.Type, new Vector2(x0, 0.15f), new Vector2(x0 + 0.2f, 0.64f), new Color(0.12f, 0.1f, 0.18f, 1f));
                UIFactory.Panel(card.transform, "Header", new Vector2(0, 0.82f), Vector2.one, def.MenuColor);
                UIFactory.Label(card.transform, "Key", "[" + (i + 1) + "]", 40, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 0.82f), Vector2.one);
                UIFactory.Label(card.transform, "Name", def.DisplayName, 36, TextAnchor.MiddleCenter, def.MenuColor, new Vector2(0.05f, 0.6f), new Vector2(0.95f, 0.8f));
                UIFactory.Label(card.transform, "Blurb", def.Blurb, 26, TextAnchor.UpperCenter, Color.white, new Vector2(0.07f, 0.25f), new Vector2(0.93f, 0.58f));
                var type = def.Type;
                UIFactory.Button(card.transform, "Pick", "PLAY", def.MenuColor * 0.8f, () => GameManager.I.SelectCharacter(type),
                    new Vector2(0.1f, 0.04f), new Vector2(0.9f, 0.2f));
            }
            UIFactory.Label(t, "Hint", "Click the game to capture the mouse · Esc to pause · F1-F4 jump to a level (dev builds)",
                22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f), new Vector2(0, 0.03f), new Vector2(1, 0.1f));
        }

        void BuildPause(Transform root)
        {
            var bg = UIFactory.Panel(root, "Pause", Vector2.zero, Vector2.one, new Color(0, 0, 0, 0.75f));
            pausePanel = bg.gameObject;
            var t = bg.transform;
            UIFactory.Label(t, "Title", "PAUSED", 90, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 0.65f), new Vector2(1, 0.85f));
            UIFactory.Button(t, "Resume", "RESUME", new Color(0.2f, 0.6f, 0.3f), () => GameManager.I.SetPaused(false),
                new Vector2(0.38f, 0.5f), new Vector2(0.62f, 0.58f));
            leaveButton = UIFactory.Button(t, "Leave", "LEAVE LEVEL", new Color(0.6f, 0.4f, 0.1f), () =>
            {
                GameManager.I.SetPaused(false);
                GameManager.I.ExitLevel();
            }, new Vector2(0.38f, 0.4f), new Vector2(0.62f, 0.48f)).gameObject;
            UIFactory.Button(t, "Restart", "RESTART GAME", new Color(0.6f, 0.15f, 0.15f), () => GameManager.I.RestartGame(),
                new Vector2(0.38f, 0.3f), new Vector2(0.62f, 0.38f));
            pausePanel.SetActive(false);
        }

        void BuildVictory(Transform root)
        {
            var bg = UIFactory.Panel(root, "Victory", Vector2.zero, Vector2.one, new Color(0.05f, 0.1f, 0.05f, 0.9f));
            victoryPanel = bg.gameObject;
            var t = bg.transform;
            UIFactory.Label(t, "Title", "MERRY CHAOSMAS!", 100, TextAnchor.MiddleCenter, Palette.GiftGold, new Vector2(0, 0.6f), new Vector2(1, 0.85f));
            UIFactory.Label(t, "Body", "All 4 gifts delivered. Santa is crying. The special someone got their present.\nThe Grinch has been ratioed.",
                34, TextAnchor.MiddleCenter, Color.white, new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.6f));
            UIFactory.Button(t, "Again", "PLAY AGAIN", Palette.SantaRed, () => GameManager.I.RestartGame(),
                new Vector2(0.38f, 0.25f), new Vector2(0.62f, 0.34f));
            victoryPanel.SetActive(false);
        }
    }
}
