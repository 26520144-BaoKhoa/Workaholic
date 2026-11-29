#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Workaholic.Dream;

namespace Workaholic.Editor
{
    [InitializeOnLoad]
    public static class DreamDemoBuilder
    {
        static DreamDemoBuilder()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += CheckAndAutoSetup;
        }

        private static void CheckAndAutoSetup()
        {
            // Auto-setup if SampleScene is active and GameManager hasn't been set up yet
            try
            {
                var activeScene = EditorSceneManager.GetActiveScene();
                if (activeScene.IsValid() && (activeScene.name == "SampleScene" || string.IsNullOrEmpty(activeScene.name)))
                {
                    if (Object.FindFirstObjectByType<DreamGameManager>() == null)
                    {
                        Debug.Log("[DreamDemoBuilder] Detected unconfigured SampleScene -> Auto-building Endless Subway Demo Scene now...");
                        BuildDemoScene();
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[DreamDemoBuilder] Auto-setup delayed: " + ex.Message);
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                try
                {
                    if (Object.FindFirstObjectByType<DreamGameManager>() == null)
                    {
                        Debug.Log("[DreamDemoBuilder] Auto-setting up Endless Subway Demo for Play Mode...");
                        BuildDemoScene();
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("[DreamDemoBuilder] Play mode setup: " + ex.Message);
                }
            }
        }

        [MenuItem("Workaholic/Setup Endless Subway Demo Scene")]
        public static void BuildDemoScene()
        {
            // 1. Ensure SampleScene is open
            if (!Application.isPlaying)
            {
                var activeScene = EditorSceneManager.GetActiveScene();
                if (!activeScene.path.Contains("SampleScene"))
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
                }
            }

            Debug.Log("[DreamDemoBuilder] ===== STARTING ENDLESS SUBWAY DEMO SCENE SETUP =====");

            // 2. Setup Lighting
            SetupLighting();

            // 3. Setup Player
            GameObject playerGo = SetupPlayer();

            // 4. Setup Camera
            SetupCamera(playerGo);

            // 5. Setup Track Spawner
            GameObject spawnerGo = SetupTrackSpawner(playerGo);

            // 6. Setup UI Canvas
            GameObject canvasGo = SetupUI();

            // 7. Setup Game Manager
            SetupGameManager(playerGo, canvasGo, spawnerGo);

            // 8. Setup EventSystem
            SetupEventSystem();

            // 9. Clean up all old test placeholder objects
            CleanupOldObjects(playerGo);

            // 10. Save Scene
            if (!Application.isPlaying)
            {
                var curScene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(curScene);
                EditorSceneManager.SaveScene(curScene);
                AssetDatabase.SaveAssets();
            }

            Debug.Log("[DreamDemoBuilder] ========================================================");
            Debug.Log("[DreamDemoBuilder] 🚀 ENDLESS SUBWAY DEMO ĐÃ HOÀN THÀNH 100%!");
            Debug.Log("[DreamDemoBuilder] BẤM NÚT PLAY (▶) ĐỂ BẮT ĐẦU CHƠI GAME NGAY!");
            Debug.Log("[DreamDemoBuilder] ========================================================");
        }

        private static void SetupLighting()
        {
            var light = Object.FindFirstObjectByType<Light>();
            if (light == null)
            {
                var lightGo = new GameObject("Directional Light");
                light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
            }
            light.color = new Color(1f, 0.96f, 0.9f);
            light.intensity = 1.3f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static GameObject SetupPlayer()
        {
            GameObject playerGo = GameObject.Find("DreamPlayer");
            if (playerGo == null)
            {
                playerGo = new GameObject("DreamPlayer");
            }
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 0.1f, 0f);
            playerGo.transform.rotation = Quaternion.identity;

            // Character Controller
            var cc = playerGo.GetComponent<CharacterController>();
            if (cc == null) cc = playerGo.AddComponent<CharacterController>();
            cc.radius = 0.45f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.skinWidth = 0.08f;
            cc.minMoveDistance = 0.001f;

            // Player Controller
            var pc = playerGo.GetComponent<DreamPlayerController>();
            if (pc == null) pc = playerGo.AddComponent<DreamPlayerController>();

            // Audio Sources
            var audioSources = playerGo.GetComponents<AudioSource>();
            AudioSource engineSrc = (audioSources.Length > 0) ? audioSources[0] : playerGo.AddComponent<AudioSource>();
            AudioSource sfxSrc = (audioSources.Length > 1) ? audioSources[1] : playerGo.AddComponent<AudioSource>();

            var engineClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Bike/Motorbike running loopable.ogg");
            engineSrc.clip = engineClip;
            engineSrc.loop = true;
            engineSrc.playOnAwake = true;
            engineSrc.volume = 0.6f;

            var crashClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Bike/Car crash metal glass impact.ogg");
            var coinClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Coin collected.ogg");
            var powerUpClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Power up.ogg");
            var nitroClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Bike/Nitro boost.ogg");
            var jumpClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Bike/Motorbike acceleration.ogg");
            var slideClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Bike/Motorcycle pass by.ogg");

            // Setup Serialized Properties for PlayerController
            SerializedObject so = new SerializedObject(pc);
            so.FindProperty("engineAudio").objectReferenceValue = engineSrc;
            so.FindProperty("sfxAudio").objectReferenceValue = sfxSrc;
            so.FindProperty("crashSound").objectReferenceValue = crashClip;
            so.FindProperty("coinSound").objectReferenceValue = coinClip;
            so.FindProperty("powerUpSound").objectReferenceValue = powerUpClip;
            so.FindProperty("nitroSound").objectReferenceValue = nitroClip;
            so.FindProperty("jumpSound").objectReferenceValue = jumpClip;
            so.FindProperty("slideSound").objectReferenceValue = slideClip;

            // Visuals Root
            Transform visualRoot = playerGo.transform.Find("Visuals");
            if (visualRoot == null)
            {
                var visGo = new GameObject("Visuals");
                visGo.transform.SetParent(playerGo.transform);
                visGo.transform.localPosition = Vector3.zero;
                visGo.transform.localRotation = Quaternion.identity;
                visualRoot = visGo.transform;
            }

            // Bike instance
            Transform bikeChild = visualRoot.Find("Bike");
            if (bikeChild == null)
            {
                var dreamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/Obstacles/Bike/Dream/Dream.prefab");
                if (dreamPrefab != null)
                {
                    GameObject bike = Application.isPlaying ? Object.Instantiate(dreamPrefab, visualRoot) : (GameObject)PrefabUtility.InstantiatePrefab(dreamPrefab, visualRoot);
                    bike.name = "Bike";
                    bike.transform.localPosition = Vector3.zero;
                    bike.transform.localRotation = Quaternion.identity;
                    bikeChild = bike.transform;
                }
            }

            // Rider instance
            Transform riderChild = visualRoot.Find("Rider");
            if (riderChild == null)
            {
                var humanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/Decorations/Driver/Normal human/Normal human.prefab");
                if (humanPrefab != null)
                {
                    GameObject rider = Application.isPlaying ? Object.Instantiate(humanPrefab, visualRoot) : (GameObject)PrefabUtility.InstantiatePrefab(humanPrefab, visualRoot);
                    rider.name = "Rider";
                    rider.transform.localPosition = Vector3.zero;
                    rider.transform.localRotation = Quaternion.identity;
                    riderChild = rider.transform;
                }
            }

            // Disable any internal colliders on visuals so player does not self-collide
            foreach (var col in visualRoot.GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }

            so.FindProperty("bikeVisual").objectReferenceValue = visualRoot;
            so.FindProperty("riderVisual").objectReferenceValue = riderChild;
            so.ApplyModifiedProperties();

            pc.ConfigureComponents(engineSrc, sfxSrc, crashClip, coinClip, powerUpClip, nitroClip, visualRoot, riderChild, jumpClip, slideClip);

            return playerGo;
        }

        private static void SetupCamera(GameObject playerGo)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }

            cam.transform.position = new Vector3(0f, 3.8f, -6.5f);
            cam.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

            var camCtrl = cam.GetComponent<DreamCameraController>();
            if (camCtrl == null) camCtrl = cam.gameObject.AddComponent<DreamCameraController>();
            SerializedObject so = new SerializedObject(camCtrl);
            so.FindProperty("target").objectReferenceValue = playerGo.transform;
            so.ApplyModifiedProperties();
        }

