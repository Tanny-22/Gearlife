using System.IO;using UnityEngine;using UnityEditor;
namespace DivingInBangkok.Editor {
public static class CharacterGrounding {
[MenuItem("Diving in Bangkok/Characters/Configure humanoid foot placement")]
public static void Configure(){
var project=Directory.GetParent(Application.dataPath).FullName;var backup=Path.Combine(project,"CharacterPipelineBackups","HumanoidGrounding");Directory.CreateDirectory(backup);
foreach(var path in new[]{CharacterPipeline.Model,CharacterPipeline.Root+"/Shared/Animations/Character_Base@Idle.fbx",CharacterPipeline.Root+"/Shared/Animations/Character_Base@Walk_Loop.fbx"}){
var meta=Path.Combine(project,path+".meta");if(!File.Exists(Path.Combine(backup,Path.GetFileName(meta))))File.Copy(meta,Path.Combine(backup,Path.GetFileName(meta)));
}
var model=(ModelImporter)AssetImporter.GetAtPath(CharacterPipeline.Model);var desc=model.humanDescription;desc.hasTranslationDoF=false;model.humanDescription=desc;model.SaveAndReimport();
foreach(var name in new[]{"Idle","Walk_Loop"}) {
var path=CharacterPipeline.Root+"/Shared/Animations/Character_Base@"+name+".fbx";var imp=(ModelImporter)AssetImporter.GetAtPath(path);
var clips=imp.clipAnimations;clips[0].heightFromFeet=true;clips[0].keepOriginalPositionY=false;imp.clipAnimations=clips;imp.SaveAndReimport();
}
var controller=AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(CharacterPipeline.Controller);foreach(var state in controller.layers[0].stateMachine.states)state.state.iKOnFeet=true;EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
Debug.Log("CHAR_GROUND Humanoid foot IK enabled; baked vertical root based on feet");
}
}
}