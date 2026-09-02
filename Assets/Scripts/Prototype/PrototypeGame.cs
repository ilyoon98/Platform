using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed class PrototypeGame : MonoBehaviour
    {
        public static PrototypeGame Instance { get; private set; }

        private PrototypePlayer player;
        private PrototypeEnemy boss;
        private string message = "";
        private float messageUntil;
        private bool stageComplete;
        private GUIStyle titleStyle;
        private GUIStyle labelStyle;
        private GUIStyle centerStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreatePrototype()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SampleScene")
            {
                return;
            }
            if (FindFirstObjectByType<PrototypeGame>() == null)
            {
                new GameObject("Forest Gun Prototype").AddComponent<PrototypeGame>();
            }
        }

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 120;
            BuildStage();
        }

        private void BuildStage()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.backgroundColor = new Color(0.09f, 0.16f, 0.19f);

            BuildBackdrop();
            BuildTerrain();
            BuildEncounters();

            player = PrototypePlayer.Create(new Vector2(-5f, 1.4f));
            PrototypeCameraFollow follow = camera.GetComponent<PrototypeCameraFollow>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<PrototypeCameraFollow>();
            }
            follow.SetTarget(player.transform);

            ShowMessage("THE OLD FOREST  •  follow the lanterns", 3.5f);
        }

        private void BuildBackdrop()
        {
            Transform backdrop = new GameObject("Procedural Forest Backdrop").transform;
            PrototypeArt.Block("Sky", backdrop, new Vector2(74f, 7f), new Vector2(170f, 28f), new Color(0.1f, 0.2f, 0.23f), -50);
            PrototypeArt.Dot("Moon", backdrop, new Vector2(32f, 8.2f), new Vector2(3.2f, 3.2f), new Color(0.72f, 0.79f, 0.63f), -45);

            for (int x = -10; x <= 160; x += 5)
            {
                float height = 5.5f + Mathf.Abs(Mathf.Sin(x * 0.37f)) * 4.5f;
                Color trunk = x % 10 == 0 ? new Color(0.09f, 0.19f, 0.14f) : new Color(0.08f, 0.16f, 0.13f);
                PrototypeArt.Block("Distant Trunk", backdrop, new Vector2(x, height * 0.5f), new Vector2(0.8f, height), trunk, -30);
                PrototypeArt.Dot("Distant Crown", backdrop, new Vector2(x, height), new Vector2(4.2f, 3.3f), new Color(0.08f, 0.23f, 0.16f), -31);
            }
        }

        private void BuildTerrain()
        {
            Transform terrain = new GameObject("Stage 1 Terrain").transform;
            AddGround(terrain, -10f, 38f, 0f);
            AddGround(terrain, 42f, 91f, 0f);
            AddGround(terrain, 95f, 162f, 0f);
            AddPlatform(terrain, new Vector2(15f, 2.2f), new Vector2(4.5f, 0.45f));
            AddPlatform(terrain, new Vector2(31f, 3.1f), new Vector2(3.2f, 0.45f));
            AddPlatform(terrain, new Vector2(52f, 2.4f), new Vector2(5f, 0.45f));
            AddPlatform(terrain, new Vector2(73f, 3.25f), new Vector2(4.2f, 0.45f));
            AddPlatform(terrain, new Vector2(87f, 2.1f), new Vector2(3.8f, 0.45f));
            AddPlatform(terrain, new Vector2(108f, 2.8f), new Vector2(4.2f, 0.45f));
            AddPlatform(terrain, new Vector2(121f, 4.1f), new Vector2(4f, 0.45f));
            AddPlatform(terrain, new Vector2(134f, 2.4f), new Vector2(5f, 0.45f));

            PrototypeHazard.CreateSpikes(new Vector2(25f, 0.62f), new Vector2(3.2f, 0.45f), 22f);
            PrototypeHazard.CreateSpikes(new Vector2(64f, 0.62f), new Vector2(2.8f, 0.45f), 22f);
            PrototypeHazard.CreateSpikes(new Vector2(115f, 0.62f), new Vector2(3.3f, 0.45f), 22f);

            PrototypeCheckpoint.Create(new Vector2(2f, 1.25f));
            PrototypeCheckpoint.Create(new Vector2(48f, 1.25f));
            PrototypeCheckpoint.Create(new Vector2(99f, 1.25f));
            PrototypeCheckpoint.Create(new Vector2(132f, 1.25f));

            PrototypePickup.CreateWeapon(new Vector2(18f, 1.2f), 1, new Color(0.82f, 0.42f, 0.2f));
            PrototypePickup.CreateWeapon(new Vector2(61f, 1.2f), 2, new Color(0.35f, 0.95f, 0.66f));
            PrototypePickup.CreateWeapon(new Vector2(107f, 4f), 3, new Color(0.62f, 0.72f, 1f));

            PrototypePickup.CreateSupply(new Vector2(35f, 1f), true);
            PrototypePickup.CreateSupply(new Vector2(82f, 1f), false);
            PrototypePickup.CreateSupply(new Vector2(125f, 1f), true);
        }

        private void AddGround(Transform parent, float startX, float endX, float topY)
        {
            float width = endX - startX;
            PrototypeArt.Block("Mossy Ground", parent, new Vector2((startX + endX) * 0.5f, topY - 1f), new Vector2(width, 2f), new Color(0.18f, 0.28f, 0.16f), 0, true);
            PrototypeArt.Block("Moss", parent, new Vector2((startX + endX) * 0.5f, topY + 0.04f), new Vector2(width, 0.14f), new Color(0.36f, 0.58f, 0.25f), 2);
        }

        private void AddPlatform(Transform parent, Vector2 position, Vector2 size)
        {
            PrototypeArt.Block("Root Platform", parent, position, size, new Color(0.28f, 0.38f, 0.2f), 2, true);
        }

        private void BuildEncounters()
        {
            PrototypeEnemy.Create(EnemyKind.BrambleRunner, new Vector2(11f, 1.1f));
            PrototypeEnemy.Create(EnemyKind.BrambleRunner, new Vector2(22f, 1.1f));
            PrototypeEnemy.Create(EnemyKind.SporeShooter, new Vector2(31f, 4f));
            PrototypeEnemy.Create(EnemyKind.LanternMoth, new Vector2(35f, 5.2f));

            PrototypeEnemy.Create(EnemyKind.BrambleRunner, new Vector2(54f, 1.1f));
            PrototypeEnemy.Create(EnemyKind.SporeShooter, new Vector2(68f, 1.1f));
            PrototypeEnemy.Create(EnemyKind.LanternMoth, new Vector2(74f, 6f));
            PrototypeEnemy.Create(EnemyKind.BrambleRunner, new Vector2(83f, 1.1f));
            PrototypeEnemy.Create(EnemyKind.SporeShooter, new Vector2(88f, 3f));

            PrototypeEnemy.Create(EnemyKind.LanternMoth, new Vector2(103f, 5f));
            PrototypeEnemy.Create(EnemyKind.BrambleRunner, new Vector2(113f, 1.1f));
            PrototypeEnemy.Create(EnemyKind.SporeShooter, new Vector2(122f, 5f));
            PrototypeEnemy.Create(EnemyKind.BrambleRunner, new Vector2(128f, 1.1f));
            PrototypeEnemy.Create(EnemyKind.LanternMoth, new Vector2(136f, 4.8f));

            PrototypeEnemy.Create(EnemyKind.ForestGuardian, new Vector2(150f, 2.1f));
        }

        public void RegisterBoss(PrototypeEnemy value)
        {
            boss = value;
        }

        public void BossDefeated()
        {
            stageComplete = true;
            ShowMessage("STAGE 1 CLEAR  •  the road beyond the forest is open", 999f);
        }

        public void ShowMessage(string text, float seconds)
        {
            message = text;
            messageUntil = Time.unscaledTime + seconds;
        }

        private void EnsureStyles()
        {
            if (labelStyle != null)
            {
                return;
            }
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = Color.white } };
            titleStyle = new GUIStyle(labelStyle) { fontSize = 26, fontStyle = FontStyle.Bold };
            centerStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter };
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (player == null)
            {
                return;
            }

            DrawHud();
            if (player.WeaponWheelOpen)
            {
                DrawWeaponWheel();
            }
            if (Time.unscaledTime < messageUntil)
            {
                GUI.Label(new Rect(0f, 34f, Screen.width, 48f), message, centerStyle);
            }
            if (stageComplete)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.5f - 55f, 440f, 110f), "");
                GUI.Label(new Rect(Screen.width * 0.5f - 210f, Screen.height * 0.5f - 42f, 420f, 44f), "STAGE 1 CLEAR", centerStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 210f, Screen.height * 0.5f + 6f, 420f, 28f), "Prototype complete", new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter });
            }
        }

        private void DrawHud()
        {
            GUI.Box(new Rect(18f, 18f, 300f, 92f), "");
            GUI.Label(new Rect(32f, 25f, 270f, 28f), "HEALTH", labelStyle);
            GUI.color = new Color(0.13f, 0.13f, 0.13f);
            GUI.DrawTexture(new Rect(32f, 58f, 220f, 18f), Texture2D.whiteTexture);
            GUI.color = player.Health <= 30f ? new Color(0.96f, 0.65f, 0.2f) : new Color(0.32f, 0.9f, 0.48f);
            GUI.DrawTexture(new Rect(32f, 58f, 220f * player.HealthNormalized, 18f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(260f, 53f, 52f, 28f), Mathf.CeilToInt(player.Health).ToString(), labelStyle);
            GUI.Label(new Rect(32f, 78f, 270f, 26f), player.ActiveWeaponName + "   " + player.ActiveAmmo, labelStyle);

            GUI.Box(new Rect(Screen.width - 325f, 18f, 307f, 82f), "");
            GUI.Label(new Rect(Screen.width - 310f, 27f, 280f, 26f), "A/D move   W/SPACE jump", labelStyle);
            GUI.Label(new Rect(Screen.width - 310f, 58f, 280f, 26f), "MOUSE aim/fire   Q weapon wheel", labelStyle);

            if (boss != null && boss.IsAlive && Mathf.Abs(player.transform.position.x - boss.transform.position.x) < 16f)
            {
                float width = Mathf.Min(560f, Screen.width - 120f);
                float x = (Screen.width - width) * 0.5f;
                GUI.Label(new Rect(x, Screen.height - 72f, width, 26f), "FOREST GUARDIAN", new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter });
                GUI.color = new Color(0.12f, 0.12f, 0.12f);
                GUI.DrawTexture(new Rect(x, Screen.height - 42f, width, 18f), Texture2D.whiteTexture);
                GUI.color = new Color(0.35f, 0.9f, 0.42f);
                GUI.DrawTexture(new Rect(x, Screen.height - 42f, width * boss.HealthNormalized, 18f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

        private void DrawWeaponWheel()
        {
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.Box(new Rect(cx - 190f, cy - 190f, 380f, 380f), "");
            GUI.Label(new Rect(cx - 150f, cy - 28f, 300f, 56f), "RELEASE Q TO EQUIP", new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter });

            Vector2[] positions =
            {
                new Vector2(cx + 92f, cy),
                new Vector2(cx, cy - 92f),
                new Vector2(cx - 92f, cy),
                new Vector2(cx, cy + 92f)
            };
            for (int i = 0; i < 4; i++)
            {
                bool unlocked = player.UnlockedWeapons[i];
                bool selected = player.WheelHoverIndex == i;
                Rect rect = new Rect(positions[i].x - 58f, positions[i].y - 34f, 116f, 68f);
                GUI.color = selected ? new Color(0.95f, 0.78f, 0.24f) : unlocked ? Color.white : new Color(0.35f, 0.35f, 0.35f);
                GUI.Box(rect, "");
                GUI.color = Color.white;
                string text = unlocked ? player.Definitions[i].shortName + "\n" + player.Ammunition[i] : "LOCKED";
                GUI.Label(rect, text, new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 15 });
            }
        }
    }
}
