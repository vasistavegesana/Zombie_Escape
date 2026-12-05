using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ZombieEscape
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private int maximumHealth = 3;

        private static readonly Color Bone = new Color(0.91f, 0.89f, 0.82f);
        private static readonly Color Blood = new Color(0.95f, 0.28f, 0.26f);
        private static readonly Color Evacuation = new Color(0.28f, 0.82f, 0.55f);
        private static readonly Color Amber = new Color(0.94f, 0.67f, 0.30f);
        private const int FinalLevel = 5;
        private static readonly string[] SectorNames =
        {
            "", "ABANDONED OFFICES", "NIGHT LOADING BAY", "TRANSIT TERMINAL",
            "TREATMENT PLANT", "QUARANTINE CHECKPOINT"
        };
        private static readonly string[] Destinations =
        {
            "", "OFFICE EXIT", "BAY EXIT", "TERMINAL EXIT", "PLANT EXIT", "EVACUATION"
        };

        private readonly HashSet<string> collectedKeys = new HashSet<string>();
        private PrototypeBootstrap bootstrap;
        private GamePhase phase = GamePhase.MainMenu;
        private CharacterType selectedCharacter = CharacterType.Survivor;
        private int currentHealth;
        private int currentLevel = 1;
        private bool gateOpened;
        private int supplies;
        private int zombiesDefeated;
        private string message = "Find the security key and reach the exit.";
        private float messageUntil;
        private float damageFlashUntil;
        private Font displayFont;
        private Font bodyFont;
        private Font monoFont;
        private enum TitlePage { Home, Instructions, Credits }
        private TitlePage titlePage;
        private bool showZombieStates;
        private float safeUntil;

        public bool IsGameplayActive => phase == GamePhase.Playing;
        public bool IsGameOver => phase == GamePhase.Won || phase == GamePhase.Lost;
        public CharacterType SelectedCharacter => selectedCharacter;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            currentHealth = maximumHealth;
            InitializeFonts();
        }

        private void InitializeFonts()
        {
            displayFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Avenir Next Condensed", "Arial Narrow", "Helvetica Neue" }, 64);
            bodyFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Avenir Next", "Helvetica Neue", "Arial" }, 32);
            monoFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Menlo", "SF Mono", "Courier New" }, 24);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Configure(PrototypeBootstrap levelBuilder)
        {
            bootstrap = levelBuilder;
        }

        public void PrepareMainMenu()
        {
            phase = GamePhase.MainMenu;
            titlePage = TitlePage.Home;
            Time.timeScale = 0f;
            ApplySelectedCharacter();
        }

        private void Update()
        {
            if (phase == GamePhase.MainMenu)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) titlePage = TitlePage.Home;
                if (Input.GetKeyDown(KeyCode.H)) titlePage = TitlePage.Instructions;
                if (Input.GetKeyDown(KeyCode.C)) titlePage = TitlePage.Credits;
                if (titlePage != TitlePage.Home) return;
                if (Input.GetKeyDown(KeyCode.Alpha1)) SelectCharacter(CharacterType.Survivor);
                if (Input.GetKeyDown(KeyCode.Alpha2)) SelectCharacter(CharacterType.Scout);
                if (Input.GetKeyDown(KeyCode.Alpha3)) SelectCharacter(CharacterType.Guardian);
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) StartGame();
            }

            if (IsGameplayActive && Input.GetKeyDown(KeyCode.F1)) showZombieStates = !showZombieStates;

            if (Input.GetKeyDown(KeyCode.P))
            {
                string screenshotPath = Path.Combine(Application.persistentDataPath, "ZombieEscape.png");
                ScreenCapture.CaptureScreenshot(screenshotPath);
                ShowMessage("Screenshot saved.", 2f);
            }

            if (IsGameOver && Input.GetKeyDown(KeyCode.R))
            {
                ReturnToMenu();
            }
        }

        public void SelectCharacter(CharacterType characterType)
        {
            selectedCharacter = characterType;
            ApplySelectedCharacter();
        }

        private void ApplySelectedCharacter()
        {
            PlayerController2D player = FindFirstObjectByType<PlayerController2D>();
            if (player != null)
            {
                player.ApplyCharacter(selectedCharacter);
            }
        }

        public void StartGame()
        {
            ResetRun();
            phase = GamePhase.Playing;
            Time.timeScale = 1f;
            bootstrap.BuildLevel(currentLevel);
            ApplySelectedCharacter();
            ShowMessage($"SECTOR {currentLevel}: Find the keycard and reach the exit.", 5f);
        }

        public void ReturnToMenu()
        {
            ResetRun();
            bootstrap.BuildLevel(currentLevel);
            PrepareMainMenu();
        }

        private void ResetRun()
        {
            currentLevel = 1;
            supplies = 0;
            zombiesDefeated = 0;
            ResetSector();
        }

        private void ResetSector()
        {
            currentHealth = maximumHealth;
            collectedKeys.Clear();
            gateOpened = false;
            safeUntil = Time.time;
        }

        public void Collect(PickupType type, string itemId, int amount)
        {
            if (!IsGameplayActive)
            {
                return;
            }

            switch (type)
            {
                case PickupType.Key:
                    collectedKeys.Add(itemId);
                    ShowMessage("SECURITY KEY COLLECTED - the red door is ready.");
                    break;
                case PickupType.Health:
                    int previousHealth = currentHealth;
                    currentHealth = Mathf.Min(maximumHealth, currentHealth + amount);
                    ShowMessage($"Health restored: {previousHealth} -> {currentHealth}.");
                    break;
                case PickupType.Supplies:
                    supplies += amount;
                    ShowMessage($"Supplies recovered: {supplies}. Collect them for a better extraction score.");
                    break;
            }
        }

        public bool HasKey(string keyId)
        {
            return collectedKeys.Contains(keyId);
        }

        public void NotifyGateOpened()
        {
            gateOpened = true;
            ShowMessage("Gate unlocked. Head to the green exit.");
        }

        public void DamagePlayer(int amount)
        {
            if (!IsGameplayActive || Time.time < safeUntil)
            {
                return;
            }

            currentHealth = Mathf.Max(0, currentHealth - 1);
            safeUntil = Time.time + 0.65f;
            damageFlashUntil = Time.unscaledTime + 0.22f;
            ShowMessage($"ZOMBIE HIT! Health remaining: {currentHealth}/{maximumHealth}.", 2.2f);

            if (currentHealth <= 0)
            {
                phase = GamePhase.Lost;
                Time.timeScale = 0f;
            }
        }

        public void RecordZombieDefeat()
        {
            zombiesDefeated++;
            ShowMessage($"Zombie defeated! Total: {zombiesDefeated}.");
        }

        public void ReachExit()
        {
            if (!IsGameplayActive || !HasKey("ExitKey"))
            {
                return;
            }

            if (currentLevel < FinalLevel)
            {
                currentLevel++;
                ResetSector();
                bootstrap.BuildLevel(currentLevel);
                ApplySelectedCharacter();
                ShowMessage($"SECTOR {currentLevel}: {SectorNames[currentLevel]}. Find the keycard.", 5f);
                return;
            }

            phase = GamePhase.Won;
            Time.timeScale = 0f;
        }

        public void ShowMessage(string text, float seconds = 3f)
        {
            message = text;
            messageUntil = Time.unscaledTime + seconds;
        }

        private string CharacterName()
        {
            switch (selectedCharacter)
            {
                case CharacterType.Scout: return "SCOUT";
                case CharacterType.Guardian: return "GUARDIAN";
                default: return "SURVIVOR";
            }
        }

        private void OnGUI()
        {
            if (IsGameplayActive && showZombieStates) bootstrap.DrawZombieStates();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float offsetX = (Screen.width - 1280f * scale) * 0.5f;
            float offsetY = (Screen.height - 720f * scale) * 0.5f;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0f), Quaternion.identity,
                new Vector3(scale, scale, 1f));

            if (phase == GamePhase.MainMenu)
            {
                if (titlePage == TitlePage.Home) DrawMainMenu();
                else DrawTitlePage();
            }
            else
            {
                DrawHud();
                if (phase == GamePhase.Won || phase == GamePhase.Lost)
                {
                    DrawResult();
                }
            }

            GUI.matrix = previousMatrix;
        }

        private void DrawMainMenu()
        {
            DrawBackdrop(Blood);

            DrawTextShadow(new Rect(68, 90, 800, 96), "ZOMBIE", 76, Bone,
                TextAnchor.MiddleLeft, displayFont, 4f);
            DrawTextShadow(new Rect(68, 155, 800, 96), "ESCAPE", 76, Blood,
                TextAnchor.MiddleLeft, displayFont, 4f);
            DrawPanel(new Rect(760, 88, 452, 170), Amber, 0.78f);
            DrawText(new Rect(790, 112, 390, 24), "MISSION BRIEF", 14, Amber,
                TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            DrawText(new Rect(790, 145, 382, 72),
                "Find a keycard in each sector. Survive five locations and reach the final evacuation point.",
                17, Bone, TextAnchor.UpperLeft, FontStyle.Normal, bodyFont);
            DrawText(new Rect(70, 317, 1140, 30), "SELECT YOUR SURVIVOR", 18, Bone,
                TextAnchor.MiddleLeft, FontStyle.Bold, displayFont);

            DrawCharacterCard(new Rect(70, 358, 350, 190), CharacterType.Survivor,
                "01", "SURVIVOR", "Reliable movement and reach", Evacuation, 0.68f, 0.66f);
            DrawCharacterCard(new Rect(465, 358, 350, 190), CharacterType.Scout,
                "02", "SCOUT", "Fast movement, precise strike", Amber, 0.94f, 0.52f);
            DrawCharacterCard(new Rect(860, 358, 350, 190), CharacterType.Guardian,
                "03", "GUARDIAN", "Slower movement, wider strike", Blood, 0.48f, 0.94f);

            Rect startButton = new Rect(70, 586, 480, 72);
            if (DrawButton(startButton, "BEGIN EVACUATION", "ENTER", Evacuation))
            {
                StartGame();
            }

            if (DrawButton(new Rect(585, 586, 310, 72), "HOW TO PLAY", "H", Amber)) titlePage = TitlePage.Instructions;
            if (DrawButton(new Rect(920, 586, 290, 72), "CREDITS", "C", Bone)) titlePage = TitlePage.Credits;
        }

        private void DrawTitlePage()
        {
            bool instructions = titlePage == TitlePage.Instructions;
            DrawBackdrop(Blood);
            DrawPanel(new Rect(155, 65, 970, 590), Amber, 0.95f);
            DrawText(new Rect(205, 105, 870, 70), instructions ? "HOW TO PLAY" : "CREDITS", 48,
                Bone, TextAnchor.MiddleLeft, FontStyle.Bold, displayFont);

            if (instructions)
            {
                DrawInfoRow(203, "OBJECTIVE", "Find the red keycard, open the security door, and enter the green exit. Repeat across five sectors.");
                DrawInfoRow(280, "CONTROLS", "Use WASD or arrow keys to move and face a direction. Press Space to strike in front of you.");
                DrawInfoRow(357, "SURVIVAL", "Three hits end the run. Green medkits restore one unit. Yellow supplies improve your extraction score.");
                DrawInfoRow(434, "STRATEGY", "Scout outruns threats. Guardian has the widest strike. Break line of sight behind solid cover to lose a chase.");
                DrawInfoRow(511, "DEMO", "Press F1 during play to show zombie states. Press R at the result screen to return to the title.");
            }
            else
            {
                DrawInfoRow(211, "TEAM", "Vasista Vegesana, Chand, and Qi");
                DrawInfoRow(289, "SPRITES", "Character, infected, and keycard illustrations generated for this project with OpenAI image generation.");
                DrawInfoRow(367, "WORLD & UI", "Level geometry, interface, and markers built with Unity primitives and C#.");
                DrawInfoRow(445, "TOOLS", "Unity 6.5, C#, GitHub, and OpenAI Codex.");
            }

            if (DrawButton(new Rect(205, 583, 345, 49), "BACK TO TITLE", "ESC", Evacuation)) titlePage = TitlePage.Home;
        }

        private void DrawInfoRow(int y, string label, string details)
        {
            DrawText(new Rect(205, y, 155, 52), label, 14,
                Amber, TextAnchor.UpperLeft, FontStyle.Bold, monoFont);
            DrawText(new Rect(370, y, 700, 58), details, 19,
                Bone, TextAnchor.UpperLeft, FontStyle.Normal, bodyFont);
        }

        private void DrawCharacterCard(Rect rect, CharacterType type, string number, string name,
            string description, Color accent, float speed, float reach)
        {
            bool selected = selectedCharacter == type;
            bool hovered = rect.Contains(Event.current.mousePosition);
            Color panelColor = selected
                ? new Color(accent.r * 0.15f, accent.g * 0.15f, accent.b * 0.15f, 0.98f)
                : hovered ? new Color(0.11f, 0.095f, 0.085f, 0.98f) : new Color(0.065f, 0.057f, 0.053f, 0.96f);

            FillRect(new Rect(rect.x + 5, rect.y + 7, rect.width, rect.height), new Color(0f, 0f, 0f, 0.38f));
            FillRect(rect, panelColor);
            StrokeRect(rect, selected ? accent : new Color(0.26f, 0.23f, 0.20f), selected ? 2f : 1f);
            FillRect(new Rect(rect.x, rect.y, selected ? 86f : 42f, 4f), accent);

            DrawText(new Rect(rect.x + 20, rect.y + 18, 42, 28), number, 14, accent,
                TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            DrawText(new Rect(rect.x + 66, rect.y + 17, rect.width - 86, 31), name, 26, Bone,
                TextAnchor.MiddleLeft, FontStyle.Bold, displayFont);
            DrawText(new Rect(rect.x + 20, rect.y + 67, rect.width - 40, 40), description, 16,
                new Color(0.79f, 0.78f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Normal, bodyFont);

            DrawStat(new Rect(rect.x + 20, rect.y + 126, 145, 18), "SPEED", speed, accent);
            DrawStat(new Rect(rect.x + 185, rect.y + 126, 145, 18), "REACH", reach, accent);

            if (selected)
            {
                DrawText(new Rect(rect.x + 20, rect.y + 157, rect.width - 40, 20), "●  ACTIVE OPERATIVE", 11,
                    Bone, TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            }

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                SelectCharacter(type);
            }
        }

        private void DrawHud()
        {
            Color accent = currentLevel == 1 || currentLevel == 4 ? Evacuation
                : currentLevel == 2 || currentLevel == 5 ? Amber : Blood;
            bool hasKey = HasKey("ExitKey");

            // Keep the HUD in the strip above the map.
            FillRect(new Rect(0, 0, 1280, 151), new Color(0.025f, 0.021f, 0.022f, 1f));
            FillRect(new Rect(0, 149, 1280, 2), new Color(accent.r, accent.g, accent.b, 0.5f));

            if (Time.unscaledTime < damageFlashUntil)
            {
                FillRect(new Rect(0, 0, 1280, 720), new Color(0.8f, 0.015f, 0.025f, 0.25f));
                StrokeRect(new Rect(5, 5, 1270, 710), new Color(1f, 0.08f, 0.1f, 0.8f), 5f);
            }

            DrawHealthPanel(accent);
            DrawObjectivePanel(accent, hasKey);
            DrawStatusPanel(accent, hasKey);
        }

        private void DrawHealthPanel(Color accent)
        {
            DrawPanel(new Rect(20, 16, 320, 120), accent, 0.96f);
            DrawText(new Rect(42, 28, 276, 20), $"OPERATIVE  //  {CharacterName()}", 11, accent,
                TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            DrawText(new Rect(42, 54, 210, 28), "VITAL STATUS", 21, Bone,
                TextAnchor.MiddleLeft, FontStyle.Bold, displayFont);
            DrawText(new Rect(260, 54, 58, 28), $"{currentHealth}/{maximumHealth}", 19,
                currentHealth == 1 ? Blood : Bone,
                TextAnchor.MiddleRight, FontStyle.Bold, monoFont);

            for (int i = 0; i < maximumHealth; i++)
            {
                float segmentWidth = 276f / maximumHealth - 8f;
                Rect healthRect = new Rect(42 + i * (segmentWidth + 8f), 96, segmentWidth, 17);
                bool active = i < currentHealth;
                FillRect(healthRect, active ? Blood : new Color(0.13f, 0.17f, 0.19f));
                FillRect(new Rect(healthRect.x + 4, healthRect.y + 4, healthRect.width - 8, 2),
                    active ? new Color(1f, 0.56f, 0.58f, 0.75f) : new Color(0.28f, 0.32f, 0.34f));
                StrokeRect(healthRect, active ? new Color(1f, 0.3f, 0.35f) : new Color(0.22f, 0.28f, 0.3f), 1f);
            }
        }

        private void DrawObjectivePanel(Color accent, bool hasKey)
        {
            string objective = !hasKey ? "FIND THE SECURITY KEY"
                : gateOpened ? $"REACH {Destinations[currentLevel]}" : "UNLOCK THE RED GATE";
            string hint = !hasKey ? "Follow the red beacon to the keycard"
                : gateOpened ? "Enter the green exit zone" : "Touch the red gate to unlock it";

            DrawPanel(new Rect(354, 16, 548, 120), accent, 0.96f);
            DrawText(new Rect(376, 28, 335, 18), $"SECTOR 0{currentLevel} / 0{FinalLevel}  //  {SectorNames[currentLevel]}", 11, accent,
                TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            for (int stage = 1; stage <= FinalLevel; stage++)
            {
                FillRect(new Rect(724 + (stage - 1) * 32, 34, 24, 5),
                    stage <= currentLevel ? accent : new Color(0.18f, 0.25f, 0.27f));
            }
            DrawText(new Rect(376, 50, 500, 31), objective, 23, Bone,
                TextAnchor.MiddleLeft, FontStyle.Bold, displayFont);

            if (Time.unscaledTime < messageUntil)
            {
                FillRect(new Rect(376, 88, 504, 36), new Color(0.10f, 0.085f, 0.075f, 0.95f));
                FillRect(new Rect(376, 88, 3, 36), accent);
                DrawText(new Rect(388, 91, 482, 30), message, 12, Bone,
                    TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            }
            else
            {
                DrawText(new Rect(376, 91, 500, 23), hint,
                    12, new Color(0.79f, 0.78f, 0.72f), TextAnchor.MiddleLeft, FontStyle.Normal, bodyFont);
            }
        }

        private void DrawStatusPanel(Color accent, bool hasKey)
        {
            DrawPanel(new Rect(916, 16, 344, 120), accent, 0.96f);
            DrawHudDatum(new Rect(938, 29, 120, 44), "KEYCARD", hasKey ? "SECURED" : "MISSING",
                hasKey ? Evacuation : Blood);
            DrawHudDatum(new Rect(1064, 29, 80, 44), "SUPPLIES", supplies.ToString("00"), Bone);
            DrawHudDatum(new Rect(1154, 29, 88, 44), "DEFEATED", zombiesDefeated.ToString("00"), Bone);
            FillRect(new Rect(938, 82, 300, 1), new Color(accent.r, accent.g, accent.b, 0.25f));
            DrawText(new Rect(938, 93, 300, 23), "WASD / ARROWS  MOVE  •  SPACE  ATTACK", 10,
                Bone, TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
        }

        private void DrawResult()
        {
            bool won = phase == GamePhase.Won;
            Color accent = won ? Evacuation : Blood;
            FillRect(new Rect(0, 0, 1280, 720), new Color(0.025f, 0.021f, 0.022f, 0.94f));

            for (int i = 0; i < 10; i++)
            {
                FillRect(new Rect(0, 32 + i * 70, 1280, 1), new Color(accent.r, accent.g, accent.b, 0.045f));
            }

            DrawPanel(new Rect(300, 94, 680, 532), accent, 0.96f);
            DrawText(new Rect(340, 126, 600, 24), won ? "EVACUATION STATUS  //  CONFIRMED" : "VITAL STATUS  //  TERMINATED",
                12, accent, TextAnchor.MiddleCenter, FontStyle.Bold, monoFont);
            DrawTextShadow(new Rect(330, 169, 620, 100), won ? "EXTRACTED" : "OVERRUN", 65, Bone,
                TextAnchor.MiddleCenter, displayFont, 3f);
            DrawText(new Rect(360, 273, 560, 48),
                won ? "All five sectors cleared. You made it beyond the quarantine line."
                    : "All three vital units were lost to the infected.",
                18, Bone, TextAnchor.MiddleCenter, FontStyle.Normal, bodyFont);

            FillRect(new Rect(370, 344, 540, 1), new Color(accent.r, accent.g, accent.b, 0.35f));
            DrawResultStat(new Rect(380, 365, 150, 64), "SECTOR", currentLevel.ToString("00"), accent);
            DrawResultStat(new Rect(565, 365, 150, 64), "SCORE", (supplies * 100 + zombiesDefeated * 50).ToString("000"), accent);
            DrawResultStat(new Rect(750, 365, 150, 64), "INFECTED", zombiesDefeated.ToString("00"), accent);

            Rect menuButton = new Rect(410, 469, 460, 68);
            if (DrawButton(menuButton, "RETURN TO COMMAND", "R", accent))
            {
                ReturnToMenu();
            }
            DrawText(new Rect(400, 558, 480, 22), "PRESS R TO RETURN TO THE MAIN MENU", 10,
                new Color(0.42f, 0.55f, 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold, monoFont);
        }

        private void DrawBackdrop(Color accent)
        {
            FillRect(new Rect(0, 0, 1280, 720), new Color(0.025f, 0.021f, 0.022f, 0.99f));
            FillRect(new Rect(0, 0, 18, 720), accent);
            FillRect(new Rect(18, 0, 3, 720), new Color(accent.r, accent.g, accent.b, 0.18f));

            for (int x = 65; x < 1280; x += 64)
            {
                FillRect(new Rect(x, 0, 1, 720), new Color(accent.r, accent.g, accent.b, 0.035f));
            }
            for (int y = 40; y < 720; y += 64)
            {
                FillRect(new Rect(0, y, 1280, 1), new Color(accent.r, accent.g, accent.b, 0.035f));
            }

            FillRect(new Rect(0, 692, 1280, 28), new Color(0f, 0f, 0f, 0.32f));
        }

        private void DrawPanel(Rect rect, Color accent, float opacity)
        {
            FillRect(new Rect(rect.x + 6, rect.y + 8, rect.width, rect.height), new Color(0f, 0f, 0f, 0.34f));
            FillRect(rect, new Color(0.052f, 0.048f, 0.045f, opacity));
            StrokeRect(rect, new Color(accent.r, accent.g, accent.b, 0.28f), 1f);
            FillRect(new Rect(rect.x, rect.y, 4, 28), accent);
            FillRect(new Rect(rect.x, rect.y, 34, 2), accent);
            FillRect(new Rect(rect.xMax - 18, rect.yMax - 2, 18, 2), new Color(accent.r, accent.g, accent.b, 0.6f));
        }

        private bool DrawButton(Rect rect, string label, string shortcut, Color accent)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            FillRect(new Rect(rect.x + 6, rect.y + 7, rect.width, rect.height), new Color(0f, 0f, 0f, 0.46f));
            FillRect(rect, hovered ? Color.Lerp(accent, Color.white, 0.12f) : accent);
            FillRect(new Rect(rect.x, rect.y, 8, rect.height), Color.white);
            DrawText(new Rect(rect.x + 32, rect.y, rect.width - 112, rect.height), label, 21,
                new Color(0.015f, 0.04f, 0.04f), TextAnchor.MiddleLeft, FontStyle.Bold, displayFont);
            DrawText(new Rect(rect.xMax - 82, rect.y, 58, rect.height), $"[{shortcut}]", 12,
                new Color(0.08f, 0.07f, 0.06f), TextAnchor.MiddleRight, FontStyle.Bold, monoFont);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawStat(Rect rect, string label, float value, Color accent)
        {
            DrawText(new Rect(rect.x, rect.y - 14, rect.width, 14), label, 9,
                new Color(0.48f, 0.58f, 0.61f), TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            FillRect(new Rect(rect.x, rect.y + 5, rect.width, 4), new Color(0.14f, 0.19f, 0.21f));
            FillRect(new Rect(rect.x, rect.y + 5, rect.width * value, 4), accent);
        }

        private void DrawHudDatum(Rect rect, string label, string value, Color color)
        {
            DrawText(new Rect(rect.x, rect.y, rect.width, 15), label, 9, new Color(0.48f, 0.59f, 0.62f),
                TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
            DrawText(new Rect(rect.x, rect.y + 17, rect.width, 24), value, 15, color,
                TextAnchor.MiddleLeft, FontStyle.Bold, monoFont);
        }

        private void DrawResultStat(Rect rect, string label, string value, Color accent)
        {
            DrawText(new Rect(rect.x, rect.y, rect.width, 20), label, 10,
                new Color(0.48f, 0.6f, 0.63f), TextAnchor.MiddleCenter, FontStyle.Bold, monoFont);
            DrawText(new Rect(rect.x, rect.y + 21, rect.width, 40), value, 28, accent,
                TextAnchor.MiddleCenter, FontStyle.Bold, displayFont);
        }

        private void DrawText(Rect rect, string text, int size, Color color, TextAnchor alignment,
            FontStyle fontStyle, Font font)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = size,
                alignment = alignment,
                fontStyle = fontStyle,
                wordWrap = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0)
            };
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        private void DrawTextShadow(Rect rect, string text, int size, Color color, TextAnchor alignment,
            Font font, float shadowOffset)
        {
            Rect shadow = new Rect(rect.x + shadowOffset, rect.y + shadowOffset, rect.width, rect.height);
            DrawText(shadow, text, size, new Color(0f, 0f, 0f, 0.72f), alignment, FontStyle.Bold, font);
            DrawText(rect, text, size, color, alignment, FontStyle.Bold, font);
        }

        private void StrokeRect(Rect rect, Color color, float thickness)
        {
            FillRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            FillRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            FillRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            FillRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        private void FillRect(Rect rect, Color color)
        {
            Color oldColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = oldColor;
        }
    }
}
