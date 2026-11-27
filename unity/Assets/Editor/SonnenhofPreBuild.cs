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

    public void OnPreprocessBuild(BuildReport report) { Ensure(); }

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
