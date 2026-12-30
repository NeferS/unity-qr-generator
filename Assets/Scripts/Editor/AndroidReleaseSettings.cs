using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Signs the Android releases and sets their version code.
/// GameCI passes these values on the command line, but ignores them when it builds with a build profile:
/// without this the APK gets a temporary debug key, and can't be installed over the previous release.
/// Builds made from the editor don't have these arguments and are left as they are.
/// </summary>
public class AndroidReleaseSettings : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.Android)
            Apply(Environment.GetCommandLineArgs());
    }

    public static void Apply(string[] args)
    {
        string keystore = GetValue(args, "-androidKeystoreName");
        if (keystore == null) return;

        keystore = Path.GetFullPath(keystore);
        if (!File.Exists(keystore))
            throw new BuildFailedException($"Android keystore not found: {keystore}");

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keystorePass = GetRequired(args, "-androidKeystorePass");
        PlayerSettings.Android.keyaliasName = GetRequired(args, "-androidKeyaliasName");
        PlayerSettings.Android.keyaliasPass = GetRequired(args, "-androidKeyaliasPass");

        // 0 is the version code of a manual build without a version
        if (int.TryParse(GetValue(args, "-androidVersionCode"), out int versionCode) && versionCode > 0)
            PlayerSettings.Android.bundleVersionCode = versionCode;

        Debug.Log($"Android release: signed with {Path.GetFileName(keystore)}, version code {PlayerSettings.Android.bundleVersionCode}");
    }

    static string GetRequired(string[] args, string name) =>
        GetValue(args, name) ?? throw new BuildFailedException($"{name} is missing, check the repository secrets");

    static string GetValue(IReadOnlyList<string> args, string name)
    {
        for (int i = 0; i < args.Count - 1; i++)
        {
            if (args[i] == name)
                return string.IsNullOrEmpty(args[i + 1]) ? null : args[i + 1];
        }
        return null;
    }
}