        private static GameObject SetupTrackSpawner(GameObject playerGo)
        {
            GameObject spawnerGo = GameObject.Find("TrackSpawner");
            if (spawnerGo == null) spawnerGo = new GameObject("TrackSpawner");

            var spawner = spawnerGo.GetComponent<DreamTrackSpawner>();
            if (spawner == null) spawner = spawnerGo.AddComponent<DreamTrackSpawner>();
            SerializedObject so = new SerializedObject(spawner);

            so.FindProperty("playerTransform").objectReferenceValue = playerGo.transform;
            so.FindProperty("roadPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/Street/Street.prefab");
            so.FindProperty("coinPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/Coin/Coin.prefab");
            so.FindProperty("magnetPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/PowerUp/Magnet.prefab");
            so.FindProperty("shieldPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/PowerUp/Shield.prefab");
            so.FindProperty("nitroPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/PowerUp/Missile.prefab");
            so.FindProperty("sidewalkPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Assets/Models/Decorations/Houses/Sidewalk.prefab");

            // Obstacles
            SetArrayProperty(so.FindProperty("bigObstaclePrefabs"), new string[] {
                "Assets/_Project/Assets/Models/Obstacles/Bus/Lowpoly bus.prefab",
                "Assets/_Project/Assets/Models/Obstacles/Corrugated truck/Corrugated iron truck.prefab"
            });

            SetArrayProperty(so.FindProperty("mediumObstaclePrefabs"), new string[] {
                "Assets/_Project/Assets/Models/Obstacles/Vios/Low poly vios.prefab",
                "Assets/_Project/Assets/Models/Obstacles/Bike/Wave/Wave.prefab",
                "Assets/_Project/Assets/Models/Obstacles/Bike/Shipper bike/Shipper bike.prefab",
                "Assets/_Project/Assets/Models/Obstacles/Bike/Lead/Lead.prefab"
            });

            SetArrayProperty(so.FindProperty("lowObstaclePrefabs"), new string[] {
                "Assets/_Project/Assets/Models/Obstacles/Plate/Plate.prefab",
                "Assets/_Project/Assets/Models/Decorations/Props/Fence.prefab"
            });

            SetArrayProperty(so.FindProperty("highObstaclePrefabs"), new string[] {
                "Assets/_Project/Assets/Models/Decorations/Props/Ad board.prefab"
            });

            // Scenery
            SetArrayProperty(so.FindProperty("buildingPrefabs"), new string[] {
                "Assets/_Project/Assets/Models/Decorations/Houses/House1.prefab",
                "Assets/_Project/Assets/Models/Decorations/Houses/House2.prefab",
                "Assets/_Project/Assets/Models/Decorations/Houses/House3.prefab",
                "Assets/_Project/Assets/Models/Decorations/Houses/House4.prefab",
                "Assets/_Project/Assets/Models/Decorations/Houses/House5.prefab",
                "Assets/_Project/Assets/Models/Decorations/Houses/House6.prefab",
                "Assets/_Project/Assets/Models/Decorations/Houses/Gate.prefab"
            });

            SetArrayProperty(so.FindProperty("propPrefabs"), new string[] {
                "Assets/_Project/Assets/Models/Decorations/Low poly tree/low poly tree.prefab",
                "Assets/_Project/Assets/Models/Decorations/Props/Trash bin.prefab",
                "Assets/_Project/Assets/Models/Decorations/Props/electrical box.prefab",
                "Assets/_Project/Assets/Models/Decorations/Props/Flag.prefab"
            });

            so.ApplyModifiedProperties();
            return spawnerGo;
        }

