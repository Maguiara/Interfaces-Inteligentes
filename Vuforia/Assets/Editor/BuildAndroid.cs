using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Compilación del APK desde el menú (Build > Android APK) o en modo batch:
// Unity.exe -batchmode -quit -projectPath <ruta> -executeMethod BuildAndroid.Build
public static class BuildAndroid
{
    const string OutputPath = "Builds/PracticaVuforia.apk";

    [MenuItem("Build/Android APK")]
    public static void Build()
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.companyName = "ULL";
        PlayerSettings.productName = "PracticaVuforia";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ull.practicavuforia");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        // Vuforia Engine 11 exige Android 10.0 (API 29) como mínimo.
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[BuildAndroid] Resultado: {report.summary.result}, errores: {report.summary.totalErrors}, tamaño: {report.summary.totalSize} bytes");

        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
