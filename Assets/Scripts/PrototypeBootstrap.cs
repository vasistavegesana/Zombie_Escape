using UnityEngine;

namespace ZombieEscape
{
    // Builds three complete levels from original code-generated shapes.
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

            if (levelNumber == 3)
            {
                CreateLevelThreeEnvironment();
                CreateLevelThreeGameplay();
            }
            else if (levelNumber == 2)
            {
                CreateLevelTwoEnvironment();
                CreateLevelTwoGameplay();
            }
            else
            {
                CreateLevelOneEnvironment();
                CreateLevelOneGameplay();
            }

            // Build the weighted navigation grid after all level colliders exist.
            // Call Rebuild again after any later environment edit at runtime.
            GameObject navigationObject = new GameObject("World Decomposer");
            navigationObject.transform.SetParent(levelRoot.transform);
            WorldDecomposer2D decomposer = navigationObject.AddComponent<WorldDecomposer2D>();
            decomposer.Configure(new Vector2(-13f, -7f), new Vector2(26f, 14f), 0.5f);
        }

        private void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Camera gameCamera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = 8.2f;
            // Reserve the upper 21% of the window exclusively for the HUD. The
            // world renders below it, so health and objective panels never hide
            // any floor, enemies, pickups, or walkable space.
            gameCamera.rect = new Rect(0f, 0f, 1f, 0.79f);
            gameCamera.backgroundColor = new Color(0.012f, 0.018f, 0.028f);
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
        }

        private void CreateBoundaries(int levelNumber)
        {
            Color floor = levelNumber == 1 ? new Color(0.09f, 0.12f, 0.15f)
                : levelNumber == 2 ? new Color(0.075f, 0.085f, 0.12f)
                : new Color(0.065f, 0.12f, 0.14f);
            Color wall = levelNumber == 1 ? new Color(0.25f, 0.31f, 0.36f)
                : levelNumber == 2 ? new Color(0.27f, 0.22f, 0.34f)
                : new Color(0.18f, 0.38f, 0.4f);

            CreateVisual("Floor", Vector2.zero, new Vector2(26f, 14f), floor, -10);
            CreateVisual("Floor Accent Top", new Vector2(0f, 5.9f), new Vector2(25.5f, 0.13f),
                levelNumber == 1 ? new Color(0.08f, 0.5f, 0.52f) : levelNumber == 2
                    ? new Color(0.46f, 0.2f, 0.58f) : new Color(0.84f, 0.52f, 0.16f), -8);
            CreateVisual("Floor Accent Bottom", new Vector2(0f, -5.9f), new Vector2(25.5f, 0.13f),
                levelNumber == 1 ? new Color(0.08f, 0.5f, 0.52f) : levelNumber == 2
                    ? new Color(0.46f, 0.2f, 0.58f) : new Color(0.84f, 0.52f, 0.16f), -8);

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

            CreateLabel("LEVEL 1  -  ABANDONED OFFICES", new Vector2(0f, 6.25f), new Color(0.35f, 0.9f, 0.92f), 30);
            CreateLabel("START", new Vector2(-10.5f, -5.9f), Color.cyan, 42);
            CreateLabel("SECURITY KEYCARD", new Vector2(-9f, 4.45f), new Color(1f, 0.35f, 0.25f), 36);
            CreateLabel("LOCKED SECURITY DOOR", new Vector2(-3f, 1.1f), new Color(1f, 0.45f, 0.35f), 34);
            CreateLabel("EXIT", new Vector2(10.5f, 5.8f), new Color(0.35f, 1f, 0.45f), 42);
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

            CreateLabel("LEVEL 2  -  NIGHT LOADING BAY", new Vector2(0f, 6.25f), new Color(0.84f, 0.45f, 1f), 30);
            CreateLabel("START", new Vector2(-10.5f, 5.8f), new Color(0.65f, 0.4f, 1f), 42);
            CreateLabel("SECURITY KEYCARD", new Vector2(-0.5f, -5.8f), new Color(1f, 0.35f, 0.25f), 36);
            CreateLabel("SECURITY DOOR", new Vector2(3f, 0.3f), new Color(1f, 0.45f, 0.35f), 32);
            CreateLabel("ROOFTOP ACCESS", new Vector2(10.5f, -5.8f), new Color(0.35f, 1f, 0.45f), 42);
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

        private void CreateLevelThreeEnvironment()
        {
            Color concrete = new Color(0.18f, 0.38f, 0.4f);
            Color machinery = new Color(0.42f, 0.45f, 0.38f);
            Color hazard = new Color(0.88f, 0.55f, 0.12f);

            // The central security fence has one locked opening at y = 0.
            CreateWall("Rooftop Fence North", new Vector2(3f, 4f), new Vector2(0.55f, 6f), concrete);
            CreateWall("Rooftop Fence South", new Vector2(3f, -4f), new Vector2(0.55f, 6f), concrete);
            CreateWall("Vent Bank West", new Vector2(-7.6f, 1.4f), new Vector2(2.6f, 1f), machinery);
            CreateWall("Generator", new Vector2(-3.2f, -3.7f), new Vector2(1.6f, 1.3f), machinery);
            CreateWall("Vent Bank Center", new Vector2(-1.1f, 3.6f), new Vector2(2.4f, 0.8f), machinery);
            CreateWall("Antenna Base", new Vector2(7.3f, 2.1f), new Vector2(1.1f, 2.1f), machinery);
            CreateWall("Supply Crates", new Vector2(8.3f, -3.6f), new Vector2(2.3f, 0.8f), machinery);
            CreateWall("Helipad Barrier", new Vector2(5.7f, -1.6f), new Vector2(0.35f, 2f), hazard);

            CreateVisual("Helipad Marking Horizontal", new Vector2(10.2f, 0.1f), new Vector2(2.3f, 0.15f), hazard, -4);
            CreateVisual("Helipad Marking Vertical", new Vector2(10.2f, 0.1f), new Vector2(0.15f, 2.3f), hazard, -4);
            CreateLabel("LEVEL 3  -  ROOFTOP EXTRACTION", new Vector2(0f, 6.25f),
                new Color(1f, 0.72f, 0.28f), 30);
            CreateLabel("START", new Vector2(-10.5f, -5.9f), Color.cyan, 42);
            CreateLabel("SECURITY KEYCARD", new Vector2(-9.4f, 4.9f), new Color(1f, 0.35f, 0.25f), 36);
            CreateLabel("ROOFTOP GATE", new Vector2(3f, 1.1f), hazard, 36);
            CreateLabel("EXTRACTION", new Vector2(10.5f, 5.8f), new Color(0.35f, 1f, 0.45f), 42);
        }

        private void CreateLevelThreeGameplay()
        {
            CreatePlayer(new Vector2(-10.5f, -5f));
            CreateDoor(new Vector2(3f, 0f), new Vector2(0.65f, 2f));
            CreatePickup("Rooftop Security Key", new Vector2(-9.4f, 4.1f), PickupType.Key, "ExitKey", 1,
                new Color(1f, 0.17f, 0.12f));
            CreatePickup("Rooftop Health Pack", new Vector2(-4.7f, 4.8f), PickupType.Health, "Health", 1,
                new Color(0.18f, 1f, 0.35f));
            CreatePickup("Generator Supplies", new Vector2(-3.2f, -5.3f), PickupType.Supplies, "Supplies", 1,
                new Color(1f, 0.75f, 0.12f));
            CreatePickup("Helipad Supplies", new Vector2(6.5f, 5f), PickupType.Supplies, "Supplies", 2,
                new Color(1f, 0.75f, 0.12f));

            CreateZombie("Vent Zombie", new Vector2(-7.2f, 3.5f), 2.3f, new Color(0.55f, 0.95f, 0.25f));
            CreateZombie("Generator Zombie", new Vector2(-2f, -4.8f), 2.45f, new Color(0.5f, 0.9f, 0.2f));
            CreateZombie("Gate Zombie", new Vector2(0.5f, 0f), 2.55f, new Color(0.65f, 0.95f, 0.25f));
            CreateZombie("Helipad Runner", new Vector2(7f, 4.3f), 3f, new Color(0.82f, 1f, 0.25f));
            CreateZombie("Extraction Zombie", new Vector2(10.2f, -2.3f), 2.6f, new Color(0.58f, 0.9f, 0.18f));
            CreateExit(new Vector2(11.2f, 5.2f));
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
            door.AddComponent<LockedDoor2D>();
        }

        private void CreateExit(Vector2 position)
        {
            GameObject exit = CreateVisual("Escape Zone", position, new Vector2(2f, 2.2f),
                new Color(0.1f, 0.85f, 0.28f, 0.7f), 1);
            exit.AddComponent<BoxCollider2D>();
            exit.AddComponent<ExitZone2D>();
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

        private void CreatePickup(string objectName, Vector2 position, PickupType type, string itemId, int amount, Color color)
        {
            bool isKey = type == PickupType.Key && keycardSprite != null;
            Vector2 size = isKey ? new Vector2(0.95f, 0.95f) : new Vector2(0.55f, 0.55f);
            GameObject pickup = CreateVisual(objectName, position, size, isKey ? Color.white : color, 8,
                isKey ? keycardSprite : null);
            CircleCollider2D collider = pickup.AddComponent<CircleCollider2D>();
            collider.radius = isKey ? 0.7f : 0.5f;
            Pickup2D component = pickup.AddComponent<Pickup2D>();
            component.Configure(type, itemId, amount);

            if (isKey)
            {
                GameObject beacon = CreateVisual("Keycard Beacon", position, new Vector2(2.2f, 0.08f),
                    new Color(1f, 0.08f, 0.08f, 0.42f), 6);
                KeycardBeacon pulse = beacon.AddComponent<KeycardBeacon>();
                pulse.Configure(pickup.transform);
            }
        }

        private void CreateZombie(string objectName, Vector2 position, float speed, Color color)
        {
            Color tint = zombieSprite != null ? Color.Lerp(Color.white, color, 0.12f) : color;
            GameObject zombie = CreateActor(objectName, position, new Vector2(0.72f, 0.72f), tint, 9,
                zombieSprite);
            ZombieController2D controller = zombie.AddComponent<ZombieController2D>();
            controller.Configure(speed);
            if (speed > 2.7f)
            {
                zombie.transform.localScale *= 0.84f;
            }
        }

        private void CreateLabel(string text, Vector2 position, Color color, int fontSize)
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
        }
    }
}
