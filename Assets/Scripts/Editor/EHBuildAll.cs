using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyHouseGames.EditorTools
{
    /// <summary>
    /// Makes every release build one after another, and zips the desktop ones. The names come from the project, so this file can be
    /// copied into another project as it is: BuildRoot/[project folder]/V[version]/[product name]_[platform]
    ///
    /// Each platform is switched to and built in a step of its own, with a script reload in between. Packages such as the Linux
    /// toolchain compile differently per platform, so building them all in one loop fails. SessionState carries the progress over the reloads
    /// </summary>
    public static class EHBuildAll
    {
        private const string BuildRoot = "F:/GameBuilds";
        private const string MenuName = "Tools/Build/Build All Platforms";

        private const string NextPlatformKey = "EHBuildAll.NextPlatform";
        private const string VersionFolderKey = "EHBuildAll.VersionFolder";
        private const string ResultsKey = "EHBuildAll.Results";
        private const string FailedKey = "EHBuildAll.Failed";
        private const int NotBuilding = -1;

        // Cleared by the script reload itself
        private static bool IsWaitingForReload;

        // The editor is left on the platform that is built last
        private static readonly Platform[] Platforms =
        {
            new Platform("Android", BuildTarget.Android, ".apk", false),
            new Platform("Linux", BuildTarget.StandaloneLinux64, ".x86_64", true),
            new Platform("Win64", BuildTarget.StandaloneWindows64, ".exe", true),
        };

        // Debug symbols that Unity puts next to a build. They stay in the build folder but are left out of the zip
        private static readonly string[] DoNotShipSuffixes =
        {
            "_BackUpThisFolder_ButDontShipItWithYourGame",
            "_BurstDebugInformation_DoNotShip",
        };

        private readonly struct Platform
        {
            public readonly string Name;
            public readonly BuildTarget Target;
            public readonly string Extension;
            public readonly bool ShouldZip;

            public Platform(string Name, BuildTarget Target, string Extension, bool ShouldZip)
            {
                this.Name = Name;
                this.Target = Target;
                this.Extension = Extension;
                this.ShouldZip = ShouldZip;
            }
        }

        [MenuItem(MenuName)]
        private static void BuildAllFromMenu()
        {
            string VersionFolder = GetVersionFolder();
            string PlatformNames = string.Join(", ", Platforms.Select(Platform => Platform.Name));
            string Message = $"Version {PlayerSettings.bundleVersion}: {PlatformNames}\n\n{VersionFolder}";
            if (Directory.Exists(VersionFolder))
            {
                Message += "\n\nThis version already has a folder. Builds in it will be overwritten.";
            }
            if (!EditorUtility.DisplayDialog("Build All Platforms", Message, "Build", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            SessionState.SetInt(NextPlatformKey, 0);
            SessionState.SetString(VersionFolderKey, VersionFolder);
            SessionState.SetString(ResultsKey, "");
            SessionState.SetBool(FailedKey, false);
            ContinueAfterReload();
        }

        [MenuItem(MenuName, true)]
        private static bool CanBuildAll() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !IsBuilding();

        private static bool IsBuilding() => SessionState.GetInt(NextPlatformKey, NotBuilding) != NotBuilding;

        private static string GetVersionFolder()
        {
            string ProjectName = new DirectoryInfo(Application.dataPath).Parent.Name;
            return $"{BuildRoot}/{ProjectName}/V{PlayerSettings.bundleVersion}";
        }

        [InitializeOnLoadMethod]
        private static void ContinueAfterReload()
        {
            if (IsBuilding()) EditorApplication.update += UpdateBuilds;
        }

        private static void UpdateBuilds()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            // Scripts that don't compile never reload. Going on makes the build fail, which reports it
            if (IsWaitingForReload && !EditorUtility.scriptCompilationFailed) return;

            int Index = SessionState.GetInt(NextPlatformKey, NotBuilding);
            Platform Platform = Platforms[Index];
            bool IsSupported = BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(Platform.Target), Platform.Target);
            if (IsSupported && !IsWaitingForReload && EditorUserBuildSettings.activeBuildTarget != Platform.Target)
            {
                IsWaitingForReload = true;
                if (EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(Platform.Target), Platform.Target))
                {
                    EditorUtility.RequestScriptReload();
                    return;
                }
            }
            IsWaitingForReload = false;

            BuildResult Result = IsSupported
                ? BuildPlatform(Platform, out string Description)
                : Fail("its build module is not installed, add it in Unity Hub", out Description);
            SessionState.SetString(ResultsKey, SessionState.GetString(ResultsKey, "") + $"{Platform.Name}: {Description}\n");
            if (Result != BuildResult.Succeeded) SessionState.SetBool(FailedKey, true);

            // A platform that fails does not stop the ones after it. Cancelling does
            if (Result != BuildResult.Cancelled && Index + 1 < Platforms.Length) SessionState.SetInt(NextPlatformKey, Index + 1);
            else Finish();
        }

        private static void Finish()
        {
            EditorApplication.update -= UpdateBuilds;
            SessionState.SetInt(NextPlatformKey, NotBuilding);
            string VersionFolder = SessionState.GetString(VersionFolderKey, "");
            string Results = SessionState.GetString(ResultsKey, "");
            bool Failed = SessionState.GetBool(FailedKey, false);

            if (Failed) Debug.LogError($"Build all: {VersionFolder}\n{Results}");
            else Debug.Log($"Build all: {VersionFolder}\n{Results}");
            EditorUtility.DisplayDialog(Failed ? "Some builds did not finish" : "Builds finished", Results, "OK");
            if (Directory.Exists(VersionFolder)) EditorUtility.RevealInFinder(VersionFolder);
        }

        private static BuildResult Fail(string Problem, out string Description)
        {
            Description = $"FAILED ({Problem})";
            return BuildResult.Failed;
        }

        private static BuildResult BuildPlatform(Platform Platform, out string Description)
        {
            DateTime StartTime = DateTime.Now;
            try
            {
                BuildResult Result = Build(Platform, SessionState.GetString(VersionFolderKey, ""));
                if (Result == BuildResult.Succeeded) Description = $"done in {DateTime.Now - StartTime:mm\\:ss}";
                else if (Result == BuildResult.Cancelled) Description = "cancelled, so any after it were skipped";
                else return Fail("see the Console", out Description);
                return Result;
            }
            catch (Exception Error)
            {
                Debug.LogException(Error);
                return Fail(Error.Message, out Description);
            }
        }

        private static BuildResult Build(Platform Platform, string VersionFolder)
        {
            string BuildFolder = $"{VersionFolder}/{PlayerSettings.productName}_{Platform.Name}";
            string ZipPath = BuildFolder + ".zip";
            Directory.CreateDirectory(BuildFolder);
            // A failed build must not leave the zip of an older one behind
            if (Platform.ShouldZip) File.Delete(ZipPath);

            BuildReport Report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(Scene => Scene.enabled).Select(Scene => Scene.path).ToArray(),
                locationPathName = $"{BuildFolder}/{PlayerSettings.productName}{Platform.Extension}",
                targetGroup = BuildPipeline.GetBuildTargetGroup(Platform.Target),
                target = Platform.Target,
                options = BuildOptions.None,
            });
            if (Report.summary.result == BuildResult.Succeeded && Platform.ShouldZip) ZipBuild(BuildFolder, ZipPath);
            return Report.summary.result;
        }

        private static void ZipBuild(string BuildFolder, string ZipPath)
        {
            DirectoryInfo Folder = new DirectoryInfo(BuildFolder);
            using ZipArchive Zip = ZipFile.Open(ZipPath, ZipArchiveMode.Create);
            foreach (FileInfo BuildFile in Folder.GetFiles("*", SearchOption.AllDirectories))
            {
                string RelativePath = BuildFile.FullName.Substring(Folder.FullName.Length + 1).Replace('\\', '/');
                string TopLevelName = RelativePath.Split('/')[0];
                if (DoNotShipSuffixes.Any(Suffix => TopLevelName.EndsWith(Suffix))) continue;
                Zip.CreateEntryFromFile(BuildFile.FullName, $"{Folder.Name}/{RelativePath}");
            }
        }
    }
}
