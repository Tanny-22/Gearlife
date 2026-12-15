using System.IO;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.Editor {
public static class CharacterSkinQuality {
[MenuItem("Diving in Bangkok/Characters/Preserve all skin influences")]
public static void Configure() {
var project=Directory.GetParent(Application.dataPath).FullName;
var folder=Path.Combine(project,"CharacterPipelineBackups","SkinQuality");Directory.CreateDirectory(folder);
var path=Path.Combine(project,"ProjectSettings","QualitySettings.asset");
if(!File.Exists(Path.Combine(folder,"QualitySettings.asset")))File.Copy(path,Path.Combine(folder,"QualitySettings.asset"));
int old=QualitySettings.GetQualityLevel();
for(int i=0;i<QualitySettings.names.Length;i++) {QualitySettings.SetQualityLevel(i,false);QualitySettings.skinWeights=SkinWeights.Unlimited;}
QualitySettings.SetQualityLevel(old,false);
AssetDatabase.SaveAssets();
Debug.Log("CHAR_SKIN_QUALITY "+QualitySettings.skinWeights+" for all existing quality levels; preserved five-weight subdivision vertices");
}
}
}