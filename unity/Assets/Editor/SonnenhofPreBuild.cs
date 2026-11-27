using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Legt vor jedem Build (auch in Unity Cloud Build) eine Material-Vorlage mit dem
/// Standard-Shader in Resources an. Ohne sie fehlt der Shader im APK und alles wird pink.
public class SonnenhofPreBuild : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;
    const string Dir = "Assets/Resources";
    const string PathMat = Dir + "/SonnenhofBase.mat";

    public void OnPreprocessBuild(BuildReport report) { Ensure(); AppIdentity(); }

    /// App-Name und Symbol (sonst heißt die App wie der Ordner "unity" und zeigt das Unity-Logo)
    public static void AppIdentity()
    {
        PlayerSettings.productName = "Sonnenhof";
        PlayerSettings.companyName = "Robert Baasner";
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/sonnenhof_icon.png");
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        else Debug.LogWarning("Sonnenhof: App-Symbol nicht gefunden");
    }

    [MenuItem("Sonnenhof/Material-Vorlage anlegen")]
    public static void Ensure()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        if (AssetDatabase.LoadAssetAtPath<Material>(PathMat) != null) return;
        var sh = Shader.Find("Standard");
        if (sh == null) { Debug.LogError("Sonnenhof: Standard-Shader nicht gefunden"); return; }
        var m = new Material(sh) { enableInstancing = true };
        AssetDatabase.CreateAsset(m, PathMat);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
