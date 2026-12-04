using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace StrikeZone.EditorTools
{
    /// <summary>
    /// Menu: Strike Zone > Build Bowling Alley Scene.
    /// Builds Assets/Scenes/BowlingAlley.unity: a playable alley at real-world scale (spec.md, sections 4-9).
    ///
    /// Art-safe: materials, textures, meshes, prefabs, physics materials and config assets are only
    /// created when they are MISSING. Edit them freely; re-running the menu keeps your changes.
    /// The scene file itself IS rebuilt from scratch, so put art changes in those assets, not in the scene.
    ///
    /// Anything that must survive a rebuild is created here in code. Each feature has its own file:
    ///   BowlingAlleySetup.Meters.cs       placement and power meters
    ///   BowlingAlleySetup.Cameras.cs      camera rig
    ///   BowlingAlleySetup.Audio.cs        sound effects and music
    ///   BowlingAlleySetup.Celebration.cs  strike / spare celebrations
    ///   BowlingAlleySetup.Background.cs   the lanes either side, with their simulated games
    ///   BowlingAlleySetup.Room.cs         ceiling, walls, ball returns, lights, reflections
    ///   BowlingAlleySetup.Masking.cs      the painted panels above the pins
    ///   BowlingAlleySetup.ScoreTvs.cs     the TVs over each lane
    ///   BowlingAlleySetup.Meshes.cs       the rounded shapes everything is made of
    ///   BowlingAlleySetup.Textures.cs     wood textures
    /// </summary>
    public static partial class BowlingAlleySetup
    {
        public const string SceneName = "BowlingAlley";
        const string ScenePath = "Assets/Scenes/" + SceneName + ".unity";
        const string TitleScenePath = "Assets/Scenes/TitleScreen.unity";
        const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        const string LaneDir = "Assets/StrikeZone/Lane";
        const string MatDir = LaneDir + "/Materials";
        const string TexDir = LaneDir + "/Textures";
        const string PhysDir = LaneDir + "/Physics";
        const string MeshDir = LaneDir + "/Meshes";
        const string PrefabDir = LaneDir + "/Prefabs";
        const string BallDir = LaneDir + "/Balls";
        const string ConfigPath = LaneDir + "/LaneConfig.asset";
        const string LaneTexPath = TexDir + "/Lane.png";
        const string PinPrefabPath = PrefabDir + "/Pin.prefab";
        const string BallPrefabPath = PrefabDir + "/Ball.prefab";

        // Geometry in meters (spec.md, section 4). Origin = center of the foul line, lane runs along +Z.
        const float LaneWidth = 1.0668f;
        const float HalfLane = LaneWidth / 2f;
        const float HeadPinZ = 18.288f;
        const float PitEdgeZ = 19.156f;
        const float GutterWidth = 0.235f;
        const float ApproachLength = 4.572f;
        const float BallRadius = 0.109f;
        const float PinSpacing = 0.3048f;
        const float RowSpacing = 0.26397f;
        const int BoardCount = 39;
        const float NeighborOffset = 1.72f;

        // Simplified pin outline (radius, height) from base to top, for the collider only.
        static readonly Vector2[] PinProfile =
        {
            new(0f, 0f), new(0.026f, 0f), new(0.045f, 0.04f), new(0.06f, 0.11f), new(0.055f, 0.17f),
            new(0.034f, 0.23f), new(0.022f, 0.26f), new(0.024f, 0.29f), new(0.031f, 0.33f),
            new(0.028f, 0.36f), new(0.016f, 0.378f), new(0f, 0.381f),
        };

        [MenuItem("Strike Zone/Build Bowling Alley Scene")]
        public static void Build()
        {
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Strike Zone",
                    "Rebuild BowlingAlley.unity from scratch?\n\nChanges made directly in that scene are lost. " +
                    "Materials, textures, prefabs and other assets in Assets/StrikeZone/Lane are kept.",
                    "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildScene();
        }

        /// <summary>Does the actual rebuild, with no questions asked. Build() is the menu entry that confirms first.</summary>
        static void BuildScene()
        {
            PointPlayButtonAtAlley();
            ApplyPhysicsSettings();

            foreach (var dir in new[] { MatDir, TexDir, PhysDir, MeshDir, PrefabDir, BallDir }) EnsureFolder(dir);
            var a = new Assets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupEnvironment();

            var cam = BuildCamera();
            BuildLights();
            BuildLook(cam);

            var alley = new GameObject("Alley").transform;
            BuildLane(Group("Lane", alley), 0f, a, true);
            BuildBackgroundLanes(alley, a);
            BuildSurroundings(alley, a);
            BuildMasking(alley, a);
            BuildRoom(alley, a);

            var lane = BuildGameplay(a);

            new GameObject("Scene Flow").AddComponent<ReturnToTitle>();
            var game = lane.gameObject.AddComponent<BowlingGame>();
            var hud = BuildHud();
            game.hud = hud;
            game.scoreTv = BuildScoreTv(alley, 0f, PlayerLane, a);

            // One call per feature. Each lives in its own BowlingAlleySetup.<Feature>.cs file.
            BuildMeters(hud, lane);
            BuildCameras(cam, lane, game);
            BuildAudio(lane, game);
            BuildCelebration(lane, game, hud);

            EditorSceneManager.SaveScene(scene, ScenePath);
            BakeReflections(alley);
            EditorSceneManager.SaveScene(scene, ScenePath);
            UpdateBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Strike Zone: bowling alley built at " + ScenePath + ". Press Play here to test, or start from TitleScreen.");
        }

        // ---------- Gameplay objects ----------

        static BowlingLane BuildGameplay(Assets a)
        {
            var root = new GameObject("Bowling Lane");
            var lane = root.AddComponent<BowlingLane>();

            var setterGo = new GameObject("Pin Setter");
            setterGo.transform.SetParent(root.transform, false);
            var setter = setterGo.AddComponent<PinSetter>();
            setter.config = a.config;
            setter.pinPrefab = a.pinPrefab.GetComponent<Pin>();
            for (int i = 0; i < 10; i++)
            {
                var pinGo = (GameObject)PrefabUtility.InstantiatePrefab(a.pinPrefab, setterGo.transform);
                pinGo.name = "Pin " + (i + 1);
                pinGo.transform.position = a.config.PinHome(i);
                pinGo.GetComponent<Pin>().number = i + 1;
            }

            var ballGo = (GameObject)PrefabUtility.InstantiatePrefab(a.ballPrefab, root.transform);
            ballGo.transform.position = new Vector3(a.config.BoardToX(a.config.startBoard), BallRadius + 0.001f, a.config.ballStartZ);
            var ball = ballGo.GetComponent<BowlingBall>();

            var pit = new GameObject("Pit Trigger");
            pit.transform.SetParent(root.transform, false);
            pit.transform.position = new Vector3(0f, -0.26f, 19.70f);
            var pitBox = pit.AddComponent<BoxCollider>();
            pitBox.isTrigger = true;
            pitBox.size = new Vector3(5.2f, 0.48f, 1.10f);
            pit.AddComponent<PitTrigger>();

            lane.config = a.config;
            lane.ball = ball;
            lane.pinSetter = setter;
            lane.startingBall = a.balls[1];

            var debugGo = new GameObject("Debug Thrower");
            debugGo.transform.SetParent(root.transform, false);
            var debug = debugGo.AddComponent<DebugThrower>();
            debug.lane = lane;
            debug.balls = a.balls;

            return lane;
        }

        // ---------- Title screen, build list, project settings ----------

        static void PointPlayButtonAtAlley()
        {
            if (!File.Exists(TitleScenePath)) return;
            var title = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            var play = title.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<MenuButton>(true))
                .FirstOrDefault(b => b.name == "PLAY");
            if (play == null || play.sceneToLoad == SceneName) return;

            play.sceneToLoad = SceneName;
            EditorUtility.SetDirty(play);
            EditorSceneManager.MarkSceneDirty(title);
            EditorSceneManager.SaveScene(title);
        }

        static void UpdateBuildScenes()
        {
            var keep = EditorBuildSettings.scenes
                .Where(s => s.path != TitleScenePath && s.path != ScenePath)
                .Select(s => s.path == SampleScenePath ? new EditorBuildSettingsScene(s.path, false) : s)
                .ToList();
            int i = 0;
            if (File.Exists(TitleScenePath)) keep.Insert(i++, new EditorBuildSettingsScene(TitleScenePath, true));
            keep.Insert(i, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = keep.ToArray();
        }

        /// <summary>spec.md, section 5.1.</summary>
        static void ApplyPhysicsSettings()
        {
            var time = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            SetFloat(time, "Fixed Timestep", 0.01f);
            time.ApplyModifiedPropertiesWithoutUndo();
            Time.fixedDeltaTime = 0.01f;

            var physics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0]);
            SetInt(physics, "m_DefaultSolverIterations", 12);
            SetInt(physics, "m_DefaultSolverVelocityIterations", 4);
            SetFloat(physics, "m_BounceThreshold", 1f);
            SetFloat(physics, "m_DefaultMaxAngularSpeed", 100f);
            physics.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
            else Debug.LogWarning("Strike Zone: couldn't find project setting " + name + ". Set it by hand (spec.md 5.1).");
        }

        static void SetInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
            else Debug.LogWarning("Strike Zone: couldn't find project setting " + name + ". Set it by hand (spec.md 5.1).");
        }

        // ---------- Environment, camera, lights, HUD ----------

        static void SetupEnvironment()
        {
            RenderSettings.skybox = null;
            // Light bounced off the pale lanes is what brightens the ceiling, so the color from below is the strongest.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.25f, 0.23f, 0.26f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.34f, 0.31f);
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.48f, 0.38f);
            RenderSettings.fog = false;
        }

        static GameObject BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#15121F");
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 80f;
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 0.62f, -2.0f);
            go.transform.LookAt(new Vector3(0f, 0.15f, HeadPinZ));
            return go;
        }

        static Light NewLight(string name, Transform parent, LightType type, Color color, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            return l;
        }

        static Canvas BuildHud()
        {
            var canvasGo = new GameObject("HUD", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var font = TMP_Settings.defaultFontAsset;
            if (font != null)
            {
                HudText(canvasGo.transform, "Back Hint", "ESC  BACK TO TITLE",
                    new Vector2(0f, 0f), new Vector2(40f, 40f), TextAlignmentOptions.BottomLeft, font);
            }

            return canvas;
        }

        static void HudText(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, TextAlignmentOptions align, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = 26;
            t.characterSpacing = 4;
            t.color = new Color32(255, 246, 230, 220);
            t.alignment = align;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1200f, 40f);
        }

        // ---------- Alley geometry (spec.md, section 4.5) ----------

        static void BuildLane(Transform parent, float x, Assets a, bool main)
        {
            Box("Lane Bed", parent, new Vector3(x, -0.025f, PitEdgeZ / 2f), new Vector3(LaneWidth, 0.05f, PitEdgeZ), a.wood, null);

            var surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
            surface.name = "Lane Surface";
            surface.transform.SetParent(parent, false);
            surface.transform.position = new Vector3(x, 0.0005f, PitEdgeZ / 2f);
            surface.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            surface.transform.localScale = new Vector3(LaneWidth, PitEdgeZ, 1f);
            Object.DestroyImmediate(surface.GetComponent<Collider>());
            surface.GetComponent<MeshRenderer>().sharedMaterial = a.laneSurface;

            // A curved channel to look at, and for the player's lane a flat floor for the ball to roll on.
            float gx = HalfLane + GutterWidth / 2f;
            for (int s = -1; s <= 1; s += 2)
            {
                string side = s < 0 ? "Gutter L" : "Gutter R";
                Shape(side, parent, new Vector3(x + s * gx, 0f, 0f), GutterMesh(), a.gutter);
                if (main)
                    Box(side + " Floor", parent, new Vector3(x + s * gx, -0.073f, 9.8f), new Vector3(GutterWidth, 0.05f, 19.6f), null, a.physLane);
            }

            if (!main) return;

            // One collider for the whole ball path, starting under the approach, so the ball never hits a seam.
            var col = new GameObject("Lane Collider");
            col.transform.SetParent(parent, false);
            var box = col.AddComponent<BoxCollider>();
            box.center = new Vector3(x, -0.025f, (PitEdgeZ - 0.6f) / 2f);
            box.size = new Vector3(LaneWidth, 0.05f, PitEdgeZ + 0.6f);
            box.sharedMaterial = a.physLane;

            // Colliders only. BuildDividers makes the part you see.
            for (int s = -1; s <= 1; s += 2)
            {
                Box(s < 0 ? "Divider L" : "Divider R", parent, new Vector3(s * 0.86f, 0f, 9.0f),
                    new Vector3(0.183f, 0.06f, 23.0f), null, a.physKickback);
                Box(s < 0 ? "Kickback L" : "Kickback R", parent, new Vector3(s * 0.82f, 0.25f, 18.75f),
                    new Vector3(0.05f, 0.6f, 1.7f), null, a.physKickback);
            }
        }

        /// <summary>A shallow arc, as deep as the gutter floor the ball rolls on.</summary>
        static Mesh GutterMesh()
        {
            const float depth = 0.048f, half = GutterWidth / 2f;
            const float radius = (half * half + depth * depth) / (2f * depth);
            var arc = new Vector2[17];
            for (int i = 0; i < arc.Length; i++)
            {
                float x = Mathf.Lerp(-half, half, i / (arc.Length - 1f));
                arc[i] = new Vector2(x, radius - depth - Mathf.Sqrt(radius * radius - x * x));
            }
            return Extrude("Gutter", arc, PitEdgeZ);
        }

        static void BuildSurroundings(Transform parent, Assets a)
        {
            float width = RoomHalfWidth * 2f;
            Box("Approach", parent, new Vector3(0f, -0.025f, -ApproachLength / 2f), new Vector3(width, 0.05f, ApproachLength), a.approach, a.physLane, 0.002f);
            Box("Foul Line", parent, new Vector3(0f, 0.0005f, -0.012f), new Vector3(width, 0.002f, 0.024f), a.trim, null);
            Box("Floor", parent, new Vector3(0f, -0.16f, 4.575f), new Vector3(30f, 0.1f, 29.15f), a.floor, null);
            Box("Pit Floor", parent, new Vector3(0f, -0.5f, 19.70f), new Vector3(AlleyWidth, 0.05f, 1.10f), a.pit, a.physCushion);
            Box("Back Cushion", parent, new Vector3(0f, 0.10f, 20.25f), new Vector3(AlleyWidth, 1.2f, 0.10f), a.cushion, a.physCushion);
            Box("Pit Curtain", parent, new Vector3(0f, 1.5f, 20.34f), new Vector3(width, 4f, 0.06f), a.cushion, null);
        }

        /// <summary>
        /// A box with rounded edges. Pass a physics material to give it a collider (always a plain, square box),
        /// or null for looks only. Pass no material for a collider you can't see.
        /// </summary>
        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, PhysicsMaterial phys, float radius = 0.01f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            if (mat != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = RoundedBox(size, radius);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            if (phys != null)
            {
                var box = go.AddComponent<BoxCollider>();
                box.size = size;
                box.sharedMaterial = phys;
            }
            return go;
        }

        static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ---------- Assets (created only when missing) ----------

        class Assets
        {
            public readonly LaneConfig config;
            public readonly Material wood, laneSurface, approach, gutter, divider, kickback, floor, pit, cushion,
                masking, numberBar, wall, ceiling, trim, chrome, tvBody, pinWhite, pinStripe, ballHole,
                glowWhite, glowWarm, glowPink, glowTeal;
            public readonly PhysicsMaterial physLane, physBall, physPin, physKickback, physCushion;
            public readonly BallSpec[] balls;
            public readonly GameObject pinPrefab, ballPrefab;

            public Assets()
            {
                config = LoadOrCreate<LaneConfig>(ConfigPath, _ => { });

                var laneTex = LaneTexture();
                var planks = PlankTexture();
                wood = Mat("Wood", Hex("#C99A62"), 0.4f);
                laneSurface = Mat("LaneSurface", Color.white, 0.95f, 0f, laneTex);
                approach = Mat("Approach", Hex("#F3CE9C"), 0.8f, 0f, planks, new Vector2(2.4f, 0.3f));
                gutter = Mat("Gutter", Hex("#3A3942"), 0.4f);
                divider = Mat("Divider", Hex("#34323E"), 0.55f);
                kickback = Mat("Kickback", Hex("#1D1828"), 0.45f);
                floor = Mat("Floor", Hex("#2A2338"), 0.5f);
                pit = Mat("Pit", Hex("#050408"), 0.1f);
                cushion = Mat("Cushion", Hex("#142038"), 0.1f, 0f, null, null, Hex("#2A2FA0") * 0.12f);
                masking = Mat("MaskingUnit", Color.white, 0.35f, 0f, TuneTexture(MuralPath, TextureWrapMode.Clamp), null, Color.white * 0.4f);
                numberBar = Mat("NumberBar", Hex("#5A22A0"), 0.75f, 0.1f);
                wall = Mat("BackWall", Hex("#C08A55"), 0.35f, 0f, planks, new Vector2(0.8f, 0.3f));
                ceiling = Mat("Ceiling", Hex("#6E4A32"), 0.3f, 0f, planks, new Vector2(0.7f, 0.25f));
                trim = Mat("Trim", Hex("#221C2C"), 0.5f);
                chrome = Mat("Chrome", Hex("#C8CAD2"), 0.8f, 0.9f);
                tvBody = Mat("TvBody", Hex("#0B0B0F"), 0.8f);
                glowWhite = Mat("GlowWhite", Color.white, 0.2f, 0f, null, null, Hex("#FFF2DC") * 1.6f);
                glowWarm = Mat("GlowWarm", Color.white, 0.2f, 0f, null, null, Hex("#FFDDA8") * 3f);
                glowPink = Mat("GlowPink", Hex("#FF4FA0"), 0.2f, 0f, null, null, Hex("#FF3D9A") * 1.8f);
                glowTeal = Mat("GlowTeal", Hex("#3FE0D0"), 0.2f, 0f, null, null, Hex("#25D8D0") * 1.5f);
                pinWhite = Mat("Pin", Hex("#FBFAF6"), 0.7f);
                pinStripe = Mat("PinStripe", Hex("#D8343A"), 0.6f);
                ballHole = Mat("BallHole", Hex("#0A1830"), 0.1f);

                physLane = Phys("LaneSurface", 0.04f, 0.04f, 0f);
                physBall = Phys("Ball", 0.10f, 0.10f, 0.05f);
                physPin = Phys("Pin", 0.35f, 0.40f, 0.40f);
                physKickback = Phys("Kickback", 0.20f, 0.20f, 0.50f);
                physCushion = Phys("Cushion", 0.60f, 0.60f, 0.05f);

                balls = new[]
                {
                    Ball("Ball_08lb", "8 lb", 3.6f, new Vector2(7f, 9f), 1.25f, Mat("Ball08", Hex("#E8605A"), 0.85f, 0.15f)),
                    Ball("Ball_12lb", "12 lb", 5.4f, new Vector2(6f, 8.5f), 1.0f, Mat("Ball12", Hex("#2F7FD6"), 0.85f, 0.15f)),
                    Ball("Ball_16lb", "16 lb", 7.3f, new Vector2(5f, 8f), 0.75f, Mat("Ball16", Hex("#3C3489"), 0.85f, 0.15f)),
                };

                pinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PinPrefabPath);
                if (pinPrefab == null) pinPrefab = MakePinPrefab(this);
                ballPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BallPrefabPath);
                if (ballPrefab == null) ballPrefab = MakeBallPrefab(this);
            }
        }

        static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static BallSpec Ball(string file, string label, float mass, Vector2 speed, float control, Material mat) =>
            LoadOrCreate<BallSpec>(BallDir + "/" + file + ".asset", b =>
            {
                b.displayName = label;
                b.massKg = mass;
                b.speedRange = speed;
                b.control = control;
                b.material = mat;
            });

        static Material Mat(string name, Color color, float smoothness, float metallic = 0f, Texture2D map = null,
            Vector2? tiling = null, Color glow = default)
        {
            string path = MatDir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (map != null)
            {
                mat.mainTexture = map;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", map);
                mat.mainTextureScale = tiling ?? Vector2.one;
            }
            if (glow.maxColorComponent > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                mat.SetColor("_EmissionColor", glow);
                mat.SetTexture("_EmissionMap", map);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static PhysicsMaterial Phys(string name, float dynamicFriction, float staticFriction, float bounciness)
        {
            string path = PhysDir + "/" + name + ".physicsMaterial";
            var existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (existing != null) return existing;

            var m = new PhysicsMaterial(name)
            {
                dynamicFriction = dynamicFriction,
                staticFriction = staticFriction,
                bounciness = bounciness,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Average,
            };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>The simple pin shape used for collisions. DressPin makes the one you see.</summary>
        static Mesh PinColliderMesh(int segments)
        {
            string path = MeshDir + "/PinCollider.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            int rings = PinProfile.Length, cols = segments + 1;
            var verts = new Vector3[rings * cols];
            var uvs = new Vector2[rings * cols];
            for (int j = 0; j < rings; j++)
            for (int s = 0; s < cols; s++)
            {
                float t = s / (float)segments, ang = t * Mathf.PI * 2f;
                var p = PinProfile[j];
                verts[j * cols + s] = new Vector3(p.x * Mathf.Cos(ang), p.y, p.x * Mathf.Sin(ang));
                uvs[j * cols + s] = new Vector2(t, p.y / PinProfile[rings - 1].y);
            }
            var tris = new System.Collections.Generic.List<int>();
            for (int j = 0; j < rings - 1; j++)
            for (int s = 0; s < segments; s++)
            {
                int a = j * cols + s, b = a + 1, c = a + cols, d = c + 1;
                tris.AddRange(new[] { a, c, d, a, d, b });
            }
            var mesh = new Mesh { name = "PinCollider", vertices = verts, uv = uvs, triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Pin prefab: physics on the root, art in "Visual", collision in "Collider" (spec.md 4.4).</summary>
        static GameObject MakePinPrefab(Assets a)
        {
            var root = new GameObject("Pin");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1.58f;
            rb.linearDamping = 0.1f;
            rb.angularDamping = 0.3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            root.AddComponent<Pin>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>();
            visual.AddComponent<MeshRenderer>();
            DressPin(visual.transform, a.pinWhite, a.pinStripe);

            var colGo = new GameObject("Collider");
            colGo.transform.SetParent(root.transform, false);
            var mc = colGo.AddComponent<MeshCollider>();
            mc.sharedMesh = PinColliderMesh(12);
            mc.convex = true;
            mc.sharedMaterial = a.physPin;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PinPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Ball prefab: physics on the root, art in "Visual" (swap the Body mesh freely).</summary>
        static GameObject MakeBallPrefab(Assets a)
        {
            var root = new GameObject("Ball");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 5.4f;
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
            var sc = root.AddComponent<SphereCollider>();
            sc.radius = BallRadius;
            sc.sharedMaterial = a.physBall;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(visual.transform, false);
            body.transform.localScale = Vector3.one * BallRadius * 2f;
            Object.DestroyImmediate(body.GetComponent<Collider>());
            var bodyRenderer = body.GetComponent<MeshRenderer>();
            bodyRenderer.sharedMaterial = a.balls[1].material;

            DressBall(visual.transform, a.ballHole);

            var ball = root.AddComponent<BowlingBall>();
            ball.config = a.config;
            ball.visualRenderer = bodyRenderer;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BallPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// Lane art: 39 maple boards, aiming arrows, guide dots, foul line and pin spots.
        /// Row 0 of the image is the foul line; the top row is the pit edge. Only generated if the file is missing.
        /// </summary>
        static Texture2D LaneTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(LaneTexPath);
            if (existing != null) return existing;

            const int px = 16;
            int w = BoardCount * px, h = 4096;
            float ppm = h / PitEdgeZ;
            var pixels = new Color32[w * h];
            var light = new Color32(233, 196, 146, 255);
            var dark = new Color32(224, 184, 132, 255);
            var seam = new Color32(190, 146, 98, 255);
            var mark = new Color32(90, 50, 24, 255);
            var rng = new System.Random(583);
            var boardTint = Enumerable.Range(0, BoardCount).Select(_ => rng.Next(-6, 7)).ToArray();

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int b = x / px;
                var c = b % 2 == 0 ? light : dark;
                int t = boardTint[b];
                c = new Color32((byte)Mathf.Clamp(c.r + t, 0, 255), (byte)Mathf.Clamp(c.g + t, 0, 255), (byte)Mathf.Clamp(c.b + t, 0, 255), 255);
                c = (Color)c * Grain((x % px) / (float)px, y / ppm, b + 1);
                if (x % px == 0) c = seam;
                pixels[y * w + x] = c;
            }

            float BoardX(int board) => w - (board - 0.5f) * px;
            int Row(float meters) => Mathf.RoundToInt(meters * ppm);

            void Disc(float cx, int cy, float r)
            {
                for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                    if (x >= 0 && x < w && y >= 0 && y < h && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        pixels[y * w + x] = mark;
            }

            for (int y = 0; y < Row(0.02f); y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = new Color32(40, 38, 36, 255);

            foreach (var b in new[] { 3, 5, 8, 11, 14, 26, 29, 32, 35, 37 })
                Disc(BoardX(b), Row(2.13f), px * 0.35f);

            foreach (var b in new[] { 5, 10, 15, 20, 25, 30, 35 })
            {
                float d = 4.88f - Mathf.Abs(b - 20) / 5f * 0.305f;
                int baseRow = Row(d), tipRow = Row(d + 0.30f);
                float cx = BoardX(b), half = px * 0.45f;
                for (int y = baseRow; y <= tipRow; y++)
                {
                    float k = 1f - (y - baseRow) / (float)(tipRow - baseRow);
                    for (int x = Mathf.FloorToInt(cx - half * k); x <= Mathf.CeilToInt(cx + half * k); x++)
                        if (x >= 0 && x < w) pixels[y * w + x] = mark;
                }
            }

            float boardsPerMeter = BoardCount / LaneWidth;
            for (int r = 0; r < 4; r++)
            for (int i = 0; i <= r; i++)
                Disc(w / 2f + (i - r / 2f) * PinSpacing * boardsPerMeter * px, Row(HeadPinZ + r * RowSpacing), px * 0.6f);

            return SaveTexture(LaneTexPath, pixels, w, h, TextureWrapMode.Clamp);
        }

        // ---------- Helpers ----------

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
