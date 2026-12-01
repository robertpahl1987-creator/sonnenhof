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
        // gleiche Paket-ID wie bei Unity Build Automation, damit Updates die App ersetzen
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "de.robert.sonnenhof.unity");
        // Hoch- und Querformat: Spiel dreht sich mit dem Handy
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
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
        if (AssetDatabase.LoadAssetAtPath<Material>(PathMat) == null)
        {
            var sh = Shader.Find("Standard");
            if (sh == null) Debug.LogError("Sonnenhof: Standard-Shader nicht gefunden");
            else AssetDatabase.CreateAsset(new Material(sh) { enableInstancing = true }, PathMat);
        }
        // Himmel mit Sonne und Horizont-Dunst (Skybox/Procedural)
        const string PathSky = Dir + "/SonnenhofSky.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(PathSky) == null)
        {
            var sky = Shader.Find("Skybox/Procedural");
            if (sky != null)
            {
                var m = new Material(sky);
                m.SetFloat("_SunSize", 0.035f);
                m.SetFloat("_AtmosphereThickness", 0.85f);
                m.SetColor("_SkyTint", new Color(0.5f, 0.6f, 0.78f));
                m.SetColor("_GroundColor", new Color(0.42f, 0.45f, 0.38f));
                m.SetFloat("_Exposure", 1.25f);
                AssetDatabase.CreateAsset(m, PathSky);
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