        private static GameObject SetupUI()
        {
            GameObject existingCanvas = GameObject.Find("RunnerCanvas");
            if (existingCanvas != null) Object.DestroyImmediate(existingCanvas);

            GameObject canvasGo = new GameObject("RunnerCanvas");

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            var uiMgr = canvasGo.AddComponent<DreamUIManager>();

            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Assets/Fonts/Kanit-Black SDF.asset");
            Sprite whiteSprite = CreateWhiteSprite();

            // ================= 1. HUD SCREEN =================
            var hudGo = CreateUIElement("HUD", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform hudT = hudGo.transform;

            var scoreGo = CreateText("ScoreText", hudT, "0 m", 52, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(scoreGo.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(45f, -55f), new Vector2(400f, 70f));

            var multGo = CreateText("MultiplierText", hudT, "x1", 34, TextAlignmentOptions.TopLeft, fontAsset);
            multGo.GetComponent<TMP_Text>().color = new Color(0.4f, 1f, 0.55f);
            SetRect(multGo.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(45f, -118f), new Vector2(180f, 48f));

            var coinGo = CreateText("CoinText", hudT, "0", 52, TextAlignmentOptions.TopRight, fontAsset);
            coinGo.GetComponent<TMP_Text>().color = new Color(1f, 0.85f, 0.2f);
            SetRect(coinGo.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-145f, -55f), new Vector2(260f, 70f));

            var pauseBtn = CreateButton("PauseButton", hudT, "❚❚", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-65f, -75f), new Vector2(90f, 90f), new Color(0.15f, 0.18f, 0.25f, 0.85f), 36, fontAsset);

            var speedGo = CreateText("SpeedText", hudT, "50 km/h", 38, TextAlignmentOptions.Center, fontAsset);
            SetRect(speedGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 65f), new Vector2(300f, 50f));

