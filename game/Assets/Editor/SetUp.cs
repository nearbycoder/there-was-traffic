using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// All project settings in one place, so that nothing depends on what somebody once clicked in a window.
/// Run it from the menu "Tools/Set up project" after changing something here.
/// </summary>
public static class SetUp
{
    public const string Company = "Nearbycoder", Product = "There Was Traffic", Id = "com.nearbycoder.therewastraffic", Version = "1.0.0";
    const string Pipeline = "Assets/Settings/Street.asset", Renderer = "Assets/Settings/StreetRenderer.asset", Main = "Assets/Main.unity";

    [MenuItem("Tools/Set up project")]
    public static void Run()
    {
        Names(); Screen(); Phones(); Graphics(); Sounds(); Scene(); Icons(); Launch();
        AssetDatabase.SaveAssets(); Debug.Log("Project set up");
    }

    static void Names()
    {
        PlayerSettings.companyName = Company; PlayerSettings.productName = Product; PlayerSettings.bundleVersion = Version;
        foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS }) PlayerSettings.SetApplicationIdentifier(t, Id);
        PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = new Color32(43, 26, 63, 255);
    }

    static void Screen()
    {
        PlayerSettings.defaultScreenWidth = 1440; PlayerSettings.defaultScreenHeight = 810; PlayerSettings.defaultWebScreenWidth = 1440; PlayerSettings.defaultWebScreenHeight = 810;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true; PlayerSettings.runInBackground = true; PlayerSettings.forceSingleInstance = true;
        PlayerSettings.macRetinaSupport = true; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.WebGL.template = "PROJECT:Street"; PlayerSettings.colorSpace = ColorSpace.Gamma; PlayerSettings.gcIncremental = true; PlayerSettings.stripEngineCode = true;
    }

    static void Phones()
    {
        PlayerSettings.Android.bundleVersionCode = 1; PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.iOS.buildNumber = "1"; PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad; PlayerSettings.iOS.requiresFullScreen = false; PlayerSettings.iOS.hideHomeButton = false; PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.None;
        PlayerSettings.statusBarHidden = true; PlayerSettings.accelerometerFrequency = 0;
        foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.WebGL }) { PlayerSettings.SetScriptingBackend(t, t == NamedBuildTarget.Standalone ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Medium); }
    }

    // One small render pipeline: the whole street is a single transparent mesh, so it needs no shadows, depth, HDR or post effects.
    static void Graphics()
    {
        Directory.CreateDirectory("Assets/Settings");
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer);
        if (!data) { data = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(data, Renderer); ResourceReloader.TryReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath); }
        data.rendererFeatures.Clear(); data.postProcessData = null; EditorUtility.SetDirty(data);
        var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipeline);
        if (!pipe) { pipe = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(pipe, Pipeline); }
        pipe.supportsHDR = false; pipe.msaaSampleCount = 1; pipe.supportsCameraDepthTexture = false; pipe.supportsCameraOpaqueTexture = false; pipe.renderScale = 1; pipe.shadowDistance = 0; pipe.useSRPBatcher = true;
        var so = new SerializedObject(pipe);
        void Set(string name, int v) { var p = so.FindProperty(name); if (p == null) return; if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }
        Set("m_MainLightRenderingMode", 0); Set("m_MainLightShadowsSupported", 0); Set("m_AdditionalLightsRenderingMode", 0); Set("m_AdditionalLightShadowsSupported", 0); Set("m_SoftShadowsSupported", 0); Set("m_AnyShadowsSupported", 0);
        Set("m_SupportsTerrainHoles", 0); Set("m_MixedLightingSupported", 0); Set("m_SupportsLightCookies", 0); Set("m_SupportsLightLayers", 0); Set("m_UseAdaptivePerformance", 0); Set("m_SupportDataDrivenLensFlare", 0); Set("m_SupportScreenSpaceLensFlare", 0); Set("m_EnableLODCrossFade", 0); Set("m_ReflectionProbeBlending", 0); Set("m_ReflectionProbeBoxProjection", 0); Set("m_ReflectionProbeAtlas", 0);
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pipe);
        GraphicsSettings.defaultRenderPipeline = pipe;

        // One quality level for every platform
        var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var list = q.FindProperty("m_QualitySettings"); list.arraySize = 1;
        var one = list.GetArrayElementAtIndex(0); one.FindPropertyRelative("name").stringValue = "Street"; one.FindPropertyRelative("vSyncCount").intValue = 1; one.FindPropertyRelative("antiAliasing").intValue = 0; one.FindPropertyRelative("shadows").intValue = 0; one.FindPropertyRelative("shadowDistance").floatValue = 0;
        one.FindPropertyRelative("pixelLightCount").intValue = 0; one.FindPropertyRelative("softParticles").boolValue = false; one.FindPropertyRelative("realtimeReflectionProbes").boolValue = false; one.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipe;
        var not = one.FindPropertyRelative("excludedTargetPlatforms"); if (not != null) not.ClearArray();
        q.FindProperty("m_CurrentQuality").intValue = 0; var per = q.FindProperty("m_PerPlatformDefaultQuality"); if (per != null) for (int i = 0; i < per.arraySize; i++) per.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 0;
        q.ApplyModifiedPropertiesWithoutUndo();
    }

    // A press must be heard at once, and a busy street needs many voices.
    static void Sounds()
    {
        var a = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        void Set(string name, int v) { var p = a.FindProperty(name); if (p != null) p.intValue = v; }
        Set("m_DSPBufferSize", 512); Set("m_RequestedDSPBufferSize", 512); Set("m_RealVoiceCount", 64); Set("m_VirtualVoiceCount", 256); a.ApplyModifiedPropertiesWithoutUndo();
    }

    // The game builds itself in code: the scene holds nothing but a camera.
    static void Scene()
    {
        if (!File.Exists(Main))
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var go = new GameObject("Camera") { tag = "MainCamera" }; var c = go.AddComponent<Camera>(); c.orthographic = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color32(43, 26, 63, 255); go.AddComponent<AudioListener>(); go.AddComponent<UniversalAdditionalCameraData>();
            RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; EditorSceneManager.SaveScene(s, Main);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
    }

    static void Icons()
    {
        Texture2D Pic(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Icons/{n}.png");
        var whole = Pic("icon"); if (!whole) return;
        foreach (var t in new[] { NamedBuildTarget.Unknown, NamedBuildTarget.Standalone, NamedBuildTarget.iOS })
        {
            var sizes = t == NamedBuildTarget.Unknown ? new[] { 128 } : PlayerSettings.GetIconSizes(t, IconKind.Application); var all = new Texture2D[sizes.Length]; for (int i = 0; i < all.Length; i++) all[i] = t == NamedBuildTarget.Standalone && Pic("icon_mac") ? Pic("icon_mac") : whole;
            PlayerSettings.SetIcons(t, all, IconKind.Application);
        }
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var i in icons) { if (i.maxLayerCount >= 3) i.SetTextures(Pic("icon_back"), Pic("icon_front"), Pic("icon_mono")); else if (i.maxLayerCount == 2) i.SetTextures(Pic("icon_back"), Pic("icon_front")); else i.SetTexture(Pic(kind.ToString().Contains("Round") ? "icon_round" : "icon_mac") ?? whole); }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
    }

    // What a phone shows until the first picture is there: Otto on the colour of the ink. Without it, an iPhone stays black.
    static void Launch()
    {
        var otto = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/launch.png"); if (!otto) return; Color ink = PlayerSettings.SplashScreen.backgroundColor;
        PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundConstant); PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundConstant);
        foreach (iOSLaunchScreenImageType t in System.Enum.GetValues(typeof(iOSLaunchScreenImageType))) PlayerSettings.iOS.SetLaunchScreenImage(otto, t);
        var all = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        all.FindProperty("iOSLaunchScreenBackgroundColor").colorValue = ink; all.FindProperty("iOSLaunchScreeniPadBackgroundColor").colorValue = ink; all.FindProperty("iOSLaunchScreenSize").floatValue = 330; all.FindProperty("iOSLaunchScreeniPadSize").floatValue = 440;   // points across, with the air around Otto
        all.FindProperty("androidSplashScreen").objectReferenceValue = otto; all.ApplyModifiedPropertiesWithoutUndo(); PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFit;
    }
}
