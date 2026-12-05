using UnityEngine;

namespace ZombieEscape
{
    public class PrototypeBootstrap : MonoBehaviour
    {
        private Sprite squareSprite;
        private Sprite survivorSprite;
        private Sprite scoutSprite;
        private Sprite guardianSprite;
        private Sprite zombieSprite;
        private Sprite keycardSprite;
        private GameObject levelRoot;
        private GameManager gameManager;
        private Camera gameCamera;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            squareSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                new Vector2(0.5f, 0.5f), 1f);
            LoadArtSprites();

            CreateCamera();
            gameManager = new GameObject("Game Manager").AddComponent<GameManager>();
            gameManager.Configure(this);
            BuildLevel(1);
            gameManager.PrepareMainMenu();
        }

        private void LoadArtSprites()
        {
            survivorSprite = LoadSprite("Sprites/player-survivor", 300f);
            scoutSprite = LoadSprite("Sprites/player-scout", 300f);
            guardianSprite = LoadSprite("Sprites/player-guardian", 300f);
            zombieSprite = LoadSprite("Sprites/zombie-infected", 300f);
            keycardSprite = LoadSprite("Sprites/security-keycard", 300f);
        }

        private Sprite LoadSprite(string resourcePath, float pixelsPerUnit)
        {
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                Debug.LogWarning($"Could not load game art at Resources/{resourcePath}.");
                return null;
            }

            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.Tight);
        }

        public void BuildLevel(int levelNumber)
        {
            if (levelRoot != null)
            {
                levelRoot.SetActive(false);
                Destroy(levelRoot);
            }

            levelRoot = new GameObject($"Level {levelNumber}");
            CreateBoundaries(levelNumber);

            switch (levelNumber)
            {
                case 5: CreateLevelFive(); break;
                case 4: CreateLevelFour(); break;
                case 3: CreateLevelThree(); break;
                case 2: CreateLevelTwoEnvironment(); CreateLevelTwoGameplay(); break;
                default: CreateLevelOneEnvironment(); CreateLevelOneGameplay(); break;
            }

            WorldDecomposer2D decomposer = new GameObject("World Decomposer").AddComponent<WorldDecomposer2D>();
            decomposer.transform.SetParent(levelRoot.transform);
            decomposer.Configure(new Vector2(-13f, -7f), new Vector2(26f, 14f), 0.5f);
        }

        private void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            gameCamera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera.orthographic = true;
            gameCamera.backgroundColor = new Color(0.012f, 0.018f, 0.028f);
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            FitCamera();
        }

        private void LateUpdate() => FitCamera();

        private void FitCamera()
        {
            // Match the UI's scaled canvas and leave its top 151 units for the HUD.
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float width = 1280f * scale;
            float height = 569f * scale;
            gameCamera.pixelRect = new Rect((Screen.width - width) / 2f, (Screen.height - 720f * scale) / 2f,
                width, height);
            gameCamera.aspect = width / height;
            gameCamera.orthographicSize = Mathf.Max(7.6f, 13.6f / gameCamera.aspect);
        }

        private void CreateBoundaries(int levelNumber)
        {
            Color floor = levelNumber == 1 ? new Color(0.09f, 0.12f, 0.15f)
                : levelNumber == 4 ? new Color(0.07f, 0.13f, 0.11f)
                : levelNumber == 5 ? new Color(0.14f, 0.10f, 0.10f)
                : new Color(0.075f, 0.085f, 0.12f);
            Color wall = levelNumber == 1 ? new Color(0.25f, 0.31f, 0.36f)
                : levelNumber == 4 ? new Color(0.19f, 0.31f, 0.26f)
                : levelNumber == 5 ? new Color(0.39f, 0.27f, 0.24f)
                : new Color(0.27f, 0.22f, 0.34f);
            CreateVisual("Floor", Vector2.zero, new Vector2(26f, 14f), floor, -10);

            CreateWall("North Wall", new Vector2(0f, 7f), new Vector2(26.6f, 0.5f), wall);
            CreateWall("South Wall", new Vector2(0f, -7f), new Vector2(26.6f, 0.5f), wall);
            CreateWall("West Wall", new Vector2(-13f, 0f), new Vector2(0.5f, 14.5f), wall);
            CreateWall("East Wall", new Vector2(13f, 0f), new Vector2(0.5f, 14.5f), wall);
        }

        private void CreateLevelOneEnvironment()
        {
            Color wall = new Color(0.25f, 0.31f, 0.36f);
            Color furniture = new Color(0.35f, 0.22f, 0.14f);
            Color glow = new Color(0.08f, 0.4f, 0.42f, 0.42f);

            CreateWall("Office Divider Lower", new Vector2(-3f, -4f), new Vector2(0.45f, 6f), wall);
            CreateWall("Office Divider Upper", new Vector2(-3f, 4f), new Vector2(0.45f, 6f), wall);
            CreateWall("Reception Desk", new Vector2(-9f, 1.8f), new Vector2(2.8f, 0.8f), furniture);
            CreateWall("File Cabinet", new Vector2(-7.2f, -2.5f), new Vector2(0.8f, 2.4f), furniture);
            CreateWall("Shelves A", new Vector2(2.2f, 3.5f), new Vector2(3.8f, 0.7f), furniture);
            CreateWall("Shelves B", new Vector2(5.8f, -3.8f), new Vector2(0.7f, 3.2f), furniture);
            CreateWall("Barricade", new Vector2(8.2f, 1f), new Vector2(3.2f, 0.65f), furniture);
            CreateVisual("Emergency Light A", new Vector2(-10.8f, 5.8f), new Vector2(2.2f, 0.22f), glow, -4);
            CreateVisual("Emergency Light B", new Vector2(9.8f, -5.8f), new Vector2(2.2f, 0.22f), glow, -4);
        }

        private void CreateLevelOneGameplay()
        {
            CreatePlayer(new Vector2(-10.5f, -5f));
            CreateDoor(new Vector2(-3f, 0f), new Vector2(0.65f, 2f));
            CreatePickup("Security Key", new Vector2(-9f, 3.7f), PickupType.Key, "ExitKey", 1,
                new Color(1f, 0.17f, 0.12f));
            CreatePickup("Health Pack", new Vector2(-5f, -5.3f), PickupType.Health, "Health", 1,
                new Color(0.18f, 1f, 0.35f));
            CreatePickup("Supplies", new Vector2(3f, -4.8f), PickupType.Supplies, "Supplies", 1,
                new Color(1f, 0.75f, 0.12f));
            CreatePickup("Supplies 2", new Vector2(9f, -2f), PickupType.Supplies, "Supplies", 1,
                new Color(1f, 0.75f, 0.12f));

            CreateZombie("Office Zombie", new Vector2(-5.3f, 3.7f), 1.9f, new Color(0.55f, 0.95f, 0.25f));
            CreateZombie("Hall Zombie", new Vector2(1.5f, -1.5f), 2.2f, new Color(0.45f, 0.85f, 0.2f));
            CreateZombie("Fast Zombie", new Vector2(8.2f, 3.3f), 2.8f, new Color(0.75f, 1f, 0.25f));
            CreateExit(new Vector2(11.2f, 5.2f));
        }

        private void CreateLevelTwoEnvironment()
        {
            Color wall = new Color(0.27f, 0.22f, 0.34f);
            Color crate = new Color(0.32f, 0.24f, 0.17f);
            Color hazard = new Color(0.75f, 0.48f, 0.08f);

            CreateWall("Bay Divider Lower", new Vector2(3f, -4.5f), new Vector2(0.45f, 5f), wall);
            CreateWall("Bay Divider Upper", new Vector2(3f, 3.5f), new Vector2(0.45f, 7f), wall);
            CreateWall("Cargo Stack A", new Vector2(-8.3f, 1.4f), new Vector2(3.3f, 0.85f), crate);
            CreateWall("Cargo Stack B", new Vector2(-5.3f, -3.6f), new Vector2(0.9f, 3.3f), crate);
            CreateWall("Cargo Stack C", new Vector2(-0.5f, 2.8f), new Vector2(3.4f, 0.8f), crate);
            CreateWall("Cargo Stack D", new Vector2(7.2f, 2.2f), new Vector2(0.8f, 3.2f), crate);
            CreateWall("Cargo Stack E", new Vector2(8.5f, -3.1f), new Vector2(3.5f, 0.8f), crate);
            CreateWall("Hazard Barrier A", new Vector2(-9f, -1.3f), new Vector2(2.4f, 0.28f), hazard);
            CreateWall("Hazard Barrier B", new Vector2(6.5f, 5f), new Vector2(2.4f, 0.28f), hazard);
        }

        private void CreateLevelTwoGameplay()
        {
            CreatePlayer(new Vector2(-10.5f, 5f));
            CreateDoor(new Vector2(3f, -1f), new Vector2(0.65f, 2f));
            CreatePickup("Final Security Key", new Vector2(-0.5f, -5f), PickupType.Key, "ExitKey", 1,
                new Color(1f, 0.12f, 0.2f));
            CreatePickup("Emergency Health", new Vector2(-10.5f, -4.8f), PickupType.Health, "Health", 1,
                new Color(0.18f, 1f, 0.35f));
            CreatePickup("Bay Supplies", new Vector2(5.4f, 5.2f), PickupType.Supplies, "Supplies", 2,
                new Color(1f, 0.75f, 0.12f));

            CreateZombie("Dock Zombie A", new Vector2(-7f, 4f), 2.25f, new Color(0.55f, 0.92f, 0.25f));
            CreateZombie("Dock Zombie B", new Vector2(-2.5f, 0f), 2.35f, new Color(0.45f, 0.85f, 0.2f));
            CreateZombie("Dock Zombie C", new Vector2(-1.8f, -4.3f), 2.5f, new Color(0.65f, 0.95f, 0.25f));
            CreateZombie("Dock Zombie D", new Vector2(6f, -1f), 2.6f, new Color(0.58f, 0.9f, 0.18f));
            CreateZombie("Dock Runner", new Vector2(10f, 3.7f), 3f, new Color(0.82f, 1f, 0.25f));
            CreateExit(new Vector2(11.2f, -5.2f));
        }

        private void CreateLevelThree()
        {
            Color steel = new Color(0.28f, 0.33f, 0.39f);
            CreateWall("West Checkpoint Wall", new Vector2(-2f, -4.2f), new Vector2(0.5f, 5.6f), steel);
            CreateWall("East Checkpoint Wall", new Vector2(-2f, 4.2f), new Vector2(0.5f, 5.6f), steel);
            CreateDoor(new Vector2(-2f, 0f), new Vector2(0.7f, 2.8f));
            CreateWall("Train Car", new Vector2(4.2f, 2.6f), new Vector2(7f, 1.6f), steel);
            CreateWall("Ticket Booth", new Vector2(-8.5f, 0f), new Vector2(1.6f, 3f), steel);
            CreateWall("Platform Barrier", new Vector2(5.5f, -3.2f), new Vector2(5.6f, 0.45f), steel);
            CreateWall("Signal Cabinet", new Vector2(9.5f, 0.6f), new Vector2(0.9f, 2.4f), steel);
            CreateWall("Platform Luggage", new Vector2(0.2f, -2.1f), new Vector2(1.4f, 0.7f), steel);
            CreatePlayer(new Vector2(-11f, -5f));
            CreateKey("Terminal Keycard", new Vector2(-7f, 4.8f));
            CreateHealth("Platform Medkit", new Vector2(3.5f, -4.8f));
            CreateSupplies("Booth Supplies", new Vector2(-5f, -4f));
            CreateSupplies("Platform Supplies", new Vector2(1f, 4.8f));
            CreateZombie("Booth Guard", new Vector2(-6f, 1.8f), 2.2f, Color.green);
            CreateZombie("Ticket Runner", new Vector2(-4.8f, -2f), 2.85f, Color.yellow);
            CreateZombie("Platform Infected", new Vector2(4f, -1.4f), 2.4f, Color.green);
            CreateZombie("Platform Runner", new Vector2(8.5f, -4.9f), 3f, Color.yellow);
            CreateZombie("Extraction Tracker", new Vector2(8.8f, 4.7f), 2.5f, new Color(0.55f, 0.6f, 1f), true);
            CreateZombie("Platform Sentry", new Vector2(6.7f, 0f), 2.45f, Color.green);
            CreateExit(new Vector2(11f, 5f));
        }

        private void CreateLevelFour()
        {
            Color concrete = new Color(0.19f, 0.31f, 0.26f);
            Color machinery = new Color(0.38f, 0.43f, 0.28f);

            // One gated channel; isolated machines leave broad routes on either side.
            CreateWall("Channel North", new Vector2(1.5f, 4f), new Vector2(0.55f, 6f), concrete);
            CreateWall("Channel South", new Vector2(1.5f, -4f), new Vector2(0.55f, 6f), concrete);
            CreateDoor(new Vector2(1.5f, 0f), new Vector2(0.7f, 2f));
            CreateWall("Filter Tank A", new Vector2(-8f, 1f), new Vector2(2.2f, 1.4f), machinery);
            CreateWall("Filter Tank B", new Vector2(-4.3f, -2.5f), new Vector2(2.3f, 1f), machinery);
            CreateWall("Pipe Rack", new Vector2(-1.8f, 3.2f), new Vector2(2.1f, 0.65f), concrete);
            CreateWall("Pump Station", new Vector2(5f, -3.7f), new Vector2(2.5f, 1.2f), machinery);
            CreateWall("Treatment Tank", new Vector2(7.7f, 2.5f), new Vector2(2.6f, 1.3f), machinery);
            CreateWall("Service Pipes", new Vector2(9f, -1f), new Vector2(0.7f, 2.4f), concrete);
            CreateWall("Filter Console", new Vector2(-6f, 0f), new Vector2(1.5f, 0.7f), machinery);

            CreatePlayer(new Vector2(-10.5f, -5f));
            CreateKey("Treatment Keycard", new Vector2(-10f, 4.5f));
            CreateHealth("Pump Medkit", new Vector2(-4.6f, 4.7f));
            CreateSupplies("Filter Supplies", new Vector2(-5.2f, -5f));
            CreateSupplies("Treatment Supplies", new Vector2(6f, 4.9f));
            CreateZombie("Filter Guard", new Vector2(-7f, 3.1f), 2.4f, Color.green);
            CreateZombie("Pipe Runner", new Vector2(-2.4f, -4.4f), 2.9f, Color.yellow);
            CreateZombie("Channel Infected", new Vector2(-0.7f, 0f), 2.55f, Color.green);
            CreateZombie("Pump Runner", new Vector2(5.5f, 3.4f), 3f, Color.yellow);
            CreateZombie("Treatment Tracker", new Vector2(10f, -3.8f), 2.6f, new Color(0.55f, 0.6f, 1f), true);
            CreateZombie("Tank Infected", new Vector2(7.3f, 0f), 2.6f, Color.green);
            CreateZombie("Service Guard", new Vector2(-4f, 1.3f), 2.5f, Color.green);
            CreateExit(new Vector2(11f, 5f));
        }

        private void CreateLevelFive()
        {
            Color steel = new Color(0.39f, 0.27f, 0.24f);
            Color cargo = new Color(0.44f, 0.36f, 0.27f);

            // Final quarantine checkpoint: the security gate separates entry from evacuation.
            CreateWall("Checkpoint North", new Vector2(2.5f, 4f), new Vector2(0.55f, 6f), steel);
            CreateWall("Checkpoint South", new Vector2(2.5f, -4f), new Vector2(0.55f, 6f), steel);
            CreateDoor(new Vector2(2.5f, 0f), new Vector2(0.7f, 2f));
            CreateWall("Inspection Booth", new Vector2(-8.4f, 1.6f), new Vector2(2.2f, 1.3f), steel);
            CreateWall("Cargo Barrier A", new Vector2(-4.8f, -2.9f), new Vector2(2.6f, 0.8f), cargo);
            CreateWall("Cargo Barrier B", new Vector2(-2f, 3.1f), new Vector2(2.2f, 0.8f), cargo);
            CreateWall("Evacuation Van", new Vector2(6.5f, -3.9f), new Vector2(3.1f, 1.2f), steel);
            CreateWall("Searchlight Base", new Vector2(7.2f, 2.3f), new Vector2(1f, 1.7f), cargo);
            CreateWall("Last Barricade", new Vector2(10f, -0.5f), new Vector2(0.7f, 2.2f), cargo);
            CreateWall("Inspection Crate", new Vector2(-6f, 0f), new Vector2(1.5f, 0.7f), cargo);
            CreateWall("Supply Pallet", new Vector2(5.1f, -1.2f), new Vector2(1.5f, 0.7f), cargo);

            CreatePlayer(new Vector2(-10.5f, -5f));
            CreateKey("Final Keycard", new Vector2(-10f, 4.6f));
            CreateHealth("Checkpoint Medkit", new Vector2(-3.5f, 4.8f));
            CreateSupplies("Cargo Supplies", new Vector2(-5f, -5f));
            CreateSupplies("Evacuation Supplies", new Vector2(5f, 4.9f));
            CreateZombie("Booth Infected", new Vector2(-7f, 3.3f), 2.5f, Color.green);
            CreateZombie("Checkpoint Runner", new Vector2(-3.5f, -4.6f), 3f, Color.yellow);
            CreateZombie("Gate Infected", new Vector2(0f, 0f), 2.7f, Color.green);
            CreateZombie("Van Runner", new Vector2(6f, 3.6f), 3.1f, Color.yellow);
            CreateZombie("Evacuation Tracker", new Vector2(10.4f, -3.5f), 2.7f, new Color(0.55f, 0.6f, 1f), true);
            CreateZombie("Inspection Guard", new Vector2(-5f, 1.2f), 2.6f, Color.green);
            CreateZombie("Evacuation Guard", new Vector2(4.7f, 1.2f), 2.65f, Color.green);
            CreateZombie("Exit Sentry", new Vector2(9.3f, 2.6f), 2.75f, Color.green);
            CreateExit(new Vector2(11f, 5f));
        }

        internal void DrawZombieStates()
        {
            Camera camera = Camera.main;
            foreach (ZombieController2D zombie in levelRoot.GetComponentsInChildren<ZombieController2D>())
            {
                Vector3 point = camera.WorldToScreenPoint(zombie.transform.position);
                GUI.Label(new Rect(point.x - 51f, Screen.height - point.y - 32f, 102f, 24f),
                    zombie.DemoLabel, GUI.skin.box);
            }
        }

        private void CreatePlayer(Vector2 position)
        {
            GameObject player = CreateActor("Player", position, new Vector2(0.72f, 0.72f),
                Color.white, 10, survivorSprite);
            PlayerController2D controller = player.AddComponent<PlayerController2D>();
            controller.ConfigureArt(survivorSprite, scoutSprite, guardianSprite);
            if (gameManager != null)
            {
                controller.ApplyCharacter(gameManager.SelectedCharacter);
            }
        }

        private void CreateDoor(Vector2 position, Vector2 size)
        {
            GameObject door = CreateVisual("Locked Security Door", position, size,
                new Color(0.9f, 0.13f, 0.12f), 5);
            door.AddComponent<BoxCollider2D>();
            LockedDoor2D controller = door.AddComponent<LockedDoor2D>();
            controller.ConfigureWorldLabel(CreateLabel("SECURITY DOOR",
                position + Vector2.up * (size.y * 0.5f + 0.2f), new Color(1f, 0.45f, 0.35f), 32));
        }

        private void CreateExit(Vector2 position)
        {
            GameObject exit = CreateVisual("Escape Zone", position, new Vector2(2f, 2.2f),
                new Color(0.1f, 0.85f, 0.28f, 0.7f), 1);
            exit.AddComponent<BoxCollider2D>();
            exit.AddComponent<ExitZone2D>();
            CreateLabel("EXIT", position, Color.white, 36);
        }

        private GameObject CreateVisual(string objectName, Vector2 position, Vector2 size, Color color, int order,
            Sprite spriteOverride = null)
        {
            GameObject created = new GameObject(objectName);
            created.transform.SetParent(levelRoot.transform);
            created.transform.position = position;
            created.transform.localScale = size;
            SpriteRenderer renderer = created.AddComponent<SpriteRenderer>();
            renderer.sprite = spriteOverride != null ? spriteOverride : squareSprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return created;
        }

        private GameObject CreateActor(string objectName, Vector2 position, Vector2 size, Color color, int order,
            Sprite actorSprite)
        {
            GameObject actor = CreateVisual(objectName, position, size, color, order, actorSprite);
            actor.AddComponent<Rigidbody2D>();
            CircleCollider2D collider = actor.AddComponent<CircleCollider2D>();
            collider.radius = actorSprite != null ? 0.48f : 0.5f;
            return actor;
        }

        private void CreateWall(string objectName, Vector2 position, Vector2 size, Color color)
        {
            GameObject wall = CreateVisual(objectName, position, size, color, 0);
            wall.AddComponent<BoxCollider2D>();
        }

        private void CreateKey(string name, Vector2 position) =>
            CreatePickup(name, position, PickupType.Key, "ExitKey", 1, Color.red);

        private void CreateHealth(string name, Vector2 position) =>
            CreatePickup(name, position, PickupType.Health, "Health", 1, Color.green);

        private void CreateSupplies(string name, Vector2 position) =>
            CreatePickup(name, position, PickupType.Supplies, "Supplies", 2, Color.yellow);

        private void CreatePickup(string objectName, Vector2 position, PickupType type, string itemId, int amount, Color color)
        {
            bool hasKeyArt = type == PickupType.Key && keycardSprite != null;
            Vector2 size = hasKeyArt ? new Vector2(0.95f, 0.95f) : new Vector2(0.55f, 0.55f);
            GameObject pickup = CreateVisual(objectName, position, size, hasKeyArt ? Color.white : color, 8,
                hasKeyArt ? keycardSprite : null);
            CircleCollider2D collider = pickup.AddComponent<CircleCollider2D>();
            collider.radius = hasKeyArt ? 0.7f : 0.5f;
            Pickup2D component = pickup.AddComponent<Pickup2D>();
            component.Configure(type, itemId, amount);

            if (type == PickupType.Key)
            {
                float labelOffset = position.y < -4f ? -0.8f : 0.8f;
                GameObject label = CreateLabel("SECURITY KEYCARD",
                    position + Vector2.up * labelOffset, new Color(1f, 0.35f, 0.25f), 36);
                component.ConfigureWorldLabel(label);

                if (hasKeyArt)
                {
                    GameObject beacon = CreateVisual("Keycard Beacon", position, new Vector2(2.2f, 0.08f),
                        new Color(1f, 0.08f, 0.08f, 0.42f), 6);
                    beacon.AddComponent<KeycardBeacon>().Configure(pickup.transform);
                }
            }
        }

        private void CreateZombie(string objectName, Vector2 position, float speed, Color color, bool tracker = false)
        {
            Color tint = zombieSprite != null ? Color.Lerp(Color.white, color, 0.12f) : color;
            GameObject zombie = CreateActor(objectName, position, new Vector2(0.72f, 0.72f), tint, 9,
                zombieSprite);
            ZombieController2D controller = zombie.AddComponent<ZombieController2D>();
            controller.Configure(speed, tracker);
            if (speed > 2.7f)
            {
                zombie.transform.localScale *= 0.84f;
            }
        }

        private GameObject CreateLabel(string text, Vector2 position, Color color, int fontSize)
        {
            GameObject labelObject = new GameObject($"Label {text}");
            labelObject.transform.SetParent(levelRoot.transform);
            labelObject.transform.position = new Vector3(position.x, position.y, -0.2f);
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.text = text;
            label.fontSize = fontSize;
            label.characterSize = 0.08f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            labelObject.GetComponent<MeshRenderer>().sortingOrder = 20;
            return labelObject;
        }
    }
}