            var bannerGo = CreateText("BannerText", hudT, "", 56, TextAlignmentOptions.Center, fontAsset);
            SetRect(bannerGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(860f, 100f));
            bannerGo.SetActive(false);

            // Power-up Badges (Left side under multiplier)
            var shieldBadgeGo = CreateBadge("ShieldBadge", hudT, "KHIÊN", new Vector2(45f, -200f), new Color(0.2f, 0.85f, 1f), whiteSprite, fontAsset, out _);
            var nitroBadgeGo = CreateBadge("NitroBadge", hudT, "NITRO", new Vector2(45f, -280f), new Color(1f, 0.45f, 0.15f), whiteSprite, fontAsset, out Image nitroFill);
            var magnetBadgeGo = CreateBadge("MagnetBadge", hudT, "NAM CHÂM", new Vector2(45f, -360f), new Color(1f, 0.85f, 0.2f), whiteSprite, fontAsset, out Image magnetFill);

            // ================= 2. START SCREEN =================
            var startGo = CreateUIElement("StartScreen", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform startT = startGo.transform;
            var startBg = startGo.AddComponent<Image>();
            startBg.color = new Color(0.05f, 0.07f, 0.12f, 0.48f);

            var title = CreateText("Title", startT, "WORKAHOLIC", 84, TextAlignmentOptions.Center, fontAsset);
            title.GetComponent<TMP_Text>().color = new Color(1f, 0.88f, 0.15f);
            SetRect(title.GetComponent<RectTransform>(), new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f), Vector2.zero, new Vector2(920f, 120f));

            var sub = CreateText("Sub", startT, "PHÓNG XE ĐI LÀM - KẺO TRỄ GIỜ!", 34, TextAlignmentOptions.Center, fontAsset);
            SetRect(sub.GetComponent<RectTransform>(), new Vector2(0.5f, 0.69f), new Vector2(0.5f, 0.69f), Vector2.zero, new Vector2(880f, 65f));

