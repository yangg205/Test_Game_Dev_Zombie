using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZombieWar.Editor
{
    /// <summary>
    /// Công cụ Build 1-click an toàn cho Android (.apk) và iOS (Xcode Project),
    /// luôn xuất vào thư mục con riêng (Builds/Android và Builds/iOS) tránh lỗi khóa thư mục cha Builds/.
    /// </summary>
    public static class ZombieWarBuildTool
    {
        private static readonly string[] BuildScenes =
        {
            "Assets/_Game/Scenes/Level1_MilitaryOutpost.unity",
            "Assets/_Game/Scenes/Level2_HillFortress.unity"
        };

        [MenuItem("ZombieWar/Build Android APK (Builds/Android)")]
        public static void BuildAndroidApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Debug.LogError("[ZombieWarBuildTool] Không thể chuyển sang nền tảng Android.");
                    return;
                }
            }

            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string androidDir = Path.Combine(projectRoot, "Builds", "Android");
            Directory.CreateDirectory(androidDir);
            string apkPath = Path.Combine(androidDir, "Zombie_Indiez.apk");

            if (File.Exists(apkPath))
                File.Delete(apkPath);

            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                double mb = File.Exists(apkPath) ? new FileInfo(apkPath).Length / (1024.0 * 1024.0) : 0;
                Debug.Log($"[ZombieWarBuildTool] BUILD ANDROID APK THÀNH CÔNG: {apkPath} ({mb:F2} MB, {report.summary.totalTime.TotalSeconds:F1}s)");
                EditorUtility.RevealInFinder(apkPath);
            }
            else
            {
                Debug.LogError($"[ZombieWarBuildTool] BUILD ANDROID APK THẤT BẠI: {report.summary.result} (Errors={report.summary.totalErrors})");
            }
        }

        [MenuItem("ZombieWar/Build iOS Xcode Project (Builds/iOS)")]
        public static void BuildIosXcodeProject()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                if (!switched)
                {
                    Debug.LogError("[ZombieWarBuildTool] Không thể chuyển sang nền tảng iOS.");
                    return;
                }
            }

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string iosDir = Path.Combine(projectRoot, "Builds", "iOS");
            if (Directory.Exists(iosDir))
                Directory.Delete(iosDir, true);
            Directory.CreateDirectory(iosDir);

            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = iosDir,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[ZombieWarBuildTool] BUILD iOS XCODE PROJECT THÀNH CÔNG: {iosDir} ({report.summary.totalTime.TotalSeconds:F1}s)");
                EditorUtility.RevealInFinder(iosDir);
            }
            else
            {
                Debug.LogError($"[ZombieWarBuildTool] BUILD iOS THẤT BẠI: {report.summary.result} (Errors={report.summary.totalErrors})");
            }
        }
    }
}
