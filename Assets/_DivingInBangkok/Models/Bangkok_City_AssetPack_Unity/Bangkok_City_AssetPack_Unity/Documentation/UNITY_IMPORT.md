# Bangkok City Asset Pack — FINAL

This package contains the approved V4.5 architecture, exported individually for Unity. Previous Blender versions remain untouched. The production source is `Source/Bangkok_City_AssetPack_FINAL.blend`; retain Source outside your Unity Assets folder to avoid Unity automatically importing the entire Blender display scene.

## Import

1. Copy Models, Materials, Textures and Documentation into `Assets/Bangkok_City_AssetPack_Unity` in your project. Do not copy Source into Assets.
2. Optional automation: copy `Documentation/Unity/Editor/BangkokCityImporter.cs` into an Editor folder under Assets. Requires Unity 2022.3 or newer; no external packages are required beyond your chosen render pipeline.
3. Run **Tools > Bangkok City > Import package**. Set the package folder if different. The utility detects Built-in Standard, URP Lit or HDRP Lit; an explicit compatible shader name can override detection. A custom shader must support the equivalent standard Lit property names used in the script.
4. Choose static mesh collision or no collision. The default uses non-convex MeshColliders so entrances and open spaces retain their approved geometry. These prefabs are immovable architecture: do not add dynamic Rigidbody components. For a large city, replace collision on gameplay-critical buildings with manually reviewed simple boxes and turn collision off on distant architecture. No enclosing box is generated automatically.
5. Click **Create shared materials and prefabs**. Generated materials are in Materials/Unity; prefabs are grouped under Prefabs by category. Re-running updates the same material and prefab paths. The utility checks imported bounds, material remaps and triangle counts before saving each prefab.

## Manual import settings

Use Scale Factor 1, Convert Units enabled, Bake Axis Conversion enabled, imported normals, calculated Mikk tangents, no animation, no cameras or lights, and no mesh compression. FBX contains triangulated flat-shaded meshes with -Z forward / Y up axis metadata, units and baked static axis conversion. One Blender metre equals one Unity unit. Preserve the imported hierarchy and pivot; do not center model bounds in Unity.

Standalone pivots are at the bottom center of the **nominal footprint**, excluding asymmetric canopies and projecting architectural trim. Modular pivots retain their original bottom nominal corner, with the exact approved width/depth/height and snapping standard. Models were exported at their own origin, independent of their display location. Their arrangement in FINAL.blend is visually unchanged.

## Shared materials and permitted UVs

Materials/material_manifest.json is the authority for appearance. FBX cannot reproduce arbitrary Blender node graphs, especially lettering masks. The importer recreates base colors, metallic, smoothness = 1 - roughness, shared wall maps and sign lettering. Architectural materials remain constant colors; no procedural, normal or bump maps are used. Glass remains the approved opaque stylized glass, not newly transparent glass.

Only two original PNG resources are distributed: one shared subtle concrete wall pattern and one shared lettering atlas. Signage uses the atlas alpha to mix white letters over each material's background. To use standard Lit shaders across pipelines, the importer generates a reusable opaque sign-color atlas per actually used sign background under Materials/Generated. These are derived from the same source lettering atlas, not unique textures per building. Wall RGB multiplies its base color; wall alpha stores roughness. The importer generates the appropriate metallic/smoothness mask from that alpha, including HDRP mask channel packing. The source images remain preserved.

Colors are recorded in both linear and sRGB space. Alpha, IOR, transmission, emission and roughness values are retained in the manifest; engine-specific IOR/specular behavior may require project-specific shader tuning. No transparency is enabled automatically. The optional script has not been executed in your Unity project.

Solid faces intentionally have zeroed UVs or no UV layer. Permitted textured faces preserve their approved UVs. Automatic lightmap UV generation is disabled to respect the strict UV policy. Use real-time lighting/probes unless you explicitly authorize separate lightmap UVs later. Avoid enabling static lightmap baking on these assets without that decision.

## Modular assembly

Use the original corner pivots, 4 m horizontal grid, 4 m ground floor, 3 m typical middle floors, and 0.3 m roof cap. The inventory records exceptions: 6 m RowHouseBay, 7 m SingleBay, and 0.2 m wall thickness. Eight-metre modules span two 4 m bays; tile the 4 x 8 m RoofCap twice across an 8 m width. Ground and middle modules retain the same 8 m nominal depth; canopies, balconies and frame lips intentionally project outside that core.

Stack middle floors at the prior module's top elevation, beginning at 4 m above ground-floor modules. Tile laterally by nominal width, not the renderer bounds, and align nominal rear/core planes. Keep facade/front directions consistent. RoofCap is a flat cap, not an additional floor. Flush caps at shared floor or wall joins face inward and become hidden when assembled; do not overlay independent modules at the same origin. Existing demonstration assemblies are not exported as production models.

## Validation and accepted findings

Documentation/export_validation_report.json records actual FBX file sizes and round-trip results. Each of the 69 files is re-imported into a temporary Blender scene and compared for bounds, pivot translation, scale, triangle counts, material assignments and triangle-corner positions/normals/UVs. The source pre-export QA checks manifold connectivity, duplicate vertices, normals, degenerates, materials and permitted textured UV area. Final source preserves all dimensions and visible geometry.

Accepted source findings: Pharmacy and General Hospital contain planar n-gons; the exporter triangulates them. General Mall has two hidden back-to-back face pairs and General Shophouse one pair. These small hidden contacts were retained to preserve approved geometry and connectivity; they do not change the external appearance. No topology errors were found. Package includes no LODs or collision simplification pass because those would change the approved asset scope.

Unity-side script compilation, shader compatibility and gameplay collision checks must be completed in your actual project. The supplied script performs import-level geometry checks when run. No existing Unity project was opened or modified.