            var startCoins = CreateText("StartTotalCoins", startT, "XU: 0", 36, TextAlignmentOptions.TopRight, fontAsset);
            startCoins.GetComponent<TMP_Text>().color = new Color(1f, 0.85f, 0.2f);
            SetRect(startCoins.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-45f, -55f), new Vector2(340f, 60f));

            var startHigh = CreateText("StartHighScore", startT, "KỶ LỤC: 0 M", 36, TextAlignmentOptions.TopLeft, fontAsset);
            startHigh.GetComponent<TMP_Text>().color = new Color(0.35f, 1f, 0.55f);
            SetRect(startHigh.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(45f, -55f), new Vector2(400f, 60f));

            var startBtn = CreateButton("StartButton", startT, "▶ BẮT ĐẦU", new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(480f, 115f), new Color(0.12f, 0.78f, 0.35f), 48, fontAsset);
            var shopBtn = CreateButton("ShopButton", startT, "NÂNG CẤP", new Vector2(0.5f, 0.39f), new Vector2(0.5f, 0.39f), new Vector2(-130f, 0f), new Vector2(240f, 88f), new Color(0.95f, 0.62f, 0.12f), 32, fontAsset);
            var settingsBtn = CreateButton("SettingsButton", startT, "CÀI ĐẶT", new Vector2(0.5f, 0.39f), new Vector2(0.5f, 0.39f), new Vector2(130f, 0f), new Vector2(240f, 88f), new Color(0.22f, 0.45f, 0.85f), 32, fontAsset);

            var ctrl = CreateText("Controls", startT, "A / D hoặc Mũi tên: Chuyển làn\nW / Space: Nhảy qua rào cản  |  S: Cúi người né biển báo", 28, TextAlignmentOptions.Center, fontAsset);
            ctrl.GetComponent<TMP_Text>().color = new Color(0.9f, 0.9f, 0.9f, 0.9f);
            SetRect(ctrl.GetComponent<RectTransform>(), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(920f, 130f));

            // ================= 3. PAUSE SCREEN =================
            var pauseGo = CreateUIElement("PauseScreen", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform pauseT = pauseGo.transform;
            pauseGo.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.82f);

            var pauseTitle = CreateText("PauseTitle", pauseT, "TẠM DỪNG", 70, TextAlignmentOptions.Center, fontAsset);
            SetRect(pauseTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(600f, 100f));

            var resumeBtn = CreateButton("ResumeButton", pauseT, "TIẾP TỤC", new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(420f, 95f), new Color(0.12f, 0.78f, 0.35f), 40, fontAsset);
            var pauseRestartBtn = CreateButton("PauseRestartButton", pauseT, "CHƠI LẠI", new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(420f, 90f), new Color(0.95f, 0.62f, 0.12f), 38, fontAsset);
            var pauseSettingsBtn = CreateButton("PauseSettingsButton", pauseT, "ÂM THANH", new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(420f, 90f), new Color(0.22f, 0.45f, 0.85f), 38, fontAsset);
            var pauseHomeBtn = CreateButton("PauseHomeButton", pauseT, "TRANG CHỦ", new Vector2(0.5f, 0.24f), new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(420f, 90f), new Color(0.35f, 0.38f, 0.45f), 38, fontAsset);
            pauseGo.SetActive(false);

            // ================= 4. GAME OVER SCREEN =================
            var overGo = CreateUIElement("GameOverScreen", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform overT = overGo.transform;
            overGo.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.85f);

            var overTitle = CreateText("OverTitle", overT, "TRỄ GIỜ LÀM RỒI!", 64, TextAlignmentOptions.Center, fontAsset);
            overTitle.GetComponent<TMP_Text>().color = new Color(1f, 0.35f, 0.35f);
            SetRect(overTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(850f, 100f));

            var fScore = CreateText("FinalScore", overT, "ĐIỂM SỐ: 0 M", 46, TextAlignmentOptions.Center, fontAsset);
            SetRect(fScore.GetComponent<RectTransform>(), new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(800f, 70f));

            var fCoins = CreateText("FinalCoins", overT, "XU NHẶT ĐƯỢC: +0", 38, TextAlignmentOptions.Center, fontAsset);
            fCoins.GetComponent<TMP_Text>().color = new Color(1f, 0.85f, 0.2f);
            SetRect(fCoins.GetComponent<RectTransform>(), new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(800f, 60f));

            var fHigh = CreateText("HighScore", overT, "KỶ LỤC: 0 M", 38, TextAlignmentOptions.Center, fontAsset);
            fHigh.GetComponent<TMP_Text>().color = new Color(0.35f, 1f, 0.55f);
            SetRect(fHigh.GetComponent<RectTransform>(), new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(800f, 60f));

            var restartBtn = CreateButton("RestartButton", overT, "CHƠI LẠI", new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.30f), Vector2.zero, new Vector2(440f, 100f), new Color(0.12f, 0.78f, 0.35f), 44, fontAsset);
            var overShopBtn = CreateButton("GameOverShopButton", overT, "NÂNG CẤP", new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f), new Vector2(-125f, 0f), new Vector2(230f, 82f), new Color(0.95f, 0.62f, 0.12f), 32, fontAsset);
            var homeBtn = CreateButton("HomeButton", overT, "TRANG CHỦ", new Vector2(0.5f, 0.19f), new Vector2(0.5f, 0.19f), new Vector2(125f, 0f), new Vector2(230f, 82f), new Color(0.35f, 0.38f, 0.45f), 32, fontAsset);
            overGo.SetActive(false);

            // ================= 5. SHOP SCREEN =================
            var shopGo = CreateUIElement("ShopScreen", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform shopT = shopGo.transform;
            shopGo.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.92f);

            var shopTitle = CreateText("ShopTitle", shopT, "GARAGE NÂNG CẤP", 60, TextAlignmentOptions.Center, fontAsset);
            shopTitle.GetComponent<TMP_Text>().color = new Color(1f, 0.85f, 0.2f);
            SetRect(shopTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(800f, 90f));

            var shopCoins = CreateText("ShopTotalCoins", shopT, "TỔNG XU: 0", 40, TextAlignmentOptions.Center, fontAsset);
            SetRect(shopCoins.GetComponent<RectTransform>(), new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f), Vector2.zero, new Vector2(600f, 60f));

            CreateUpgradeRow(shopT, "MagnetRow", 0.57f, fontAsset, out TMP_Text magLvl, out TMP_Text magCost, out Button magBtn);
            CreateUpgradeRow(shopT, "NitroRow", 0.45f, fontAsset, out TMP_Text nitLvl, out TMP_Text nitCost, out Button nitBtn);
            CreateUpgradeRow(shopT, "MultiplierRow", 0.33f, fontAsset, out TMP_Text mulLvl, out TMP_Text mulCost, out Button mulBtn);

            var shopCloseBtn = CreateButton("ShopCloseButton", shopT, "ĐÓNG", new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(360f, 90f), new Color(0.85f, 0.25f, 0.25f), 38, fontAsset);
            shopGo.SetActive(false);

            // ================= 6. SETTINGS SCREEN =================
            var settingsGo = CreateUIElement("SettingsScreen", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform setT = settingsGo.transform;
            settingsGo.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.92f);

            var setTitle = CreateText("SettingsTitle", setT, "CÀI ĐẶT ÂM THANH", 58, TextAlignmentOptions.Center, fontAsset);
            SetRect(setTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(750f, 90f));

            var musicSlider = CreateLabeledSlider(setT, "MusicSlider", "NHẠC NỀN", 0.56f, whiteSprite, fontAsset);
            var sfxSlider = CreateLabeledSlider(setT, "SfxSlider", "HIỆU ỨNG", 0.43f, whiteSprite, fontAsset);
            var setCloseBtn = CreateButton("SettingsCloseButton", setT, "XONG", new Vector2(0.5f, 0.26f), new Vector2(0.5f, 0.26f), Vector2.zero, new Vector2(360f, 90f), new Color(0.12f, 0.78f, 0.35f), 38, fontAsset);
            settingsGo.SetActive(false);

            // ================= HOOK UP SERIALIZED PROPERTIES =================
            SerializedObject so = new SerializedObject(uiMgr);
            so.FindProperty("startScreen").objectReferenceValue = startGo;
            so.FindProperty("hudScreen").objectReferenceValue = hudGo;
            so.FindProperty("pauseScreen").objectReferenceValue = pauseGo;
            so.FindProperty("gameOverScreen").objectReferenceValue = overGo;
            so.FindProperty("shopScreen").objectReferenceValue = shopGo;
            so.FindProperty("settingsScreen").objectReferenceValue = settingsGo;

            so.FindProperty("scoreText").objectReferenceValue = scoreGo.GetComponent<TMP_Text>();
            so.FindProperty("coinText").objectReferenceValue = coinGo.GetComponent<TMP_Text>();
            so.FindProperty("speedText").objectReferenceValue = speedGo.GetComponent<TMP_Text>();
            so.FindProperty("multiplierText").objectReferenceValue = multGo.GetComponent<TMP_Text>();
            so.FindProperty("bannerText").objectReferenceValue = bannerGo.GetComponent<TMP_Text>();
            so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            so.FindProperty("shieldBadge").objectReferenceValue = shieldBadgeGo;
            so.FindProperty("nitroBadge").objectReferenceValue = nitroBadgeGo;
            so.FindProperty("magnetBadge").objectReferenceValue = magnetBadgeGo;
            so.FindProperty("nitroFillBar").objectReferenceValue = nitroFill;
            so.FindProperty("magnetFillBar").objectReferenceValue = magnetFill;

            so.FindProperty("startButton").objectReferenceValue = startBtn;
            so.FindProperty("shopButton").objectReferenceValue = shopBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("startTotalCoinsText").objectReferenceValue = startCoins.GetComponent<TMP_Text>();
            so.FindProperty("startHighScoreText").objectReferenceValue = startHigh.GetComponent<TMP_Text>();

            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartBtn;
            so.FindProperty("pauseHomeButton").objectReferenceValue = pauseHomeBtn;
            so.FindProperty("pauseSettingsButton").objectReferenceValue = pauseSettingsBtn;

            so.FindProperty("gameOverTitleText").objectReferenceValue = overTitle.GetComponent<TMP_Text>();
            so.FindProperty("finalScoreText").objectReferenceValue = fScore.GetComponent<TMP_Text>();
            so.FindProperty("finalCoinsText").objectReferenceValue = fCoins.GetComponent<TMP_Text>();
            so.FindProperty("highScoreText").objectReferenceValue = fHigh.GetComponent<TMP_Text>();
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("homeButton").objectReferenceValue = homeBtn;
            so.FindProperty("gameOverShopButton").objectReferenceValue = overShopBtn;

            so.FindProperty("shopTotalCoinsText").objectReferenceValue = shopCoins.GetComponent<TMP_Text>();
            so.FindProperty("magnetLevelText").objectReferenceValue = magLvl;
            so.FindProperty("magnetCostText").objectReferenceValue = magCost;
            so.FindProperty("upgradeMagnetButton").objectReferenceValue = magBtn;
            so.FindProperty("nitroLevelText").objectReferenceValue = nitLvl;
            so.FindProperty("nitroCostText").objectReferenceValue = nitCost;
            so.FindProperty("upgradeNitroButton").objectReferenceValue = nitBtn;
            so.FindProperty("multiplierLevelText").objectReferenceValue = mulLvl;
            so.FindProperty("multiplierCostText").objectReferenceValue = mulCost;
            so.FindProperty("upgradeMultiplierButton").objectReferenceValue = mulBtn;
            so.FindProperty("shopCloseButton").objectReferenceValue = shopCloseBtn;

            so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("settingsCloseButton").objectReferenceValue = setCloseBtn;

            so.ApplyModifiedProperties();
            return canvasGo;
        }

        private static Sprite CreateWhiteSprite()
        {
            var tex = new Texture2D(2, 2);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color, float fontSize, TMP_FontAsset font)
        {
            var btnGo = CreateUIElement(name, parent, anchorMin, anchorMax, pos, size);
            var img = btnGo.AddComponent<Image>();
            img.color = color;
            var btn = btnGo.AddComponent<Button>();
            var txt = CreateText("BtnText", btnGo.transform, label, fontSize, TextAlignmentOptions.Center, font);
            SetRect(txt.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        private static GameObject CreateBadge(string name, Transform parent, string label, Vector2 pos, Color accent, Sprite fillSprite, TMP_FontAsset font, out Image fillBar)
        {
            var badge = CreateUIElement(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(230f, 56f));
            var bg = badge.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.10f, 0.16f, 0.85f);

            var fillGo = CreateUIElement("FillBar", badge.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fillBar = fillGo.AddComponent<Image>();
            fillBar.sprite = fillSprite;
            fillBar.color = new Color(accent.r, accent.g, accent.b, 0.45f);
            fillBar.type = Image.Type.Filled;
            fillBar.fillMethod = Image.FillMethod.Horizontal;
            fillBar.fillAmount = 1f;

            var txt = CreateText("Label", badge.transform, label, 26, TextAlignmentOptions.Center, font);
            txt.GetComponent<TMP_Text>().color = accent;
            SetRect(txt.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            badge.SetActive(false);
            return badge;
        }

        private static void CreateUpgradeRow(Transform parent, string name, float anchorY, TMP_FontAsset font, out TMP_Text lvlText, out TMP_Text costText, out Button btn)
        {
            var row = CreateUIElement(name, parent, new Vector2(0.5f, anchorY), new Vector2(0.5f, anchorY), Vector2.zero, new Vector2(840f, 95f));
            row.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.24f, 0.95f);

            var lvlGo = CreateText("LevelText", row.transform, "LV 1/5", 32, TextAlignmentOptions.MidlineLeft, font);
            SetRect(lvlGo.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.6f, 1f), new Vector2(25f, 0f), new Vector2(-30f, 0f));
            lvlText = lvlGo.GetComponent<TMP_Text>();

            var btnGo = CreateUIElement("UpgradeBtn", row.transform, new Vector2(0.65f, 0.15f), new Vector2(0.97f, 0.85f), Vector2.zero, Vector2.zero);
            btnGo.AddComponent<Image>().color = new Color(0.15f, 0.72f, 0.35f);
            btn = btnGo.AddComponent<Button>();

            var costGo = CreateText("CostText", btnGo.transform, "25 XU", 28, TextAlignmentOptions.Center, font);
            SetRect(costGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            costText = costGo.GetComponent<TMP_Text>();
        }

        private static Slider CreateLabeledSlider(Transform parent, string name, string label, float anchorY, Sprite whiteSprite, TMP_FontAsset font)
        {
            var container = CreateUIElement(name + "Container", parent, new Vector2(0.5f, anchorY), new Vector2(0.5f, anchorY), Vector2.zero, new Vector2(720f, 100f));
            var lbl = CreateText("Label", container.transform, label, 32, TextAlignmentOptions.TopLeft, font);
            SetRect(lbl.GetComponent<RectTransform>(), new Vector2(0f, 0.55f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

            var sliderGo = CreateUIElement(name, container.transform, new Vector2(0f, 0.1f), new Vector2(1f, 0.45f), Vector2.zero, Vector2.zero);
            var bg = sliderGo.AddComponent<Image>();
            bg.sprite = whiteSprite;
            bg.color = new Color(0.2f, 0.24f, 0.32f);

            var fillArea = CreateUIElement("Fill Area", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fill = CreateUIElement("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.color = new Color(0.2f, 0.82f, 0.45f);

            var handleArea = CreateUIElement("Handle Slide Area", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = CreateUIElement("Handle", handleArea.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(36f, 0f));
            var handleImg = handle.AddComponent<Image>();
            handleImg.sprite = whiteSprite;
            handleImg.color = Color.white;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        private static void SetupGameManager(GameObject playerGo, GameObject canvasGo, GameObject spawnerGo)
        {
            GameObject gmGo = GameObject.Find("GameManager");
            if (gmGo == null) gmGo = new GameObject("GameManager");

            var gm = gmGo.GetComponent<DreamGameManager>();
            if (gm == null) gm = gmGo.AddComponent<DreamGameManager>();

            var audioSources = gmGo.GetComponents<AudioSource>();
            AudioSource bgmSrc = (audioSources.Length > 0) ? audioSources[0] : gmGo.AddComponent<AudioSource>();
            AudioSource ambientSrc = (audioSources.Length > 1) ? audioSources[1] : gmGo.AddComponent<AudioSource>();

            var bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/I Got a Stick Arr Bryan Teoh.ogg");
            var ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Assets/Audio/Vietnamese busy street.ogg");

            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("player").objectReferenceValue = playerGo.GetComponent<DreamPlayerController>();
            so.FindProperty("trackSpawner").objectReferenceValue = spawnerGo.GetComponent<DreamTrackSpawner>();
            so.FindProperty("uiManager").objectReferenceValue = canvasGo.GetComponent<DreamUIManager>();
            so.FindProperty("cameraController").objectReferenceValue = Object.FindFirstObjectByType<DreamCameraController>();
            so.FindProperty("bgmAudio").objectReferenceValue = bgmSrc;
            so.FindProperty("ambientAudio").objectReferenceValue = ambientSrc;
            so.FindProperty("bgmClip").objectReferenceValue = bgmClip;
            so.FindProperty("ambientClip").objectReferenceValue = ambientClip;
            so.ApplyModifiedProperties();
        }

        private static void SetupEventSystem()
        {
            var es = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            }

            var inputModule = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (inputModule == null)
            {
                var oldModule = es.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                if (oldModule != null) Object.DestroyImmediate(oldModule);
                es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        private static void CleanupOldObjects(GameObject playerGo)
        {
            string[] namesToDestroy = new string[] {
                "Section",
                "Chunk_01",
                "Bus",
                "Bus.002",
                "Road",
                "Street",
                "Dream",
                "--- CLICK HERE TO SETUP DEMO ---"
            };

            foreach (var name in namesToDestroy)
            {
                var obj = GameObject.Find(name);
                while (obj != null && obj != playerGo)
                {
                    if (obj.transform.IsChildOf(playerGo.transform)) break;
                    Object.DestroyImmediate(obj);
                    obj = GameObject.Find(name);
                }
            }
        }

        // ================= Helpers =================
        private static GameObject CreateUIElement(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            SetRect(rt, anchorMin, anchorMax, anchoredPosition, sizeDelta);
            return go;
        }

        private static GameObject CreateText(string name, Transform parent, string content, float fontSize, TextAlignmentOptions align, TMP_FontAsset font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = Color.white;
            return go;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
        }

        private static void SetArrayProperty(SerializedProperty arrayProp, string[] assetPaths)
        {
            arrayProp.ClearArray();
            int count = 0;
            for (int i = 0; i < assetPaths.Length; i++)
            {
                var obj = AssetDatabase.LoadAssetAtPath<GameObject>(assetPaths[i]);
                if (obj != null)
                {
                    arrayProp.InsertArrayElementAtIndex(count);
                    arrayProp.GetArrayElementAtIndex(count).objectReferenceValue = obj;
                    count++;
                }
            }
        }
    }
}
#endif