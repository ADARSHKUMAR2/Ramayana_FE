using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Source.Editor
{
    public static class RamayanaBuildAabEditor
    {
        private const string OutputDir = "/Users/adarsh/Ramayana_FE/Builds";
        private const string StatusFile = "/Users/adarsh/Ramayana_FE/Builds/build_status.txt";
        private const string GradleFile = "/Users/adarsh/Ramayana_FE/Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build.gradle";

        private static string ReadQuoted(string src, string key)
        {
            int i = src.IndexOf(key, StringComparison.Ordinal);
            if (i < 0) return null;
            int q1 = src.IndexOf('\'', i + key.Length);
            if (q1 < 0) return null;
            int q2 = src.IndexOf('\'', q1 + 1);
            return q2 > q1 ? src.Substring(q1 + 1, q2 - q1 - 1) : null;
        }

        [MenuItem("Ramayana/Build/Build Signed Android AAB")]
        public static void QueueSignedAabBuild()
        {
            Directory.CreateDirectory(OutputDir);
            string version = PlayerSettings.bundleVersion;
            int code = PlayerSettings.Android.bundleVersionCode;
            string outPath = Path.Combine(OutputDir, $"ProjectAyodhya_v{version}_code{code}.aab");
            File.WriteAllText(StatusFile, $"QUEUED|{outPath}|{DateTime.UtcNow:o}");

            EditorApplication.delayCall += () => RunBuild(outPath, version, code);
        }

        private static void RunBuild(string outPath, string version, int code)
        {
            File.WriteAllText(StatusFile, $"BUILDING|{outPath}|{DateTime.UtcNow:o}");
            try
            {
                if (File.Exists(GradleFile))
                {
                    string g = File.ReadAllText(GradleFile);
                    string sp = ReadQuoted(g, "storePassword");
                    string kp = ReadQuoted(g, "keyPassword");
                    string ka = ReadQuoted(g, "keyAlias");
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = "user.keystore";
                    if (!string.IsNullOrEmpty(ka)) PlayerSettings.Android.keyaliasName = ka;
                    if (!string.IsNullOrEmpty(sp)) PlayerSettings.Android.keystorePass = sp;
                    if (!string.IsNullOrEmpty(kp)) PlayerSettings.Android.keyaliasPass = kp;
                }

                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.development = false;

                string[] scenes = EditorBuildSettings.scenes
                    .Where(s => s.enabled)
                    .Select(s => s.path)
                    .ToArray();

                Debug.Log($"[RamayanaBuild] Starting signed AAB build v{version} (code {code}) with {scenes.Length} scenes -> {outPath}");
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                });

                var sum = report.summary;
                long size = File.Exists(outPath) ? new FileInfo(outPath).Length : 0;
                string info = $"{sum.result}|{outPath}|{size}|{sum.totalTime.TotalSeconds:F1}s|errors={sum.totalErrors}|warnings={sum.totalWarnings}";
                File.WriteAllText(StatusFile, info);
                Debug.Log("[RamayanaBuild] " + info);
            }
            catch (Exception ex)
            {
                File.WriteAllText(StatusFile, "EXCEPTION|" + ex.Message);
                Debug.LogException(ex);
            }
        }
    }
}
