#if UNITY_EDITOR
using System.IO;
using MAMO.AI;
using MAMO.Arena;
using MAMO.Audio;
using MAMO.Bootstrap;
using MAMO.CameraSystem;
using MAMO.Chrono;
using MAMO.Combat;
using MAMO.Player;
using MAMO.Pooling;
using MAMO.Settings;
using MAMO.UI;
using UnityEditor;
using UnityEditor.AI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MAMO.Editor
{
    /// <summary>
    /// Programmatically generates valid URP assets, PBR materials, LOD prefabs,
    /// MainMenu.unity, and playable BattleArena.unity using genuine Unity 2022.3 serialization.
    /// </summary>
    public static class BattleArenaSceneBuilder
    {
        private const string SettingsDir = "Assets/Settings";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string ScenesDir = "Assets/Scenes";

        private static readonly Color BgDark = new Color(0.05f, 0.08f, 0.14f, 0.92f);
        private static readonly Color PanelDark = new Color(0.06f, 0.10f, 0.17f, 0.86f);
        private static readonly Color AccentCyan = new Color(0.14f, 0.85f, 0.98f, 1f);
        private static readonly Color AccentRed = new Color(0.95f, 0.28f, 0.24f, 1f);
        private static readonly Color AccentGreen = new Color(0.22f, 0.92f, 0.56f, 1f);
        private static readonly Color ButtonNeutral = new Color(0.14f, 0.22f, 0.34f, 0.94f);

        private sealed class ProjectAssets
        {
            public UniversalRenderPipelineAsset UrpLow;
            public UniversalRenderPipelineAsset UrpBalanced;
            public UniversalRenderPipelineAsset UrpHigh;

            public Material MatGround;
            public Material MatStone;
            public Material MatBarrier;
            public Material MatWall;
            public Material MatSpire;
            public Material MatChronoEnergy;
            public Material MatMamoProxy;
            public Material MatBotArmor;
            public Material MatWeapon;
            public Material MatProjectile;
            public Material MatHitSpark;
            public Material MatMedKit;
            public Material MatAmmo;

            public GameObject PrefabProjectile;
            public GameObject PrefabHitSpark;
            public GameObject PrefabMuzzleFlash;
            public GameObject PrefabElimBurst;
            public GameObject PrefabBot;
            public GameObject PrefabMedKit;
            public GameObject PrefabAmmo;
        }

        [MenuItem("MAMO/1. Build URP Assets, Prefabs & Scenes")]
        public static void BuildAllAssetsAndScenes()
        {
            EnsureDirectories();
            AssetDatabase.Refresh();

            var assets = new ProjectAssets();
            CreateUrpAssets(assets);
            CreateMaterials(assets);
            CreatePrefabs(assets);

            string mainMenuPath = BuildMainMenuScene(assets);
            string arenaPath = BuildBattleArenaScene(assets);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(mainMenuPath, true),
                new EditorBuildSettingsScene(arenaPath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MAMO] Built URP assets, LOD prefabs, MainMenu.unity, and BattleArena.unity successfully.");
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(PrefabsDir);
            Directory.CreateDirectory(ScenesDir);
        }

        private static void CreateUrpAssets(ProjectAssets a)
        {
            a.UrpLow = CreateOrLoadUrpAsset("MamoURP_Low", 0.72f, 20f, 1, false);
            a.UrpBalanced = CreateOrLoadUrpAsset("MamoURP_Balanced", 0.88f, 36f, 2, true);
            a.UrpHigh = CreateOrLoadUrpAsset("MamoURP_High", 1.0f, 55f, 4, true);

            GraphicsSettings.renderPipelineAsset = a.UrpBalanced;
            QualitySettings.renderPipeline = a.UrpBalanced;
        }

        private static UniversalRenderPipelineAsset CreateOrLoadUrpAsset(
            string name,
            float renderScale,
            float shadowDistance,
            int msaa,
            bool supportsHdr)
        {
            string rendererPath = SettingsDir + "/" + name + "_Renderer.asset";
            string assetPath = SettingsDir + "/" + name + ".asset";

            UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, assetPath);
            }

            urp.renderScale = renderScale;
            urp.shadowDistance = shadowDistance;
            urp.msaaSampleCount = msaa;
            urp.supportsHDR = supportsHdr;
            urp.shadowCascadeCount = renderScale >= 0.88f ? 2 : 1;
            EditorUtility.SetDirty(urp);
            return urp;
        }

        private static void CreateMaterials(ProjectAssets a)
        {
            a.MatGround = CreateMat("Mat_ArenaGround", new Color(0.16f, 0.20f, 0.25f), 0.1f, 0.30f);
            a.MatStone = CreateMat("Mat_CitadelStone", new Color(0.36f, 0.39f, 0.43f), 0.15f, 0.38f);
            a.MatBarrier = CreateMat("Mat_TacticalBarrier", new Color(0.20f, 0.25f, 0.31f), 0.45f, 0.45f);
            a.MatWall = CreateMat("Mat_PerimeterWall", new Color(0.14f, 0.18f, 0.24f), 0.35f, 0.42f);
            a.MatSpire = CreateMat("Mat_ChronoSpire", new Color(0.11f, 0.16f, 0.24f), 0.65f, 0.62f, new Color(0.05f, 0.38f, 0.55f));
            a.MatChronoEnergy = CreateMat("Mat_ChronoEnergy", new Color(0.10f, 0.85f, 1.0f, 0.20f), 0f, 0.8f, new Color(0.12f, 0.88f, 1.0f) * 1.4f, transparent: true);
            // Neutral translucent silver-cyan holographic silhouette clearly awaiting authentic MAMO 3D model.
            a.MatMamoProxy = CreateMat("Mat_MamoHolographicProxy", new Color(0.68f, 0.88f, 0.96f, 0.72f), 0.25f, 0.70f, new Color(0.18f, 0.55f, 0.75f), transparent: true);
            a.MatBotArmor = CreateMat("Mat_ChronoBotArmor", new Color(0.22f, 0.21f, 0.25f), 0.70f, 0.56f, new Color(0.45f, 0.08f, 0.06f));
            a.MatWeapon = CreateMat("Mat_ChronoCarbine", new Color(0.12f, 0.15f, 0.19f), 0.78f, 0.65f, new Color(0.06f, 0.36f, 0.48f));
            a.MatProjectile = CreateMat("Mat_Projectile", new Color(0.35f, 0.95f, 1.0f), 0f, 0.9f, new Color(0.35f, 0.95f, 1.0f) * 2.5f);
            a.MatHitSpark = CreateMat("Mat_HitSpark", new Color(1.0f, 0.82f, 0.28f), 0f, 0.9f, new Color(1.0f, 0.78f, 0.2f) * 2.2f);
            a.MatMedKit = CreateMat("Mat_MedKit", new Color(0.18f, 0.92f, 0.52f), 0.3f, 0.65f, new Color(0.12f, 0.62f, 0.32f));
            a.MatAmmo = CreateMat("Mat_AmmoCell", new Color(0.16f, 0.74f, 1.0f), 0.4f, 0.65f, new Color(0.08f, 0.52f, 0.75f));
        }

        private static Material CreateMat(string name, Color baseColor, float metallic, float smoothness, Color? emission = null, bool transparent = false)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            if (transparent && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreatePrefabs(ProjectAssets a)
        {
            // Projectile
            GameObject proj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            proj.name = "ChronoProjectile";
            proj.transform.localScale = new Vector3(0.08f, 0.34f, 0.08f);
            proj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(proj.GetComponent<Collider>());
            proj.GetComponent<Renderer>().sharedMaterial = a.MatProjectile;
            proj.AddComponent<PooledProjectile>();
            a.PrefabProjectile = SavePrefab(proj, "ChronoProjectile");

            // Hit spark VFX
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "HitSpark";
            spark.transform.localScale = Vector3.one * 0.25f;
            Object.DestroyImmediate(spark.GetComponent<Collider>());
            spark.GetComponent<Renderer>().sharedMaterial = a.MatHitSpark;
            spark.AddComponent<PooledVfx>();
            a.PrefabHitSpark = SavePrefab(spark, "HitSpark");

            // Muzzle flash VFX
            GameObject muzzle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            muzzle.name = "MuzzleFlash";
            muzzle.transform.localScale = Vector3.one * 0.22f;
            Object.DestroyImmediate(muzzle.GetComponent<Collider>());
            muzzle.GetComponent<Renderer>().sharedMaterial = a.MatProjectile;
            muzzle.AddComponent<PooledVfx>();
            a.PrefabMuzzleFlash = SavePrefab(muzzle, "MuzzleFlash");

            // Elimination burst VFX
            GameObject elim = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            elim.name = "EliminationBurst";
            elim.transform.localScale = Vector3.one * 1.1f;
            Object.DestroyImmediate(elim.GetComponent<Collider>());
            elim.GetComponent<Renderer>().sharedMaterial = a.MatChronoEnergy;
            elim.AddComponent<PooledVfx>();
            a.PrefabElimBurst = SavePrefab(elim, "EliminationBurst");

            // MedKit pickup
            GameObject med = CreateMeshNode("MedKitPickup", "Assets/Models/Pickups/MedKitPod_LOD0.obj", a.MatMedKit);
            med.AddComponent<PickupItem>().Configure(PickupKind.MedKit, 40f);
            a.PrefabMedKit = SavePrefab(med, "MedKitPickup");

            // Ammo pickup
            GameObject ammo = CreateMeshNode("AmmoPickup", "Assets/Models/Pickups/AmmoCell_LOD0.obj", a.MatAmmo);
            ammo.AddComponent<PickupItem>().Configure(PickupKind.AmmoCell, 45f);
            a.PrefabAmmo = SavePrefab(ammo, "AmmoPickup");

            // Enemy Chrono-Bot with true LOD0/LOD1/LOD2 + ChronoCarbine weapon + NavMeshAgent
            GameObject bot = new GameObject("ChronoBot");
            CreateLodObject(bot.transform, "BotVisual",
                new[]
                {
                    "Assets/Models/Bots/ChronoBot_LOD0.obj",
                    "Assets/Models/Bots/ChronoBot_LOD1.obj",
                    "Assets/Models/Bots/ChronoBot_LOD2.obj"
                },
                a.MatBotArmor,
                new[] { 0.35f, 0.14f, 0.02f });

            GameObject botGun = CreateLodObject(bot.transform, "BotWeapon",
                new[]
                {
                    "Assets/Models/Weapons/ChronoCarbine_LOD0.obj",
                    "Assets/Models/Weapons/ChronoCarbine_LOD1.obj"
                },
                a.MatWeapon,
                new[] { 0.25f, 0.04f });
            botGun.transform.localPosition = new Vector3(0.28f, 1.18f, 0.32f);

            GameObject botMuzzle = new GameObject("MuzzlePoint");
            botMuzzle.transform.SetParent(bot.transform, false);
            botMuzzle.transform.localPosition = new Vector3(0.28f, 1.24f, 0.92f);

            CapsuleCollider col = bot.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.92f, 0f);
            col.radius = 0.38f;
            col.height = 1.82f;

            NavMeshAgent agent = bot.AddComponent<NavMeshAgent>();
            agent.radius = 0.42f;
            agent.height = 1.85f;
            agent.speed = 4.4f;
            agent.angularSpeed = 360f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 1.0f;

            bot.AddComponent<DamageableActor>();
            bot.AddComponent<EnemyBotController>();
            a.PrefabBot = SavePrefab(bot, "ChronoBot");
        }

        private static GameObject SavePrefab(GameObject obj, string prefabName)
        {
            string path = PrefabsDir + "/" + prefabName + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
            Object.DestroyImmediate(obj);
            return prefab;
        }

        private static string BuildMainMenuScene(ProjectAssets a)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "MainMenu";

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            UnityEngine.Camera cam = camObj.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.06f, 0.11f, 1f);
            camObj.transform.position = new Vector3(0f, 4.5f, -15f);
            camObj.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            camObj.AddComponent<AudioListener>();

            // Dramatic centerpiece Chrono Spire silhouette on the menu screen
            GameObject spire = CreateLodObject(null, "MenuChronoSpire",
                new[]
                {
                    "Assets/Models/Arena/ChronoSpire_LOD0.obj",
                    "Assets/Models/Arena/ChronoSpire_LOD1.obj",
                    "Assets/Models/Arena/ChronoSpire_LOD2.obj"
                },
                a.MatSpire,
                new[] { 0.4f, 0.18f, 0.03f });
            spire.transform.position = new Vector3(0f, -1.5f, 8f);
            spire.AddComponent<ArenaLandmarkAnimator>();

            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.75f, 0.90f, 1.0f);
            light.intensity = 1.25f;
            lightObj.transform.rotation = Quaternion.Euler(35f, -35f, 0f);

            // Services
            GameObject services = new GameObject("GameServices");
            services.AddComponent<ProceduralAudioManager>();
            var gfx = services.AddComponent<MobileGraphicsSettings>();
            gfx.ConfigureUrpAssets(a.UrpLow, a.UrpBalanced, a.UrpHigh);

            EnsureEventSystem();
            Canvas canvas = CreateLandscapeCanvas("MainMenuCanvas");
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            CreateText(canvas.transform, "Title", "MAMO: CHRONO BATTLEGROUND", font, 56, AccentCyan,
                new Vector2(0.5f, 0.78f), new Vector2(1200f, 90f), TextAnchor.MiddleCenter);
            CreateText(canvas.transform, "Subtitle", "OFFLINE BATTLE ROYALE  |  ANDROID 14 ARM64", font, 24, Color.white,
                new Vector2(0.5f, 0.69f), new Vector2(960f, 44f), TextAnchor.MiddleCenter);

            Text statsLbl = CreateText(canvas.transform, "StatsText", "MATCHES: 0", font, 22, new Color(0.82f, 0.92f, 1f),
                new Vector2(0.5f, 0.56f), new Vector2(780f, 110f), TextAnchor.MiddleCenter);
            Text gfxLbl = CreateText(canvas.transform, "GfxStatus", "GRAPHICS: BALANCED (60 FPS)", font, 20, AccentGreen,
                new Vector2(0.5f, 0.45f), new Vector2(720f, 36f), TextAnchor.MiddleCenter);

            Button playBtn = CreateButton(canvas.transform, "PlayButton", "PLAY BATTLE ARENA", font, 28,
                new Color(0.08f, 0.58f, 0.78f, 0.96f), new Vector2(0.5f, 0.33f), new Vector2(400f, 84f));
            Button settingsBtn = CreateButton(canvas.transform, "SettingsButton", "GRAPHICS & SETTINGS", font, 22,
                ButtonNeutral, new Vector2(0.5f, 0.21f), new Vector2(360f, 64f));
            Button quitBtn = CreateButton(canvas.transform, "QuitButton", "EXIT", font, 20,
                new Color(0.42f, 0.14f, 0.16f, 0.92f), new Vector2(0.5f, 0.11f), new Vector2(220f, 52f));

            // Settings modal
            GameObject settingsPanel = CreatePanel(canvas.transform, "SettingsPanel", PanelDark,
                new Vector2(0.5f, 0.5f), new Vector2(820f, 560f));
            CreateText(settingsPanel.transform, "SettingsTitle", "MOBILE GRAPHICS & CONTROLS", font, 30, AccentCyan,
                new Vector2(0.5f, 0.88f), new Vector2(680f, 50f), TextAnchor.MiddleCenter);

            Button lowBtn = CreateButton(settingsPanel.transform, "LowPreset", "LOW (30 FPS)", font, 20,
                ButtonNeutral, new Vector2(0.22f, 0.70f), new Vector2(200f, 64f));
            Button balBtn = CreateButton(settingsPanel.transform, "BalancedPreset", "BALANCED (60 FPS)", font, 19,
                new Color(0.08f, 0.52f, 0.72f, 0.96f), new Vector2(0.50f, 0.70f), new Vector2(230f, 64f));
            Button highBtn = CreateButton(settingsPanel.transform, "HighPreset", "HIGH (60 FPS)", font, 20,
                ButtonNeutral, new Vector2(0.78f, 0.70f), new Vector2(200f, 64f));

            CreateText(settingsPanel.transform, "VolLabel", "MASTER VOLUME", font, 20, Color.white,
                new Vector2(0.25f, 0.50f), new Vector2(260f, 36f), TextAnchor.MiddleLeft);
            Slider volSlider = CreateSlider(settingsPanel.transform, "VolumeSlider", new Vector2(0.62f, 0.50f), new Vector2(360f, 32f), 0f, 1f, 0.85f, AccentCyan);

            CreateText(settingsPanel.transform, "SensLabel", "AIM SENSITIVITY", font, 20, Color.white,
                new Vector2(0.25f, 0.36f), new Vector2(260f, 36f), TextAnchor.MiddleLeft);
            Slider sensSlider = CreateSlider(settingsPanel.transform, "SensitivitySlider", new Vector2(0.62f, 0.36f), new Vector2(360f, 32f), 0.3f, 2.5f, 1.0f, AccentGreen);

            Button resetBtn = CreateButton(settingsPanel.transform, "ResetStats", "RESET STATS", font, 18,
                new Color(0.45f, 0.16f, 0.16f, 0.95f), new Vector2(0.32f, 0.15f), new Vector2(220f, 58f));
            Button closeBtn = CreateButton(settingsPanel.transform, "CloseSettings", "DONE", font, 22,
                new Color(0.10f, 0.54f, 0.68f, 0.96f), new Vector2(0.68f, 0.15f), new Vector2(220f, 58f));

            MainMenuUI menuUi = canvas.gameObject.AddComponent<MainMenuUI>();
            menuUi.Configure(settingsPanel, statsLbl, gfxLbl, volSlider, sensSlider,
                playBtn, settingsBtn, closeBtn, lowBtn, balBtn, highBtn, resetBtn, quitBtn);

            string path = ScenesDir + "/MainMenu.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildBattleArenaScene(ProjectAssets a)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "BattleArena";

            // Lighting & subtle atmospheric fog for mobile depth
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.38f, 0.52f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.30f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.12f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 128f;
            RenderSettings.fogColor = new Color(0.08f, 0.13f, 0.20f);

            GameObject sunObj = new GameObject("Directional Light");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.96f, 0.94f, 0.90f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sunObj.transform.rotation = Quaternion.Euler(46f, -38f, 0f);

            // Arena geometry container (Static for NavMesh + Static Batching)
            GameObject arenaRoot = new GameObject("BattleArena_Environment");

            // Ground slab (smooth wide cylinder, radius 62m)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "ArenaGround";
            ground.transform.SetParent(arenaRoot.transform, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(124f, 0.5f, 124f);
            ground.GetComponent<Renderer>().sharedMaterial = a.MatGround;
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);

            // Central Chrono Spire
            GameObject spire = CreateLodObject(arenaRoot.transform, "ChronoSpire_Center",
                new[]
                {
                    "Assets/Models/Arena/ChronoSpire_LOD0.obj",
                    "Assets/Models/Arena/ChronoSpire_LOD1.obj",
                    "Assets/Models/Arena/ChronoSpire_LOD2.obj"
                },
                a.MatSpire,
                new[] { 0.4f, 0.16f, 0.02f });
            spire.AddComponent<MeshCollider>().sharedMesh = LoadMesh("Assets/Models/Arena/ChronoSpire_LOD2.obj");
            spire.AddComponent<ArenaLandmarkAnimator>();
            GameObjectUtility.SetStaticEditorFlags(spire, StaticEditorFlags.NavigationStatic);

            // 8 Ruined Arch Pillars with LODs
            for (int i = 0; i < 8; i++)
            {
                float ang = (i / 8f) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * 20f, 0f, Mathf.Sin(ang) * 20f);
                GameObject pillar = CreateLodObject(arenaRoot.transform, "RuinedPillar_" + i,
                    new[]
                    {
                        "Assets/Models/Arena/RuinedArchPillar_LOD0.obj",
                        "Assets/Models/Arena/RuinedArchPillar_LOD1.obj",
                        "Assets/Models/Arena/RuinedArchPillar_LOD2.obj"
                    },
                    a.MatStone,
                    new[] { 0.35f, 0.14f, 0.02f });
                pillar.transform.position = pos;
                CapsuleCollider pc = pillar.AddComponent<CapsuleCollider>();
                pc.center = new Vector3(0f, 2.1f, 0f);
                pc.radius = 0.72f;
                pc.height = 4.2f;
                GameObjectUtility.SetStaticEditorFlags(pillar, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);
            }

            // 12 Beveled Tactical Cover Barriers
            for (int i = 0; i < 12; i++)
            {
                float ang = (i / 12f) * Mathf.PI * 2f + 0.18f;
                float r = (i % 2 == 0) ? 14f : 31f;
                GameObject barrier = CreateMeshNode("TacticalBarrier_" + i, "Assets/Models/Arena/TacticalBarrier_LOD0.obj", a.MatBarrier);
                barrier.transform.SetParent(arenaRoot.transform, false);
                barrier.transform.position = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                barrier.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f);
                barrier.AddComponent<MeshCollider>();
                GameObjectUtility.SetStaticEditorFlags(barrier, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);
            }

            // 4 Raised Hexagonal Tactical Platforms
            for (int i = 0; i < 4; i++)
            {
                float ang = (i / 4f) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                GameObject plat = CreateMeshNode("HexPlatform_" + i, "Assets/Models/Arena/HexPlatform_LOD0.obj", a.MatStone);
                plat.transform.SetParent(arenaRoot.transform, false);
                plat.transform.position = new Vector3(Mathf.Cos(ang) * 35f, 0f, Mathf.Sin(ang) * 35f);
                plat.AddComponent<MeshCollider>();
                GameObjectUtility.SetStaticEditorFlags(plat, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);
            }

            // 8 Octagonal Supply Pods
            for (int i = 0; i < 8; i++)
            {
                float ang = (i / 8f) * Mathf.PI * 2f + 0.39f;
                float r = (i % 2 == 0) ? 26f : 42f;
                GameObject crate = CreateMeshNode("TacticalCrate_" + i, "Assets/Models/Arena/TacticalCrate_LOD0.obj", a.MatBarrier);
                crate.transform.SetParent(arenaRoot.transform, false);
                crate.transform.position = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                crate.AddComponent<MeshCollider>();
                GameObjectUtility.SetStaticEditorFlags(crate, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);
            }

            // Perimeter Arena Dome Wall ring (36 curved segments enclosing radius 58m)
            const int wallCount = 36;
            const float wallRadius = 58f;
            for (int i = 0; i < wallCount; i++)
            {
                float ang = (i / (float)wallCount) * Mathf.PI * 2f;
                GameObject wall = CreateMeshNode("PerimeterWall_" + i, "Assets/Models/Arena/ArenaDomeWall_LOD0.obj", a.MatWall);
                wall.transform.SetParent(arenaRoot.transform, false);
                wall.transform.position = new Vector3(Mathf.Cos(ang) * wallRadius, 0f, Mathf.Sin(ang) * wallRadius);
                wall.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f);
                wall.AddComponent<MeshCollider>();
                GameObjectUtility.SetStaticEditorFlags(wall, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);
            }

            // Bake NavMesh for AI bot navigation
            NavMeshBuilder.BuildNavMesh();

            // Build Player (MAMO rig adapter — uses authentic MAMO_Hero.fbx if supplied!)
            GameObject player = BuildPlayerRig(a);

            // Build Main Camera with SmoothFollowCamera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            UnityEngine.Camera cam = camObj.AddComponent<UnityEngine.Camera>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 220f;
            cam.fieldOfView = 62f;
            camObj.AddComponent<AudioListener>();
            SmoothFollowCamera followCam = camObj.AddComponent<SmoothFollowCamera>();
            followCam.SetTarget(player.transform);

            ThirdPersonController tpc = player.GetComponent<ThirdPersonController>();
            tpc.SetCamera(followCam);
            WeaponController wc = player.GetComponent<WeaponController>();
            Transform muzzle = player.transform.Find("WeaponSocket/MuzzlePoint");
            wc.SetReferences(muzzle, cam, followCam);

            // Build shrinking Chrono Zone LineRenderer
            GameObject zoneObj = new GameObject("ChronoZone");
            LineRenderer lr = zoneObj.AddComponent<LineRenderer>();
            lr.startWidth = 0.45f;
            lr.endWidth = 0.45f;
            lr.sharedMaterial = a.MatProjectile;
            ChronoZoneController zone = zoneObj.AddComponent<ChronoZoneController>();

            // Build Services & Pools
            GameObject services = new GameObject("ArenaServices");
            services.AddComponent<ProceduralAudioManager>();
            var gfx = services.AddComponent<MobileGraphicsSettings>();
            gfx.ConfigureUrpAssets(a.UrpLow, a.UrpBalanced, a.UrpHigh);
            services.AddComponent<ObjectPoolManager>();
            PoolBootstrap poolBoot = services.AddComponent<PoolBootstrap>();
            poolBoot.ConfigurePrefabs(a.PrefabProjectile, a.PrefabHitSpark, a.PrefabMuzzleFlash,
                a.PrefabElimBurst, a.PrefabBot, a.PrefabMedKit, a.PrefabAmmo);

            // Bot Spawner ring
            GameObject spawnerObj = new GameObject("BotSpawner");
            Transform[] spawnPoints = new Transform[12];
            for (int i = 0; i < 12; i++)
            {
                float ang = (i / 12f) * Mathf.PI * 2f;
                GameObject sp = new GameObject("BotSpawn_" + i);
                sp.transform.SetParent(spawnerObj.transform, false);
                sp.transform.position = new Vector3(Mathf.Cos(ang) * 44f, 0.2f, Mathf.Sin(ang) * 44f);
                spawnPoints[i] = sp.transform;
            }
            BotSpawner spawner = spawnerObj.AddComponent<BotSpawner>();
            spawner.Configure(spawnPoints, 52f);

            // Match Manager
            MatchManager matchManager = services.AddComponent<MatchManager>();
            matchManager.ConfigureReferences(
                spawner,
                zone,
                tpc,
                player.GetComponent<DamageableActor>(),
                wc,
                player.GetComponent<ChronoPowerController>());

            // Scatter initial pickups around the arena
            for (int i = 0; i < 6; i++)
            {
                float ang = (i / 6f) * Mathf.PI * 2f + 0.5f;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * 18f, 0.25f, Mathf.Sin(ang) * 18f);
                GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(i % 2 == 0 ? a.PrefabMedKit : a.PrefabAmmo);
                p.transform.position = pos;
            }

            // Build Android Touch HUD Canvas + Pause & Result overlays
            EnsureEventSystem();
            BuildArenaHudCanvas(followCam);

            string path = ScenesDir + "/BattleArena.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static GameObject BuildPlayerRig(ProjectAssets a)
        {
            GameObject player = new GameObject("MAMO_Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.2f, -24f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.92f, 0f);
            cc.radius = 0.36f;
            cc.height = 1.80f;
            cc.stepOffset = 0.35f;

            bool hasAuthenticMamo = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Assets/Characters/MAMO/MAMO_Hero.fbx"));
            Transform visualRoot;

            if (hasAuthenticMamo)
            {
                GameObject mamoModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/MAMO/MAMO_Hero.fbx");
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(mamoModel, player.transform);
                inst.name = "MAMO_AuthenticModel";
                inst.transform.localPosition = Vector3.zero;
                visualRoot = inst.transform;
                Debug.Log("[MAMO] Loaded authentic MAMO_Hero.fbx into player rig.");
            }
            else
            {
                GameObject proxy = CreateLodObject(player.transform, "MAMO_HolographicRig_AwaitingAsset",
                    new[]
                    {
                        "Assets/Characters/MAMO/MAMO_HolographicRig_LOD0.obj",
                        "Assets/Characters/MAMO/MAMO_HolographicRig_LOD1.obj"
                    },
                    a.MatMamoProxy,
                    new[] { 0.35f, 0.05f });
                visualRoot = proxy.transform;
                Debug.LogWarning("[MAMO] Authentic MAMO_Hero.fbx not found; mounted neutral sculpted holographic rig (awaiting user asset).");
            }

            // Weapon socket + ChronoCarbine rifle
            GameObject weaponSocket = new GameObject("WeaponSocket");
            weaponSocket.transform.SetParent(player.transform, false);
            weaponSocket.transform.localPosition = new Vector3(0.30f, 1.18f, 0.34f);

            CreateLodObject(weaponSocket.transform, "ChronoCarbine",
                new[]
                {
                    "Assets/Models/Weapons/ChronoCarbine_LOD0.obj",
                    "Assets/Models/Weapons/ChronoCarbine_LOD1.obj"
                },
                a.MatWeapon,
                new[] { 0.25f, 0.04f });

            GameObject muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(weaponSocket.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.05f, 0.62f);

            // Chrono aura socket & expanding time-dilation sphere
            GameObject auraSocket = new GameObject("ChronoAuraSocket");
            auraSocket.transform.SetParent(player.transform, false);
            auraSocket.transform.localPosition = new Vector3(0f, 1.1f, 0f);

            GameObject chronoSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            chronoSphere.name = "ChronoFieldVisual";
            chronoSphere.transform.SetParent(player.transform, false);
            chronoSphere.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            chronoSphere.transform.localScale = Vector3.zero;
            Object.DestroyImmediate(chronoSphere.GetComponent<Collider>());
            chronoSphere.GetComponent<Renderer>().sharedMaterial = a.MatChronoEnergy;
            chronoSphere.SetActive(false);

            var adapter = player.AddComponent<MamoCharacterVisualAdapter>();
            adapter.ConfigureSockets(visualRoot, weaponSocket.transform, auraSocket.transform, !hasAuthenticMamo);

            var actor = player.AddComponent<DamageableActor>();
            actor.Initialize("Player", ActorTeam.Player, 120f, 0.05f);

            player.AddComponent<WeaponController>();
            var chrono = player.AddComponent<ChronoPowerController>();
            chrono.SetFieldVisual(chronoSphere.transform);

            player.AddComponent<ThirdPersonController>();
            return player;
        }

        private static void BuildArenaHudCanvas(SmoothFollowCamera followCam)
        {
            Canvas canvas = CreateLandscapeCanvas("BattleArenaHUD");
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Full-screen subtle cyan Chrono tint vignette when active
            Image vignette = CreateImage(canvas.transform, "ChronoVignette", new Color(0.08f, 0.72f, 0.96f, 0.14f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            vignette.raycastTarget = false;
            vignette.enabled = false;

            // Right-half touch look drag zone (sits behind action buttons)
            GameObject lookObj = new GameObject("TouchLookZone", typeof(RectTransform), typeof(Image), typeof(TouchLookZone));
            lookObj.transform.SetParent(canvas.transform, false);
            RectTransform lookRt = lookObj.GetComponent<RectTransform>();
            lookRt.anchorMin = new Vector2(0.35f, 0f);
            lookRt.anchorMax = Vector2.one;
            lookRt.offsetMin = Vector2.zero;
            lookRt.offsetMax = Vector2.zero;
            Image lookImg = lookObj.GetComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0f);
            lookObj.GetComponent<TouchLookZone>().SetCamera(followCam);

            // Center crosshair & hitmarker
            Image crosshair = CreateImage(canvas.transform, "Crosshair", new Color(1f, 1f, 1f, 0.8f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f));
            crosshair.raycastTarget = false;
            Image hitmarker = CreateImage(canvas.transform, "Hitmarker", AccentCyan,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            hitmarker.raycastTarget = false;
            hitmarker.enabled = false;

            // Top-left: Health + Chrono energy bars
            Slider hpBar = CreateSlider(canvas.transform, "HealthSlider", new Vector2(0.16f, 0.93f), new Vector2(360f, 28f), 0f, 120f, 120f, AccentGreen);
            Text hpLbl = CreateText(canvas.transform, "HealthText", "HP 120/120", font, 20, Color.white,
                new Vector2(0.16f, 0.93f), new Vector2(340f, 28f), TextAnchor.MiddleCenter);

            Slider energyBar = CreateSlider(canvas.transform, "ChronoSlider", new Vector2(0.16f, 0.87f), new Vector2(360f, 22f), 0f, 100f, 100f, AccentCyan);
            Text energyLbl = CreateText(canvas.transform, "ChronoText", "CHRONO 100%", font, 16, Color.white,
                new Vector2(0.16f, 0.87f), new Vector2(340f, 22f), TextAnchor.MiddleCenter);

            // Top-center: Zone & Kill Feed
            Text zoneLbl = CreateText(canvas.transform, "ZoneText", "ZONE: 56m", font, 22, AccentCyan,
                new Vector2(0.5f, 0.93f), new Vector2(260f, 34f), TextAnchor.MiddleCenter);
            Text feedLbl = CreateText(canvas.transform, "FeedText", "", font, 20, new Color(1f, 0.92f, 0.55f),
                new Vector2(0.5f, 0.84f), new Vector2(680f, 34f), TextAnchor.MiddleCenter);

            // Top-right: Kills, Enemies Remaining, Pause button
            Text killsLbl = CreateText(canvas.transform, "KillsText", "KILLS: 0", font, 24, Color.white,
                new Vector2(0.75f, 0.93f), new Vector2(200f, 36f), TextAnchor.MiddleRight);
            Text aliveLbl = CreateText(canvas.transform, "RemainingText", "ENEMIES: 11", font, 24, AccentRed,
                new Vector2(0.87f, 0.93f), new Vector2(220f, 36f), TextAnchor.MiddleRight);
            Button pauseBtn = CreateButton(canvas.transform, "PauseButton", "II", font, 24,
                BgDark, new Vector2(0.955f, 0.925f), new Vector2(72f, 68f));

            // Bottom-center: Ammo & Reload text
            Text ammoLbl = CreateText(canvas.transform, "AmmoText", "30 / 150", font, 34, Color.white,
                new Vector2(0.5f, 0.08f), new Vector2(280f, 48f), TextAnchor.MiddleCenter);
            Text reloadLbl = CreateText(canvas.transform, "ReloadText", "", font, 22, AccentCyan,
                new Vector2(0.5f, 0.145f), new Vector2(280f, 32f), TextAnchor.MiddleCenter);

            // Left-bottom: Multi-touch Virtual Joystick
            Image joyBg = CreateImage(canvas.transform, "JoystickBase", new Color(1f, 1f, 1f, 0.18f),
                new Vector2(0.12f, 0.22f), new Vector2(0.12f, 0.22f), Vector2.zero, new Vector2(230f, 230f));
            Image joyHandle = CreateImage(joyBg.transform, "JoystickHandle", new Color(0.14f, 0.85f, 0.98f, 0.72f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));
            MobileJoystick joystick = joyBg.gameObject.AddComponent<MobileJoystick>();
            joystick.Configure(joyBg.rectTransform, joyHandle.rectTransform, 82f);

            // Right-bottom: Action Touch Controls
            Button fireObj = CreateButton(canvas.transform, "FireButton", "FIRE", font, 28,
                new Color(0.88f, 0.22f, 0.18f, 0.88f), new Vector2(0.88f, 0.24f), new Vector2(168f, 168f));
            HoldButtonHandler fireHold = fireObj.gameObject.AddComponent<HoldButtonHandler>();

            Button aimObj = CreateButton(canvas.transform, "AimButton", "AIM", font, 22,
                new Color(0.16f, 0.34f, 0.56f, 0.85f), new Vector2(0.76f, 0.34f), new Vector2(118f, 118f));
            HoldButtonHandler aimHold = aimObj.gameObject.AddComponent<HoldButtonHandler>();

            Button reloadBtn = CreateButton(canvas.transform, "ReloadButton", "RELOAD", font, 19,
                ButtonNeutral, new Vector2(0.76f, 0.14f), new Vector2(124f, 84f));
            Button jumpBtn = CreateButton(canvas.transform, "JumpButton", "JUMP", font, 20,
                ButtonNeutral, new Vector2(0.90f, 0.45f), new Vector2(116f, 96f));
            Button chronoBtn = CreateButton(canvas.transform, "ChronoButton", "CHRONO", font, 20,
                new Color(0.06f, 0.62f, 0.84f, 0.92f), new Vector2(0.65f, 0.22f), new Vector2(138f, 128f));

            GameHudUI hud = canvas.gameObject.AddComponent<GameHudUI>();
            hud.ConfigureHud(hpBar, hpLbl, energyBar, energyLbl, ammoLbl, reloadLbl,
                killsLbl, aliveLbl, feedLbl, zoneLbl, hitmarker, vignette,
                joystick, fireHold, aimHold, reloadBtn, jumpBtn, chronoBtn, pauseBtn);

            // Pause Overlay
            GameObject pausePanel = CreatePanel(canvas.transform, "PausePanel", PanelDark,
                new Vector2(0.5f, 0.5f), new Vector2(560f, 520f));
            CreateText(pausePanel.transform, "PauseTitle", "PAUSED", font, 42, AccentCyan,
                new Vector2(0.5f, 0.86f), new Vector2(420f, 56f), TextAnchor.MiddleCenter);
            Button resumeBtn = CreateButton(pausePanel.transform, "ResumeBtn", "RESUME", font, 24,
                new Color(0.08f, 0.56f, 0.72f, 0.96f), new Vector2(0.5f, 0.66f), new Vector2(360f, 70f));
            Button gfxBtn = CreateButton(pausePanel.transform, "GraphicsBtn", "GRAPHICS: BALANCED", font, 20,
                ButtonNeutral, new Vector2(0.5f, 0.49f), new Vector2(360f, 64f));
            Text gfxBtnLbl = gfxBtn.GetComponentInChildren<Text>();
            Button restartBtn = CreateButton(pausePanel.transform, "RestartBtn", "RESTART MATCH", font, 22,
                ButtonNeutral, new Vector2(0.5f, 0.33f), new Vector2(360f, 64f));
            Button menuBtn = CreateButton(pausePanel.transform, "MainMenuBtn", "MAIN MENU", font, 22,
                new Color(0.45f, 0.16f, 0.16f, 0.95f), new Vector2(0.5f, 0.16f), new Vector2(360f, 64f));

            // Victory / Defeat Summary Overlay
            GameObject resultPanel = CreatePanel(canvas.transform, "ResultPanel", PanelDark,
                new Vector2(0.5f, 0.5f), new Vector2(620f, 480f));
            Text resultTitle = CreateText(resultPanel.transform, "ResultTitle", "VICTORY", font, 46, AccentCyan,
                new Vector2(0.5f, 0.80f), new Vector2(540f, 68f), TextAnchor.MiddleCenter);
            Text resultStats = CreateText(resultPanel.transform, "ResultStats", "KILLS: 0", font, 26, Color.white,
                new Vector2(0.5f, 0.55f), new Vector2(500f, 150f), TextAnchor.MiddleCenter);
            Button playAgainBtn = CreateButton(resultPanel.transform, "PlayAgainBtn", "PLAY AGAIN", font, 24,
                new Color(0.08f, 0.56f, 0.72f, 0.96f), new Vector2(0.30f, 0.22f), new Vector2(240f, 70f));
            Button resultMenuBtn = CreateButton(resultPanel.transform, "ResultMenuBtn", "MAIN MENU", font, 24,
                ButtonNeutral, new Vector2(0.70f, 0.22f), new Vector2(240f, 70f));

            PauseMenuUI pauseUi = canvas.gameObject.AddComponent<PauseMenuUI>();
            pauseUi.Configure(pausePanel, resumeBtn, restartBtn, menuBtn, gfxBtn, gfxBtnLbl,
                resultPanel, resultTitle, resultStats, playAgainBtn, resultMenuBtn);
        }

        private static Mesh LoadMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh != null) return mesh;
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Mesh m) return m;
            }
            return null;
        }

        private static GameObject CreateMeshNode(string name, string objPath, Material mat)
        {
            GameObject go = new GameObject(name);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = LoadMesh(objPath);
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateLodObject(Transform parent, string name, string[] objPaths, Material mat, float[] screenHeights)
        {
            GameObject root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);

            LODGroup group = root.AddComponent<LODGroup>();
            LOD[] lods = new LOD[objPaths.Length];
            for (int i = 0; i < objPaths.Length; i++)
            {
                GameObject child = CreateMeshNode(name + "_LOD" + i, objPaths[i], mat);
                child.transform.SetParent(root.transform, false);
                Renderer[] renderers = child.GetComponents<Renderer>();
                lods[i] = new LOD(screenHeights[i], renderers);
            }
            group.SetLODs(lods);
            group.RecalculateBounds();
            return root;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static Canvas CreateLandscapeCanvas(string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            return c;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color, Vector2 anchor, Vector2 size)
        {
            Image img = CreateImage(parent, name, color, anchor, anchor, Vector2.zero, size);
            return img.gameObject;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(Transform parent, string name, string value, Font font, int size, Color color, Vector2 anchor, Vector2 rectSize, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = rectSize;
            Text t = go.GetComponent<Text>();
            t.text = value;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.color = bgColor;
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            CreateText(go.transform, "Label", label, font, fontSize, Color.white, new Vector2(0.5f, 0.5f), size - new Vector2(12f, 8f), TextAnchor.MiddleCenter);
            return btn;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 anchor, Vector2 size, float min, float max, float val, Color fillColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = size;

            Image bg = CreateImage(go.transform, "Background", new Color(0.05f, 0.08f, 0.12f, 0.85f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = false;

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            Image fill = CreateImage(fillArea.transform, "Fill", fillColor,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.raycastTarget = false;

            Slider slider = go.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }
    }
}
#endif
