using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SignalChainLabVR.Editor
{
    public static class WindowsPlayerBuild
    {
        const string ScenePath = "Assets/Scenes/Studio.unity";

        [MenuItem("Signal Chain Lab VR/Build Windows EXE")]
        public static void BuildFromMenu()
        {
            Build("Builds/Windows/SignalChainLabVR.exe");
        }

        public static void BuildWindows()
        {
            string output = GetArg("-buildOutput");
            if (string.IsNullOrEmpty(output))
            {
                output = "Builds/Windows/SignalChainLabVR.exe";
            }
            Build(output);
        }

        public static void CompileCheck()
        {
            VrProjectSetup.ConfigureOnce();
            if (EditorUtility.scriptCompilationFailed)
            {
                Debug.LogError("Signal Chain Lab VR: script compilation failed.");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("Signal Chain Lab VR: compile check passed.");
            EditorApplication.Exit(0);
        }

        static void Build(string output)
        {
            VrProjectSetup.ConfigureOnce();
            Directory.CreateDirectory(Path.GetDirectoryName(output) ?? "Builds/Windows");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Windows build failed: " + report.summary.result);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("Windows build succeeded: " + output);
            EditorApplication.Exit(0);
        }

        static string GetArg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }
            return null;
        }
    }
}
