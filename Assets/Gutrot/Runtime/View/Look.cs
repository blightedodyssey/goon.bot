using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gutrot
{
    /// <summary>Every colour in the game, and the light. Late morning, then the rot drains it.</summary>
    public static class Look
    {
        public static readonly Color Moss = Hex(0x3E7A3A), MossDeep = Hex(0x244C30), MossPale = Hex(0xB7C56A);
        public static readonly Color Skin = Hex(0x6C4584), Flesh = Hex(0x7C2E32), Honey = Hex(0xE2A84A);
        public static readonly Color Plum = Hex(0x6A3A62), Butter = Hex(0xF3E2C0), Bone = Hex(0xE7D8C6);
        public static readonly Color Bell = Hex(0x6E86C8), Mint = Hex(0x6EAF8C), Ash = Hex(0xB3A4B4);
        public static readonly Color Slate = Hex(0x6E808C), SlateDark = Hex(0x3C4C58), Water = Hex(0x3E87A4);
        public static readonly Color Leaf = Hex(0x8AAA3E), Night = Hex(0x1A242C);
        /// <summary>The air. The sky itself follows rot, not this tint.</summary>
        public static Color Haze = Hex(0xC5D6E4), High = Hex(0x1E5EAE);

        public static Material Solid, Gut, Turned, Grass, TwoSided, Inside, InnerWall, OuterSkin, Collar, Petal;
        /// <summary>Shared belly materials. Null until GutBelly loads. Belly is the room, Actor is a threat, Alarm is the flat landing ring, Spike is a painted lane.</summary>
        public static Material Belly, Actor, Alarm, Spike;
        /// <summary>Painted ceiling. Null keeps today's sky.</summary>
        public static Texture BellySky0, BellySky2;
        /// <summary>Width of the painted petal for each unit of its length.</summary>
        public static float PetalShape = 1f;

        static readonly int OrbId = Shader.PropertyToID("_GutOrb"), GlowId = Shader.PropertyToID("_GutGlow"),
                            PeekId = Shader.PropertyToID("_GutPeek");
        // Linear fog colours, set from the lowest row of the three painted skies.
        static Color _Fog0 = new Color(0.74f, 0.85f, 0.93f).linear,
                     _Fog1 = new Color(0.52f, 0.34f, 0.40f).linear,
                     _Fog2 = new Color(0.14f, 0.035f, 0.028f).linear;
        static Texture2D _white;
        public static bool Ortho { get; private set; }
        static readonly int OrthoId = Shader.PropertyToID("_GutOrtho"), CamFwdId = Shader.PropertyToID("_GutCamFwd");

        static Color Hex(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);

        /// <summary>The main colour a kind of food is known by, outside and in.</summary>
        public static Color Of(FoodKind kind)
        {
            switch (kind)
            {
                case FoodKind.Puffcap: return Plum;
                case FoodKind.Pebblet: return Slate;
                case FoodKind.Dewbead: return Water;
                case FoodKind.Ribcurl: return Bone;
                case FoodKind.Thornbud: return Leaf;
                case FoodKind.Glowgrub: return Honey;
                case FoodKind.Tidebell: return Bell;
                case FoodKind.Sneezel: return Mint;
                case FoodKind.Hushmoth: return Ash;
                default: return Butter;
            }
        }

        public static void Build(Camera cam, Transform parent)
        {
            Ortho = cam.orthographic;
            Shader.SetGlobalFloat(OrthoId, Ortho ? 1f : 0f);
            Vector3 camFwd = cam.transform.forward;
            Shader.SetGlobalVector(CamFwdId, new Vector4(camFwd.x, camFwd.y, camFwd.z, 0f));
            Shader soft = Resources.Load<Shader>("GutSoft"), skin = Resources.Load<Shader>("GutSkin");
            Solid = new Material(soft);
            Gut = new Material(soft);
            Gut.SetFloat("_Flesh", 1f);
            Turned = new Material(soft);
            Turned.SetFloat("_Turned", 1f);
            Grass = new Material(soft);
            Grass.SetFloat("_Sway", 1f);
            Grass.SetFloat("_Cull", 0f);
            TwoSided = new Material(soft);
            TwoSided.SetFloat("_Cull", 0f);
            Inside = new Material(soft);
            Inside.SetFloat("_Receive", 0f);
            Inside.SetFloat("_Inside", 1f);

            Shader belly = Resources.Load<Shader>("GutBelly");
            if (belly != null)
            {
                Belly = new Material(belly) { name = "Belly" };
                Belly.SetFloat("_Calm", 1f);
                Belly.SetFloat("_Receive", 1f);
                Actor = new Material(belly) { name = "Belly actor" };
                Actor.SetFloat("_Prop", 1f);
                Actor.SetFloat("_Receive", 1f);
                Alarm = new Material(belly) { name = "Alarm", renderQueue = 2450 };
                Alarm.SetFloat("_Alarm", 1f);
                Alarm.SetFloat("_Receive", 0f);
                Spike = new Material(belly) { name = "Spike", renderQueue = 2450 };
                Spike.SetFloat("_Alarm", 1f);
                Spike.SetFloat("_Spike", 1f);
                Spike.SetFloat("_Receive", 0f);
            }

            var petal = Resources.Load<Texture2D>("Paint/petal_0");
            if (petal != null)
            {
                Petal = new Material(Resources.Load<Shader>("GutCard"));
                PetalShape = petal.width / (float)petal.height;
                Petal.SetTexture("_A", petal);
                Petal.SetTexture("_B", Resources.Load<Texture2D>("Paint/petal_1"));
                Petal.SetTexture("_C", Resources.Load<Texture2D>("Paint/petal_2"));
                Petal.SetFloat("_Aspect", PetalShape);
            }

            InnerWall = SkinMaterial(skin, 0f, CullMode.Front, 3000);
            OuterSkin = SkinMaterial(skin, 1f, CullMode.Back, 3001);
            Collar = SkinMaterial(skin, 2f, CullMode.Off, 3002);
            Collar.SetFloat("_ZWrite", 1f);

            LoadPaint();
            RenderSettings.skybox = new Material(Resources.Load<Shader>("GutSky"));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.92f;
            RenderSettings.sun = sun;
            _sun = sun;
            SetRot(0f);

            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var volume = new GameObject("Post").AddComponent<Volume>();
            volume.transform.SetParent(parent);
            if (Ortho)
            {
                // The painted room carries its own light: no grading, no vignette, no bloom, no fog.
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var tone = profile.Add<Tonemapping>();
                tone.mode.Override(TonemappingMode.None);
                var bloom = profile.Add<Bloom>();
                bloom.intensity.Override(0f);
                bloom.threshold.Override(1.15f);
                bloom.scatter.Override(0.32f);
                var vignette = profile.Add<Vignette>();
                vignette.intensity.Override(0f);
                var grade = profile.Add<ColorAdjustments>();
                grade.saturation.Override(0f);
                grade.postExposure.Override(0f);
                grade.contrast.Override(0f);
                volume.sharedProfile = profile;
            }
            else
            {
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 260f;
                volume.sharedProfile = Resources.Load<VolumeProfile>("Post");
            }
        }

        static Texture2D Paint(string name) => Resources.Load<Texture2D>("Paint/" + name);

        static Texture2D SkyTex(string name, Color top, Color bottom)
        {
            Texture2D t = Paint(name);
            if (t != null) return t;
            t = new Texture2D(1, 2, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(new[] { bottom, top });
            t.Apply();
            return t;
        }

        static Texture2D FlatTex(string name, Color c)
        {
            Texture2D t = Paint(name);
            if (t != null) return t;
            t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        static Texture2D White()
        {
            if (_white != null) return _white;
            _white = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "BellyWhite", wrapMode = TextureWrapMode.Repeat };
            _white.SetPixel(0, 0, Color.white);
            _white.Apply(false, true);
            return _white;
        }

        /// <summary>A tiling belly painting, or null when that file has not arrived.</summary>
        static Texture2D Tile(string name)
        {
            Texture2D t = Paint(name);
            if (t == null) return null;
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        /// <summary>Average of the picture's lowest row, so fog is the colour of the horizon.</summary>
        static Color LowestRow(Texture2D t, Color fallback)
        {
            if (t == null) return fallback.linear;
            RenderTexture rt = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var row = new Texture2D(8, 1, TextureFormat.RGBA32, false);
            row.ReadPixels(new Rect(0, 0, 8, 1), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Color c = row.GetPixel(0, 0);
            for (int i = 1; i < 8; i++) c += row.GetPixel(i, 0);
            c /= 8f;
            Object.Destroy(row);
            return new Color(c.r, c.g, c.b).linear;
        }

        /// <summary>Global textures for the painted sky and surfaces, and fog matched to the sky's lowest row.</summary>
        static void LoadPaint()
        {
            Texture2D s0 = SkyTex("sky_0", Rgb(0.10f, 0.32f, 0.72f), Rgb(0.80f, 0.91f, 0.97f));
            Texture2D s1 = SkyTex("sky_1", Rgb(0.30f, 0.18f, 0.45f), Rgb(0.95f, 0.58f, 0.50f));
            Texture2D s2 = SkyTex("sky_2", Rgb(0.02f, 0.012f, 0.014f), Rgb(0.72f, 0.13f, 0.04f));
            Shader.SetGlobalTexture("_Sky0", s0);
            Shader.SetGlobalTexture("_Sky1", s1);
            Shader.SetGlobalTexture("_Sky2", s2);
            _Fog0 = LowestRow(s0, Rgb(0.74f, 0.85f, 0.93f));
            _Fog1 = LowestRow(s1, Rgb(0.52f, 0.34f, 0.40f));
            _Fog2 = LowestRow(s2, Rgb(0.14f, 0.035f, 0.028f));
            Shader.SetGlobalTexture("_Ground0", FlatTex("ground_0", Rgb(0.28f, 0.44f, 0.18f)));
            Shader.SetGlobalTexture("_Ground2", FlatTex("ground_2", Rgb(0.46f, 0.12f, 0.10f)));
            Shader.SetGlobalTexture("_Meat2", FlatTex("meat_2", Rgb(0.52f, 0.14f, 0.12f)));

            Texture2D floor0 = Tile("bellyfloor_0"), floor2 = Tile("bellyfloor_2");
            Texture2D wall0 = Tile("bellywall_0"), wall2 = Tile("bellywall_2");
            Texture2D meat = Tile("meat_2");
            if (floor2 == null) floor2 = floor0;
            if (floor0 == null) floor0 = floor2;
            if (wall2 == null) wall2 = wall0;
            if (wall0 == null) wall0 = wall2;
            Texture2D blank = White();
            Shader.SetGlobalTexture("_BellyFloor0", floor0 != null ? floor0 : blank);
            Shader.SetGlobalTexture("_BellyFloor2", floor2 != null ? floor2 : blank);
            Shader.SetGlobalTexture("_BellyWall0", wall0 != null ? wall0 : blank);
            Shader.SetGlobalTexture("_BellyWall2", wall2 != null ? wall2 : blank);
            Shader.SetGlobalFloat("_BellyFloorOn", floor0 != null ? 1f : 0f);
            Shader.SetGlobalFloat("_BellyWallOn", wall0 != null ? 1f : 0f);
            Shader.SetGlobalFloat("_BellyMeatOn", meat != null ? 1f : 0f);

            Texture2D bark = Paint("bark_0");
            Texture2D lan0 = Paint("lantern_0"), lan2 = Paint("lantern_2");
            Texture2D mush0 = Paint("mushrooms_0"), mush2 = Paint("mushrooms_2");
            if (lan2 == null) lan2 = lan0;
            if (mush2 == null) mush2 = mush0;
            Shader.SetGlobalTexture("_Bark0", bark != null ? bark : blank);
            Shader.SetGlobalTexture("_Lantern0", lan0 != null ? lan0 : blank);
            Shader.SetGlobalTexture("_Lantern2", lan2 != null ? lan2 : blank);
            Shader.SetGlobalTexture("_Mushroom0", mush0 != null ? mush0 : blank);
            Shader.SetGlobalTexture("_Mushroom2", mush2 != null ? mush2 : blank);
            Shader.SetGlobalFloat("_BarkOn", bark != null ? 1f : 0f);
            Shader.SetGlobalFloat("_LanternOn", lan0 != null ? 1f : 0f);
            Shader.SetGlobalFloat("_MushroomOn", mush0 != null ? 1f : 0f);

            BellySky0 = Paint("belly_0");
            BellySky2 = Paint("belly_2");
            if (BellySky0 != null) BellySky0.wrapMode = TextureWrapMode.Clamp;
            if (BellySky2 != null) BellySky2.wrapMode = TextureWrapMode.Clamp;
        }

        /// <summary>The camera effects. Setup in the Editor saves these as an asset.</summary>
        public static void FillPost(VolumeProfile profile)
        {
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.16f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.32f);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.18f);
            vignette.color.Override(Night);
            var grade = profile.Add<ColorAdjustments>();
            grade.saturation.Override(8f);
            grade.postExposure.Override(0.02f);
            grade.contrast.Override(10f);
        }

        static Light _sun;

        /// <summary>0 is bright late morning. 0.5 is violet and salmon. 1 is a low red sun under smoke.</summary>
        public static void SetRot(float rot)
        {
            rot = Mathf.Clamp01(rot);
            Put("_GutSkyTop", Slide(rot, Rgb(0.22f, 0.46f, 0.78f), Rgb(0.34f, 0.24f, 0.48f), Rgb(0.05f, 0.025f, 0.028f)));
            Put("_GutSkyMid", Slide(rot, Rgb(0.97f, 0.98f, 0.99f), Rgb(0.96f, 0.64f, 0.56f), Rgb(0.07f, 0.045f, 0.045f)));
            Put("_GutSkyLow", Slide(rot, Rgb(0.80f, 0.91f, 0.97f), Rgb(0.93f, 0.56f, 0.48f), Rgb(0.70f, 0.12f, 0.035f)));
            Put("_GutSkyHigh", Slide(rot, Rgb(0.16f, 0.40f, 0.78f), Rgb(0.28f, 0.16f, 0.42f), Rgb(0.025f, 0.012f, 0.014f)));
            Color fog = Slide(rot, _Fog0, _Fog1, _Fog2);
            float density = Ortho ? 0f : Mathf.Lerp(0.0042f, 0.011f, rot);
            Shader.SetGlobalVector("_GutFog", new Vector4(fog.r, fog.g, fog.b, density));
            Shader.SetGlobalFloat("_GutRot", rot);
            if (_sun == null) return;
            _sun.color = Slide(rot, Rgb(1f, 0.97f, 0.90f), Rgb(1f, 0.70f, 0.52f), Rgb(1f, 0.30f, 0.08f));
            _sun.intensity = rot < 0.5f ? Mathf.Lerp(1.65f, 1.05f, rot * 2f) : Mathf.Lerp(1.05f, 0.42f, (rot - 0.5f) * 2f);
            _sun.shadows = LightShadows.Hard;
            Vector3 e0 = new Vector3(56f, 42f, 0f), e1 = new Vector3(26f, 30f, 0f), e2 = new Vector3(8f, 18f, 0f);
            _sun.transform.rotation = Quaternion.Euler(rot < 0.5f ? Vector3.Lerp(e0, e1, rot * 2f) : Vector3.Lerp(e1, e2, (rot - 0.5f) * 2f));
        }

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);
        static Color Slide(float rot, Color a, Color mid, Color b) =>
            rot < 0.5f ? Color.Lerp(a, mid, rot * 2f) : Color.Lerp(mid, b, (rot - 0.5f) * 2f);

        static void Put(string name, Color c)
        {
            Color l = c.linear;
            Shader.SetGlobalVector(name, new Vector4(l.r, l.g, l.b, 1f));
        }

        static Material SkinMaterial(Shader shader, float side, CullMode cull, int queue)
        {
            var m = new Material(shader) { renderQueue = queue };
            m.SetFloat("_Side", side);
            m.SetFloat("_Cull", (float)cull);
            m.SetColor("_Skin", Skin);
            m.SetColor("_Flesh", Flesh);
            return m;
        }

        public static void Frame(Vector3 orb, float radius, float glow, float peek)
        {
            Shader.SetGlobalVector(OrbId, new Vector4(orb.x, orb.y, orb.z, radius));
            Shader.SetGlobalVector("_GutBody", new Vector4(orb.x, orb.y, orb.z, 0f));
            Color c = Honey.linear * (glow * Mathf.Lerp(0.3f, 0.5f, Shader.GetGlobalFloat("_GutRot"))); // Daylight drowns it.
            Shader.SetGlobalVector(GlowId, new Vector4(c.r, c.g, c.b, radius * (3.5f + glow)));
            Shader.SetGlobalFloat(PeekId, peek);
        }

        /// <summary>The laptop screen is 3000 wide. Draw the world at about 1600 and keep the text sharp.</summary>
        public static void FitResolution()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                float target = SystemInfo.graphicsMemorySize > 6000 ? 2880f : 1600f;
                urp.renderScale = Mathf.Clamp(target / Mathf.Max(1, Screen.width), 0.45f, 1f);
            }
        }
    }
}
