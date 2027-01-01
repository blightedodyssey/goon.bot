using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gutrot
{
    /// <summary>Every colour in the game, and the light. Leans on concept A (dusk, wet glass) until the team picks a look.</summary>
    public static class Look
    {
        public static readonly Color Moss = Hex(0x3B6B52), MossDeep = Hex(0x1F4244), MossPale = Hex(0x77995F);
        public static readonly Color Skin = Hex(0xE07BC0), Flesh = Hex(0x8E2A6B), Honey = Hex(0xFFC45E);
        public static readonly Color Plum = Hex(0x7B3F78), Butter = Hex(0xF6DFA0), Bone = Hex(0xEFE6D2);
        public static readonly Color Bell = Hex(0x8C9CFF), Mint = Hex(0x86E3B4), Ash = Hex(0xB9A6C9);
        public static readonly Color Slate = Hex(0x6E8494), SlateDark = Hex(0x45596B), Water = Hex(0x69D2D6);
        public static readonly Color Leaf = Hex(0xB7C94B), Night = Hex(0x1F3440);
        /// <summary>The air of the evening.</summary>
        public static Color Haze = Hex(0xE08A8C), High = Hex(0x4C4A8C);

        public static Material Solid, Gut, Turned, Grass, TwoSided, Inside, InnerWall, OuterSkin, Collar;

        static readonly int OrbId = Shader.PropertyToID("_GutOrb"), GlowId = Shader.PropertyToID("_GutGlow"),
                            PeekId = Shader.PropertyToID("_GutPeek");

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

            InnerWall = SkinMaterial(skin, 0f, CullMode.Front, 3000);
            OuterSkin = SkinMaterial(skin, 1f, CullMode.Back, 3001);
            Collar = SkinMaterial(skin, 2f, CullMode.Off, 3002);
            Collar.SetFloat("_ZWrite", 1f);

            RenderSettings.skybox = new Material(Resources.Load<Shader>("GutSky"));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(parent);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.76f, 0.58f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.transform.rotation = Quaternion.Euler(21f, 200f, 0f);
            RenderSettings.sun = sun;
            _sun = sun;
            SetRot(0f);

            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 260f;
            cam.allowHDR = true;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var volume = new GameObject("Post").AddComponent<Volume>();
            volume.transform.SetParent(parent);
            volume.sharedProfile = Resources.Load<VolumeProfile>("Post");
        }

        /// <summary>The camera effects. Setup in the Editor saves these as an asset.</summary>
        public static void FillPost(VolumeProfile profile)
        {
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.7f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.6f);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.22f);
            vignette.color.Override(Night);
            var grade = profile.Add<ColorAdjustments>();
            grade.saturation.Override(16f);
            grade.postExposure.Override(0.18f);
            grade.contrast.Override(18f);
        }

        static Light _sun;

        /// <summary>0 is the lush dusk the game starts in. 1 is the end, where daylight is dead and only living things glow.</summary>
        public static void SetRot(float rot)
        {
            Sky("_GutSkyTop", new Color(0.6f, 0.58f, 0.88f), 1.05f, new Color(0.1f, 0.2f, 0.24f), 0.5f, rot);
            Sky("_GutSkyMid", new Color(0.78f, 0.55f, 0.66f), 1f, new Color(0.06f, 0.13f, 0.17f), 0.5f, rot);
            Sky("_GutSkyLow", new Color(0.3f, 0.36f, 0.44f), 0.9f, new Color(0.03f, 0.05f, 0.07f), 0.5f, rot);
            Sky("_GutSkyHigh", High, 1f, new Color(0.01f, 0.015f, 0.025f), 1f, rot);
            Color fog = Color.Lerp(Haze.linear, new Color(0.03f, 0.06f, 0.08f).linear, rot);
            Shader.SetGlobalVector("_GutFog", new Vector4(fog.r, fog.g, fog.b, Mathf.Lerp(0.0068f, 0.016f, rot)));
            Shader.SetGlobalFloat("_GutRot", rot);
            _sun.intensity = Mathf.Lerp(1.9f, 0.06f, rot);
        }

        static void Sky(string name, Color fresh, float freshLight, Color rotten, float rottenLight, float rot) =>
            Shader.SetGlobalVector(name, Color.Lerp(fresh.linear * freshLight, rotten.linear * rottenLight, rot));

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
            Color c = Honey.linear * glow;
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
