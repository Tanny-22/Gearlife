using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Optional Unity helper for the Snapscape - City Mega Pack (the pack itself is engine-independent):
///  - imported FBX materials automatically get the vertex color shader,
///  - "Tools/Snapscape/City/Setup Materials" creates shared material assets
///    and remaps every model in the pack to them.
/// </summary>
public class SnapscapeCitySetup : AssetPostprocessor
{
    const string PackMarker = "Snapscape";
    static readonly string[] MaterialNames = { "M_LowPolyCity", "M_LowPolyTree", "M_Road", "M_Pavement", "Water" };

    static Shader PackShader()
    {
        bool srp = GraphicsSettings.currentRenderPipeline != null;
        return Shader.Find(srp ? "Snapscape/VertexColorLit URP" : "Snapscape/VertexColorLit BuiltIn");
    }

    void OnPostprocessMaterial(Material material)
    {
        if (!assetPath.Contains(PackMarker)) return;
        var shader = PackShader();
        if (shader != null) material.shader = shader;
    }

    static string PackRoot()
    {
        var guids = AssetDatabase.FindAssets("SnapscapeCitySetup t:Script");
        if (guids.Length == 0) return null;
        var dir = AssetDatabase.GUIDToAssetPath(guids[0]);                 // <root>/Extras/Unity/Editor/SnapscapeCitySetup.cs
        for (int i = 0; i < 4; i++) dir = Path.GetDirectoryName(dir);
        return dir.Replace('\\', '/');
    }

    [MenuItem("Tools/Snapscape/City/Setup Materials")]
    static void SetupMaterials()
    {
        var root = PackRoot();
        var shader = PackShader();
        if (root == null || shader == null)
        {
            Debug.LogError("Snapscape City: pack folder or shader not found.");
            return;
        }

        var matDir = root + "/Materials";
        if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(root, "Materials");

        foreach (var name in MaterialNames)
        {
            var path = $"{matDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(new Material(shader) { name = name }, path);
            else mat.shader = shader;
        }
        AssetDatabase.SaveAssets();

        var mats = new Material[MaterialNames.Length];
        for (int i = 0; i < mats.Length; i++)
            mats[i] = AssetDatabase.LoadAssetAtPath<Material>($"{matDir}/{MaterialNames[i]}.mat");

        // The City pack has several thousand models: batch the reimports and show progress.
        var guids = AssetDatabase.FindAssets("t:Model", new[] { root + "/Models" });
        int count = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            for (int g = 0; g < guids.Length; g++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[g]);
                if (g % 50 == 0 && EditorUtility.DisplayCancelableProgressBar("Snapscape City",
                        $"Remapping materials {g}/{guids.Length}", (float)g / guids.Length)) break;
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) continue;
                for (int i = 0; i < mats.Length; i++)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), MaterialNames[i]), mats[i]);
                importer.SaveAndReimport();
                count++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }
        Debug.Log($"Snapscape City: {MaterialNames.Length} materials ready, {count} models remapped ({shader.name}).");
    }
}
