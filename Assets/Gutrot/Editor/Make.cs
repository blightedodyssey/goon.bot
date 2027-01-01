using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Gutrot.EditorTools
{
    /// <summary>Called by build.sh. Setup writes the scene and project settings; the others make players.</summary>
    public static class Make
    {
        const string ScenePath = "Assets/Gutrot/Scenes/Meadow.unity", Res = "Assets/Gutrot/Resources/";

        [MenuItem("Gutrot/Set up project")]
        public static void Setup()
        {
            PlayerSettings.productName = "Gutrot";
            PlayerSettings.companyName = "Gutrot";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var f in data.rendererFeatures.Where(f => f != null && !(f is InkFeature))) f.SetActive(false);
                AddInk(data);
                EditorUtility.SetDirty(data);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                rp.msaaSampleCount = 4;
                rp.supportsHDR = true;
                rp.shadowDistance = 42f;
                rp.shadowCascadeCount = 2;
                rp.mainLightShadowmapResolution = 2048;
                // Resolved, non-MSAA. InkFeature reads _CameraDepthTexture; it does not bind the 4x depth target.
                rp.supportsCameraDepthTexture = true;
                rp.supportsCameraOpaqueTexture = false;
                EditorUtility.SetDirty(rp);
            }

            File.WriteAllText(Res + "Theme.tss", "@import url(\"unity-theme://default\");\n");
            AssetDatabase.ImportAsset(Res + "Theme.tss");
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Res + "Panel.asset");
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, Res + "Panel.asset");
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Res + "Theme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.match = 1f;
            EditorUtility.SetDirty(panel);

            // A saved profile, because URP drops effects from the build that no profile asset uses.
            AssetDatabase.DeleteAsset(Res + "Post.asset");
            var post = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(post, Res + "Post.asset");
            Look.FillPost(post);
            foreach (VolumeComponent c in post.components) AssetDatabase.AddObjectToAsset(c, post);
            EditorUtility.SetDirty(post);

            Letters();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Gutrot").AddComponent<Game>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("MAKE: setup done, theme " + (panel.themeStyleSheet != null));
        }

        /// <summary>Keeps the ink pass on the renderer and records it in the feature map, or the next validate drops it.</summary>
        static void AddInk(UniversalRendererData data)
        {
            if (data.TryGetRendererFeature<InkFeature>(out InkFeature have))
            {
                have.SetActive(true);
                return;
            }
            var ink = ScriptableObject.CreateInstance<InkFeature>();
            ink.name = "Ink";
            ink.hideFlags |= HideFlags.HideInHierarchy;
            if (AssetDatabase.Contains(data)) AssetDatabase.AddObjectToAsset(ink, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ink, out _, out long localId);
            var so = new SerializedObject(data);
            SerializedProperty list = so.FindProperty("m_RendererFeatures");
            SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = ink;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Every letter the game uses, drawn here once. Drawn at every start instead, one start in four had broken words.</summary>
        static void Letters()
        {
            const string path = Res + "Letters.asset";
            AssetDatabase.DeleteAsset(path);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            FontAsset letters = FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            var all = new System.Text.StringBuilder("\u00b7");
            for (char c = ' '; c <= '~'; c++) all.Append(c);
            bool whole = letters.TryAddCharacters(all.ToString(), out string missing);
            letters.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(letters, path);
            letters.atlasTexture.name = "Letters Atlas";
            letters.material.name = "Letters Material";
            AssetDatabase.AddObjectToAsset(letters.atlasTexture, letters);
            AssetDatabase.AddObjectToAsset(letters.material, letters);
            EditorUtility.SetDirty(letters);
            Debug.Log($"MAKE: {letters.characterTable.Count} letters, whole {whole}, missing '{missing}'");
        }

        [MenuItem("Gutrot/Build Linux")]
        public static void Linux() => Build(BuildTarget.StandaloneLinux64, "Builds/linux/gutrot.x86_64");
        [MenuItem("Gutrot/Build Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/windows/Gutrot.exe");

        static void Build(BuildTarget target, string path)
        {
            path = Path.Combine(System.Environment.GetEnvironmentVariable("GUTROT_OUT") ?? ".", path);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target });
            Debug.Log($"MAKE: {target} {report.summary.result}, {report.summary.totalErrors} errors");
            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
