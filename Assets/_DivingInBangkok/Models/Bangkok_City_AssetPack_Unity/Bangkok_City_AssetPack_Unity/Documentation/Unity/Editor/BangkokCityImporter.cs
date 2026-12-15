// Optional Unity 2022.3+/Unity 6 editor utility. Copy this file under Assets/Editor.
// No actions occur until Tools > Bangkok City > Import package is selected.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

public class BangkokCityImporter : EditorWindow
{
    [Serializable] class MaterialManifest { public MaterialData[] materials; }
    [Serializable] class MaterialData {
        public string name, role, texture, textureOperation;
        public float[] baseColorLinear, baseColorSRGB, emissionLinear;
        public float metallic, roughness, smoothness, alpha, ior, transmission, emissionStrength;
        public bool roughnessFromTextureAlpha;
    }
    [Serializable] class Inventory { public AssetData[] assets; }
    [Serializable] class AssetData {
        public string name, category, fbx, pivot;
        public string[] materials;
        public float[] dimensionsUnity;
        public int triangles;
    }
    enum CollisionMode { StaticMeshPreserveOpenings, None }
    string root = "Assets/Bangkok_City_AssetPack_Unity";
    string shaderOverride = "";
    CollisionMode collisionMode = CollisionMode.StaticMeshPreserveOpenings;

