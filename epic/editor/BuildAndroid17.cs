using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildAndroid17
{
	private const string DefaultOutputPath = "Builds/AngryBirdsEpic_Android17_arm64.apk";

	[MenuItem("Build/Build Android 17 (ARM64) APK")]
	public static void BuildMenu()
	{
		BuildInternal(DefaultOutputPath);
	}

	// Headless CLI entry point:
	// Unity -batchmode -nographics -quit -projectPath <path> -buildTarget Android -executeMethod BuildAndroid17.BuildCLI
	public static void BuildCLI()
	{
		var args = Environment.GetCommandLineArgs();
		var outputPath = DefaultOutputPath;
		for (var i = 0; i < args.Length - 1; i++)
		{
			if (args[i] == "-outputApk")
			{
				outputPath = args[i + 1];
				break;
			}
		}

		try
		{
			BuildInternal(outputPath);
			EditorApplication.Exit(0);
		}
		catch (Exception ex)
		{
			Debug.LogError("[BuildAndroid17] Build failed: " + ex);
			EditorApplication.Exit(1);
		}
	}

	private static void BuildInternal(string outputPath)
	{
		Debug.Log("[BuildAndroid17] Switching build target to Android...");
		if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
		{
			if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
				throw new Exception("Failed to switch active build target to Android.");
		}

		Debug.Log("[BuildAndroid17] Configuring Android 17 (ARM64 / IL2CPP / no OBB) PlayerSettings...");
		PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
		PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
		PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
		PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
		PlayerSettings.Android.splitApplicationBinary = false;
		EditorUserBuildSettings.buildAppBundle = false;

		RebuildAndroidAssetBundles();

		var scenes = EditorBuildSettings.scenes
			.Where(s => s.enabled)
			.Select(s => s.path)
			.ToArray();

		if (scenes.Length == 0)
			throw new Exception("No enabled scenes found in EditorBuildSettings.");

		var fullOut = Path.GetFullPath(outputPath);
		var outDir = Path.GetDirectoryName(fullOut);
		if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
			Directory.CreateDirectory(outDir);

		Debug.Log($"[BuildAndroid17] Building APK ({scenes.Length} scenes) -> {fullOut}");
		var options = new BuildPlayerOptions
		{
			scenes = scenes,
			locationPathName = fullOut,
			target = BuildTarget.Android,
			options = BuildOptions.None
		};

		var report = BuildPipeline.BuildPlayer(options);
		if (report.summary.result != BuildResult.Succeeded)
			throw new Exception($"BuildPlayer failed with result: {report.summary.result} (errors: {report.summary.totalErrors})");

		Debug.Log($"[BuildAndroid17] SUCCESS! APK size: {report.summary.totalSize / (1024 * 1024)} MB -> {fullOut}");
	}

	private static void RebuildAndroidAssetBundles()
	{
		var tempPath = Path.Combine(Application.temporaryCachePath, "assetBundles_android");
		if (!Directory.Exists(tempPath))
			Directory.CreateDirectory(tempPath);

		var destPath = Path.Combine(Application.streamingAssetsPath, "local");
		if (!Directory.Exists(destPath))
			Directory.CreateDirectory(destPath);

		Debug.Log("[BuildAndroid17] Rebuilding Android AssetBundles into StreamingAssets/local...");
		BuildPipeline.BuildAssetBundles(tempPath, BuildAssetBundleOptions.None, BuildTarget.Android);

		var copied = 0;
		foreach (var filePath in Directory.EnumerateFiles(tempPath))
		{
			if (Path.GetExtension(filePath) == ".assetbundle")
			{
				File.Copy(filePath, Path.Combine(destPath, Path.GetFileName(filePath)), true);
				copied++;
			}
		}

		Caching.ClearCache();
		AssetDatabase.Refresh();
		Debug.Log($"[BuildAndroid17] Rebuilt and copied {copied} Android AssetBundles.");
	}
}
