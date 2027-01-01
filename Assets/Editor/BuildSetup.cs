using UnityEditor;
using UnityEditor.Build;

// Applies the release settings automatically, including on cloud builds.
[InitializeOnLoad]
static class BuildSetup
{
    static BuildSetup()
    {
        PlayerSettings.companyName = "reeezadh";
        PlayerSettings.productName = "جانباز ایرانی";
        PlayerSettings.bundleVersion = "0.2.0";
        PlayerSettings.Android.bundleVersionCode = 2;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.reeezadh.janbaz");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;   // local multiplayer
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
    }
}
