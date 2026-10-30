using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Portlight derleme ayarları ve derlemeleri. Menü: Portlight > Derle > ...
// CLI: unity command script eval -- --code 'return Derleme.IosSimulator();'
public static class Derleme
{
    const string Kimlik = "com.tolakstudio.portlight";
    static readonly string[] Sahneler = { "Assets/_Portlight/Scenes/Oyun.unity" };

    public static void Ayarla()
    {
        PlayerSettings.companyName = "Tolak Studio"; PlayerSettings.productName = "Portlight"; PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, Kimlik);
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, Kimlik);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false; PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.iOS.targetOSVersionString = "15.0"; PlayerSettings.iOS.appleDeveloperTeamID = "8HU65S4CXN"; PlayerSettings.iOS.appleEnableAutomaticSigning = true; PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.show = false;
        PlayerSettings.runInBackground = false;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Portlight/Derle/iOS Simülatör")] public static string IosSimulator() => Ios(true);
    [MenuItem("Portlight/Derle/iOS Cihaz (Xcode projesi)")] public static string IosCihaz() => Ios(false);
    static string Ios(bool simulator)
    {
        Ayarla(); PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
        var yol = simulator ? "Builds/iOS-Sim" : "Builds/iOS";
        return Sonuc(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Sahneler, locationPathName = yol, target = BuildTarget.iOS, options = BuildOptions.None }));
    }
    [MenuItem("Portlight/Derle/Android APK")] public static string Android()
    {
        Ayarla(); EditorUserBuildSettings.buildAppBundle = false;
        return Sonuc(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Sahneler, locationPathName = "Builds/Android/portlight.apk", target = BuildTarget.Android, options = BuildOptions.None }));
    }
    static string Sonuc(BuildReport r) { var s = $"{r.summary.result} · {r.summary.totalErrors} hata · {r.summary.totalSize / 1048576f:0.0} MB · {r.summary.totalTime.TotalSeconds:0} sn · {r.summary.outputPath}"; Debug.Log("Derleme: " + s); return s; }
}