    [MenuItem("Tools/Bangkok City/Import package")]
    static void Open() { GetWindow<BangkokCityImporter>("Bangkok City"); }
    void OnGUI() {
        EditorGUILayout.LabelField("Package folder already copied under Assets", EditorStyles.boldLabel);
        root = EditorGUILayout.TextField("Asset folder", root).Replace('\\','/').TrimEnd('/');
        shaderOverride = EditorGUILayout.TextField("Shader override (optional)", shaderOverride);
        collisionMode = (CollisionMode)EditorGUILayout.EnumPopup("Collision", collisionMode);
        EditorGUILayout.HelpBox("Detects Built-in, URP or HDRP. Static non-convex mesh colliders preserve passages. No Rigidbody is added. Choose None for decorative assets. Source .blend should remain outside Assets.", MessageType.Info);
        if (GUILayout.Button("Create shared materials and prefabs")) {
            try { Build(); } catch(Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("Bangkok City", e.Message, "OK"); }
            finally { EditorUtility.ClearProgressBar(); }
        }
    }
    static Color Col(float[] a) { return new Color(a[0],a[1],a[2],a.Length>3?a[3]:1); }
    static void SetFloat(Material m,string key,float value) { if(m.HasProperty(key))m.SetFloat(key,value); }
    static void SetColor(Material m,string key,Color value) { if(m.HasProperty(key))m.SetColor(key,value); }
    static void SetTexture(Material m,string key,Texture tex) { if(m.HasProperty(key))m.SetTexture(key,tex); }
    static void Folder(string path) { if(!Directory.Exists(path))Directory.CreateDirectory(path); }
    string ResolveShader() {
        if(!string.IsNullOrWhiteSpace(shaderOverride))return shaderOverride;
        var rp=GraphicsSettings.currentRenderPipeline;
        if(rp==null)return "Standard";
        string type=rp.GetType().Name;
        if(type.Contains("HDRender"))return "HDRP/Lit";
        if(type.Contains("Universal"))return "Universal Render Pipeline/Lit";
        throw new InvalidOperationException("Unknown render pipeline. Enter its compatible Lit shader name.");
    }
    Texture2D ConfigureTexture(string path,bool linear,bool repeat,bool readable) {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var ti=AssetImporter.GetAtPath(path) as TextureImporter;
        if(ti==null)throw new IOException("Missing texture: "+path);
        ti.textureType=TextureImporterType.Default;ti.sRGBTexture=!linear;
        ti.alphaSource=TextureImporterAlphaSource.FromInput;ti.alphaIsTransparency=false;
        ti.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        ti.filterMode=FilterMode.Bilinear;ti.mipmapEnabled=true;ti.isReadable=readable;
        ti.maxTextureSize=2048;ti.textureCompression=TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    Texture2D DerivedTexture(MaterialData d, bool mask, bool hdrp) {
        string src=root+"/"+d.texture;
        var tex=ConfigureTexture(src,false,d.role=="WALL_PATTERN",true);
        try {
            var pixels=tex.GetPixels();
            Color bg=Col(d.baseColorLinear);
            for(int i=0;i<pixels.Length;i++) {
                float alpha=pixels[i].a;
                pixels[i]=mask ? (hdrp ? new Color(d.metallic,1,1,1-alpha) : new Color(d.metallic,d.metallic,d.metallic,1-alpha)) : Color.Lerp(bg,Color.white,alpha).gamma;
                if(!mask)pixels[i].a=1;
            }
            var output=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,false,mask);
            output.SetPixels(pixels);output.Apply();
            string path=root+"/Materials/Generated/"+d.name+(mask?"_Mask":"_SignColor")+".png";
            Folder(Path.GetDirectoryName(path));File.WriteAllBytes(path,output.EncodeToPNG());DestroyImmediate(output);
            return ConfigureTexture(path,mask,d.role=="WALL_PATTERN",false);
        } finally {
            var ti=(TextureImporter)AssetImporter.GetAtPath(src);ti.isReadable=false;ti.SaveAndReimport();
        }
    }
    void Build() {
        if(!root.StartsWith("Assets/",StringComparison.Ordinal)||root.Contains(".."))throw new ArgumentException("Choose a folder beneath Assets.");
        var manifest=JsonUtility.FromJson<MaterialManifest>(File.ReadAllText(root+"/Materials/material_manifest.json"));
        var inventory=JsonUtility.FromJson<Inventory>(File.ReadAllText(root+"/Documentation/asset_inventory.json"));
        string shaderName=ResolveShader();Shader shader=Shader.Find(shaderName);
        if(shader==null)throw new InvalidOperationException("Shader unavailable: "+shaderName);
        bool hdrp=shaderName.Contains("HDRP");
        var shared=new Dictionary<string,Material>();
        Folder(root+"/Materials/Unity");AssetDatabase.Refresh();
        foreach(var d in manifest.materials) {
            string path=root+"/Materials/Unity/"+d.name+".mat";
            Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(shader);m.name=d.name;AssetDatabase.CreateAsset(m,path);}else m.shader=shader;
            m.shaderKeywords=new string[0];
            Color color=Col(d.baseColorSRGB);
            Texture2D baseMap=null;
            if(d.role=="SIGNAGE"){baseMap=DerivedTexture(d,false,hdrp);color=Color.white;}
            else if(!string.IsNullOrEmpty(d.texture))baseMap=ConfigureTexture(root+"/"+d.texture,false,true,false);
            SetColor(m,"_Color",color);SetColor(m,"_BaseColor",color);
            SetTexture(m,"_MainTex",baseMap);SetTexture(m,"_BaseMap",baseMap);SetTexture(m,"_BaseColorMap",baseMap);
            SetFloat(m,"_Metallic",d.metallic);SetFloat(m,"_Glossiness",d.smoothness);SetFloat(m,"_Smoothness",d.smoothness);
            SetFloat(m,"_Surface",0);SetFloat(m,"_SurfaceType",0);SetFloat(m,"_Mode",0);SetFloat(m,"_AlphaCutoffEnable",0);
            SetFloat(m,"_SmoothnessTextureChannel",0);SetFloat(m,"_SmoothnessSource",0);
            SetFloat(m,"_GlossyReflections",1);SetFloat(m,"_SpecularHighlights",1);
            m.SetOverrideTag("RenderType","Opaque");m.renderQueue=-1;m.enableInstancing=true;
            if(d.roughnessFromTextureAlpha) {
                var mask=DerivedTexture(d,true,hdrp);
                SetTexture(m,hdrp?"_MaskMap":"_MetallicGlossMap",mask);
                m.EnableKeyword(hdrp?"_MASKMAP":"_METALLICGLOSSMAP");
                SetFloat(m,"_Smoothness",1);SetFloat(m,"_Glossiness",1);SetFloat(m,"_GlossMapScale",1);
                SetFloat(m,"_SmoothnessRemapMin",0);SetFloat(m,"_SmoothnessRemapMax",1);
            }
            if(d.emissionStrength>0) {
                Color e=Col(d.emissionLinear)*d.emissionStrength;
                SetColor(m,"_EmissionColor",e.gamma);SetColor(m,"_EmissiveColor",e);
                m.EnableKeyword("_EMISSION");
            }
            if(hdrp){SetFloat(m,"_ZWrite",1);SetFloat(m,"_CullMode",2);SetFloat(m,"_CullModeForward",2);}
            EditorUtility.SetDirty(m);shared[d.name]=m;
        }
        AssetDatabase.SaveAssets();
        int completed=0;
        foreach(var a in inventory.assets) {
            EditorUtility.DisplayProgressBar("Bangkok City",a.name,(float)completed/inventory.assets.Length);
            string path=root+"/"+a.fbx;
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var mi=AssetImporter.GetAtPath(path) as ModelImporter;
            if(mi==null)throw new IOException("Missing FBX: "+path);
            mi.globalScale=1;mi.useFileScale=true;mi.bakeAxisConversion=true;
            mi.importAnimation=false;mi.animationType=ModelImporterAnimationType.None;
            mi.importCameras=false;mi.importLights=false;mi.importBlendShapes=false;
            mi.importNormals=ModelImporterNormals.Import;mi.importTangents=ModelImporterTangents.CalculateMikk;
            mi.meshCompression=ModelImporterMeshCompression.Off;mi.addCollider=false;
            mi.generateSecondaryUV=false;mi.isReadable=false;
            mi.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            foreach(string name in a.materials)mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),name),shared[name]);
            mi.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(model==null)throw new IOException("Model did not import: "+path);
            GameObject go=new GameObject(a.name);
            try {
                var child=(GameObject)PrefabUtility.InstantiatePrefab(model);child.transform.SetParent(go.transform,false);
                var renderers=go.GetComponentsInChildren<MeshRenderer>();
                if(renderers.Length==0)throw new InvalidOperationException("No meshes: "+a.name);
                Bounds bounds=renderers[0].bounds;
                foreach(var r in renderers){bounds.Encapsulate(r.bounds);foreach(var mat in r.sharedMaterials)if(mat==null||!shared.ContainsValue(mat))throw new InvalidOperationException("Material remap failed: "+a.name);}
                Vector3 expected=new Vector3(a.dimensionsUnity[0],a.dimensionsUnity[1],a.dimensionsUnity[2]);
                if((bounds.size-expected).magnitude>.002f)throw new InvalidOperationException("Scale/orientation check failed: "+a.name+" got "+bounds.size+" expected "+expected);
                int triangleCount=0;
                foreach(var filter in go.GetComponentsInChildren<MeshFilter>()) {
                    Mesh mesh=filter.sharedMesh;
                    for(int s=0;s<mesh.subMeshCount;s++)triangleCount+=(int)mesh.GetIndexCount(s)/3;
                    if(collisionMode==CollisionMode.StaticMeshPreserveOpenings){var c=filter.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mesh;c.convex=false;}
                }
                if(triangleCount!=a.triangles)throw new InvalidOperationException("Triangle mismatch: "+a.name);
                string folder=root+"/Prefabs/"+a.category;Folder(folder);AssetDatabase.Refresh();
                PrefabUtility.SaveAsPrefabAsset(go,folder+"/"+a.name+".prefab");completed++;
            } finally { DestroyImmediate(go); }
        }
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        Debug.Log("Bangkok City: verified and created "+completed+" prefabs and "+shared.Count+" shared materials. Shader: "+shaderName);
        EditorUtility.DisplayDialog("Bangkok City",completed+" prefabs created. Colliders are static-only; test gameplay passages and lighting in your project.","OK");
    }
}
