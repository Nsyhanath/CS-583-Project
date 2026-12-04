using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StrikeZone.EditorTools
{
    /// <summary>The building around the lanes: ceiling, walls, ball returns, lighting and image finishing.</summary>
    public static partial class BowlingAlleySetup
    {
        const float CeilingY = 3.0f;
        const float RoomHalfWidth = 4.95f;
        const float RoomBackZ = -6.5f;
        const float RoomFrontZ = 20.4f;
        const string PostPath = LaneDir + "/AlleyLook.asset";
        const string ReflectionPath = TexDir + "/AlleyReflection.exr";

        static readonly float[] DownlightRows = { -1.5f, 3.2f, 7.4f, 11.6f, 15.4f };

        static void BuildRoom(Transform alley, Assets a)
        {
            var room = Group("Room", alley);
            float length = RoomFrontZ - RoomBackZ, middle = (RoomFrontZ + RoomBackZ) / 2f;

            Box("Ceiling", room, new Vector3(0f, CeilingY + 0.05f, middle), new Vector3(RoomHalfWidth * 2f + 0.2f, 0.1f, length), a.ceiling, null);
            Box("Rear Wall", room, new Vector3(0f, CeilingY / 2f, RoomBackZ), new Vector3(RoomHalfWidth * 2f, CeilingY, 0.1f), a.wall, null);
            foreach (var z in new[] { 0.9f, 5.3f, 9.5f, 13.5f })
                Box("Beam", room, new Vector3(0f, CeilingY - 0.06f, z), new Vector3(RoomHalfWidth * 2f, 0.16f, 0.2f), a.trim, null, 0.03f);

            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * RoomHalfWidth;
                Box("Wall", room, new Vector3(x + s * 0.05f, CeilingY / 2f, middle), new Vector3(0.1f, CeilingY, length), a.wall, null);
                Box("Wainscot", room, new Vector3(x - s * 0.01f, 0.42f, middle), new Vector3(0.05f, 0.88f, length), a.trim, null);
                Box("Rail", room, new Vector3(x - s * 0.03f, 0.88f, middle), new Vector3(0.08f, 0.05f, length), a.trim, null, 0.02f);
                Box("Rail Light", room, new Vector3(x - s * 0.045f, 0.845f, middle), new Vector3(0.014f, 0.012f, length), a.glowPink, null, 0.005f);
                Box("Crown", room, new Vector3(x - s * 0.03f, CeilingY - 0.04f, middle), new Vector3(0.12f, 0.12f, length), a.trim, null, 0.04f);
                Box("Walkway", room, new Vector3(s * (4.392f + RoomHalfWidth) / 2f, -0.02f, 9f), new Vector3(RoomHalfWidth - 4.392f, 0.05f, 18f), a.floor, null);
                foreach (var z in new[] { 0.9f, 5.3f, 9.5f, 13.5f })
                    Box("Column", room, new Vector3(x - s * 0.05f, CeilingY / 2f, z), new Vector3(0.16f, CeilingY, 0.24f), a.trim, null, 0.035f);
            }

            BuildDividers(room, a);
            BuildBallReturn(room, 0.86f, a);

            var ring = Lathe("Downlight Ring", new[]
            {
                new Vector2(0.058f, 0.004f), new Vector2(0.066f, -0.006f), new Vector2(0.08f, -0.006f), new Vector2(0.088f, 0.004f),
            }, 32);
            var lens = Cylinder("Downlight Lens", 0.06f, 0.006f);
            foreach (var z in DownlightRows)
            foreach (var x in new[] { -3.44f, -1.72f, 0f, 1.72f, 3.44f })
            {
                Shape("Downlight", room, new Vector3(x, CeilingY, z), ring, a.chrome);
                Shape("Downlight Glow", room, new Vector3(x, CeilingY - 0.005f, z), lens, a.glowWarm);
            }
        }

        /// <summary>Caps between the lanes with a neon line along the top, ending in a pillar beside the pins.</summary>
        static void BuildDividers(Transform parent, Assets a)
        {
            const float half = 0.092f, round = 0.022f, top = 0.03f;
            var outline = new System.Collections.Generic.List<Vector2> { new(-half, -0.06f) };
            for (int i = 0; i <= 6; i++)
            {
                float angle = Mathf.PI - i / 6f * Mathf.PI / 2f;
                outline.Add(new Vector2(-half + round + round * Mathf.Cos(angle), top - round + round * Mathf.Sin(angle)));
            }
            for (int i = outline.Count - 1; i >= 0; i--) outline.Add(new Vector2(-outline[i].x, outline[i].y));
            var cap = Extrude("Divider Cap", outline.ToArray(), MaskingZ);

            for (int i = 0; i <= LaneCenters.Length; i++)
            {
                float x = LaneCenters[0] + (i - 0.5f) * NeighborOffset;
                Shape("Divider", parent, new Vector3(x, 0f, 0f), cap, a.divider);
                Box("Neon Line", parent, new Vector3(x, top + 0.002f, MaskingZ / 2f + 0.05f), new Vector3(0.016f, 0.01f, MaskingZ - 0.2f),
                    i % 2 == 0 ? a.glowPink : a.glowTeal, null, 0.004f);
                Box("Pin Pillar", parent, new Vector3(x, 0.28f, 18.78f), new Vector3(0.13f, 0.72f, 1.66f), a.kickback, null, 0.02f);
            }
        }

        static void BuildBallReturn(Transform parent, float x, Assets a)
        {
            var unit = Group("Ball Return", parent);
            unit.position = new Vector3(x, 0f, -2.1f);
            GameObject Part(string name, Vector3 at, Vector3 size, float radius, Material mat) =>
                Box(name, unit, unit.position + at, size, mat, null, radius);

            Part("Base", new Vector3(0f, 0.16f, 0.1f), new Vector3(0.2f, 0.34f, 0.8f), 0.05f, a.trim);
            Part("Tray", new Vector3(0f, 0.35f, -0.05f), new Vector3(0.46f, 0.08f, 0.98f), 0.038f, a.tvBody);
            for (int s = -1; s <= 1; s += 2)
                Part("Tray Rim", new Vector3(s * 0.21f, 0.4f, -0.05f), new Vector3(0.045f, 0.06f, 0.94f), 0.02f, a.chrome);
            Part("Hood", new Vector3(0f, 0.33f, 0.6f), new Vector3(0.38f, 0.64f, 0.42f), 0.055f, a.numberBar);

            var mouth = Shape("Mouth", unit, new Vector3(0f, 0.475f, 0.391f), Cylinder("Ball Return Mouth", 0.12f, 0.01f), a.pit);
            mouth.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var ballArt = a.ballPrefab.transform.Find("Visual").gameObject;
            for (int i = 0; i < 5; i++)
            {
                var ball = Object.Instantiate(ballArt, unit);
                ball.name = "House Ball";
                ball.transform.localPosition = new Vector3(i % 2 == 0 ? -0.088f : 0.088f, 0.498f, -0.4f + i * 0.145f);
                ball.transform.localRotation = Quaternion.Euler(i * 71f, i * 133f, i * 47f);
                ball.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterial = a.balls[i % a.balls.Length].material;
            }
        }

        static void BuildLights()
        {
            var lights = new GameObject("Lights").transform;

            var fill = NewLight("Fill (Directional)", lights, LightType.Directional, Hex("#FFE9D0"), 0.25f);
            fill.transform.rotation = Quaternion.Euler(38f, -18f, 0f);
            fill.shadows = LightShadows.None;

            foreach (var z in DownlightRows)
            foreach (var x in new[] { -2.9f, 0f, 2.9f })
            {
                var down = NewLight($"Downlight {x:0} {z:0}", lights, LightType.Spot, Hex("#FFDDB0"), 4.4f);
                down.transform.position = new Vector3(x, CeilingY - 0.05f, z);
                down.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                down.range = 7f;
                down.spotAngle = 125f;
                down.innerSpotAngle = 50f;
                if (x == 0f) CastShadows(down);
            }

            // Pin lights, tucked low enough to shine under the masking unit instead of onto it.
            foreach (var x in LaneCenters)
            {
                var deck = NewLight("Pin Deck Spot", lights, LightType.Spot, Hex("#FFF4E0"), 5f);
                deck.transform.position = new Vector3(x, 0.55f, 16.7f);
                deck.transform.LookAt(new Vector3(x, 0.12f, 18.7f));
                deck.range = 4f;
                deck.spotAngle = 38f;
                deck.innerSpotAngle = 8f;
                if (x == 0f) CastShadows(deck);
            }
        }

        /// <summary>Soft shadows at a size that lets every shadowed light fit in the shadow map.</summary>
        static void CastShadows(Light light)
        {
            light.shadows = LightShadows.Soft;
            var so = new SerializedObject(light.GetUniversalAdditionalLightData());
            so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Glow around bright things, softer highlights, and slightly darker corners.</summary>
        static void BuildLook(GameObject camera)
        {
            var data = camera.GetComponent<Camera>().GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostPath);
                var bloom = Add<Bloom>();
                bloom.threshold.Override(1.05f);
                bloom.intensity.Override(0.45f);
                bloom.scatter.Override(0.6f);
                Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
                var color = Add<ColorAdjustments>();
                color.postExposure.Override(0.25f);
                color.contrast.Override(8f);
                color.saturation.Override(8f);
                Add<Vignette>().intensity.Override(0.2f);
                EditorUtility.SetDirty(profile);

                T Add<T>() where T : VolumeComponent
                {
                    var effect = profile.Add<T>();
                    AssetDatabase.AddObjectToAsset(effect, profile);
                    return effect;
                }
            }
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        /// <summary>
        /// Photographs the room from just above the lane and makes that the scene's reflection, so polished
        /// surfaces mirror the mural and the ceiling lights. Moving things (pins, balls, TVs) are left out.
        /// </summary>
        static void BakeReflections(Transform alley)
        {
            foreach (var r in alley.GetComponentsInChildren<MeshRenderer>())
            {
                bool sideLaneGame = r.GetComponentInParent<BackgroundLane>() != null && r.transform.parent.GetComponent<BackgroundLane>() == null;
                if (!sideLaneGame && r.GetComponentInParent<ScoreTv>() == null)
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic);
            }

            var probe = new GameObject("Reflection Camera").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 0.12f, 9.5f); // near enough for the mural to fill the reflection
            probe.mode = ReflectionProbeMode.Custom;
            probe.resolution = 512;
            probe.nearClipPlane = 0.05f;
            probe.farClipPlane = 40f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = Color.black;
            if (!Lightmapping.BakeReflectionProbe(probe, ReflectionPath)) Debug.LogWarning("Strike Zone: couldn't bake the reflections.");
            Object.DestroyImmediate(probe.gameObject);

            AssetDatabase.ImportAsset(ReflectionPath);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(ReflectionPath);
        }
    }
}
