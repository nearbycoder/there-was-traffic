using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Command line builds for every platform.
///   Unity -batchmode -quit -projectPath game -buildTarget WebGL -executeMethod BuildGame.Web
/// Output goes to $GAME_BUILD_DIR, or build/ next to the Unity project.
/// </summary>
public static class BuildGame
{
    static string OutDir
    {
        get
        {
            var dir = Environment.GetEnvironmentVariable("GAME_BUILD_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build"));
            return dir;
        }
    }

    static string FileName => new string(PlayerSettings.productName.Where(char.IsLetterOrDigit).ToArray());

    static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

    public static void Web()
    {
        // Plain files: GitHub Pages packs the program itself while sending it, and the browser can then compile it while it arrives.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        // Browsers keep files for a while. If every version used the same names, somebody who has just played the last one would get a mixture of both.
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.initialMemorySize = 64;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        // The module for the web may not be installed, so this setting is reached by name
        var web = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions")?.GetProperty("codeOptimization");
        web?.SetValue(null, Enum.Parse(web.PropertyType, Environment.GetEnvironmentVariable("GAME_WEB_CODE") ?? "DiskSizeLTO"));
        var to = Path.Combine(OutDir, "web"); if (Directory.Exists(to)) Directory.Delete(to, true);
        Run(BuildTarget.WebGL, BuildTargetGroup.WebGL, to);

        // Pictures and sounds are not packed by the host, so they are packed here; page.js unpacks them and has to know their real size
        string data = Directory.GetFiles(Path.Combine(to, "Build"), "*.data").Single(), page = Path.Combine(to, "index.html"); var size = new FileInfo(data).Length;
        using (var from = File.OpenRead(data)) using (var file = File.Create(data + ".pack")) using (var zip = new GZipStream(file, System.IO.Compression.CompressionLevel.SmallestSize)) from.CopyTo(zip);
        File.WriteAllText(page, File.ReadAllText(page).Replace("size: 0,", $"size: {size},")); File.Delete(data);
    }

    public static void Mac() => Run(BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, Path.Combine(OutDir, "mac", PlayerSettings.productName + ".app"));

    public static void Windows() => Run(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, Path.Combine(OutDir, "windows", FileName + ".exe"));

    public static void Linux() => Run(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, Path.Combine(OutDir, "linux", FileName + ".x86_64"));

    public static void Android()
    {
        var store = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE");
        if (!string.IsNullOrEmpty(store))
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = store;
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS");
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
        }
        EditorUserBuildSettings.buildAppBundle = false;
        try { Run(BuildTarget.Android, BuildTargetGroup.Android, Path.Combine(OutDir, "android", FileName + ".apk")); }
        finally { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = ""; }
    }

    public static void iOS()
    {
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        Run(BuildTarget.iOS, BuildTargetGroup.iOS, Path.Combine(OutDir, "ios"));
    }

    public static void iOSSimulator()
    {
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
        try { Run(BuildTarget.iOS, BuildTargetGroup.iOS, Path.Combine(OutDir, "ios-simulator")); }
        finally { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; }
    }

    static void Run(BuildTarget target, BuildTargetGroup group, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var started = DateTime.Now;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = path,
            target = target,
            targetGroup = group,
            options = Environment.GetEnvironmentVariable("GAME_BUILD_DEV") == "1" ? BuildOptions.Development : BuildOptions.None,
            // TWT_DEV adds the test orders of Scripts/App/Dev.cs
            extraScriptingDefines = (Environment.GetEnvironmentVariable("GAME_DEFINES") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries),
        });
        var s = report.summary;
        Debug.Log($"[BuildGame] {target} {s.result} size={s.totalSize / 1048576f:0.0}MB errors={s.totalErrors} warnings={s.totalWarnings} time={(DateTime.Now - started).TotalSeconds:0}s -> {path}");
        if (s.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        if (s.result != BuildResult.Succeeded) throw new BuildFailedException($"{target} build failed");
    }
}
