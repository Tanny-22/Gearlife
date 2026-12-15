# Snapscape – City Mega Pack (Free)

The free edition of Snapscape – City Mega Pack: 58 modular low-poly terrain tiles and 18 props. That is enough to
build a small city district: a street grid with crosswalks and kerb parking, alleys, pedestrian streets, lots,
gardens, a car park, a plaza, a canal with stairs and two bridges, a 1 m raised level with a retaining wall and a
ramp, a park with paths, a fence, a gate and a fountain, a playground, a basketball court, and the first transition
tiles to **Snapscape – Countryside**.

The full edition (278 tiles + 208 props) adds the rest of the streets (roundabouts, bus bays, narrowings, one-way,
wide turns), 20 m avenues, an elevated highway, a 20 m river with quays and bridges, dry canals, more parks and
sports grounds, 76 Countryside transitions, 190 more props including 55 vehicles, 59 landmark buildings and a building
kit of 3816 storey modules in 13 styles with 26 prefab buildings.

The pack is engine-independent. Every model comes as **FBX** and **GLB (glTF 2.0)**, and all colors are stored as
**vertex colors**, so there are no textures to set up. It uses the same grid and heights as the other Snapscape packs.

Version 1.0.0 · see `CHANGELOG.md` · license in `LICENSE.txt`

## Contents

| Folder (inside `Models/GLB/` and `Models/FBX/`) | |
|---|---|
| `1_Tiles/<NN_Group>/` | terrain tiles by group |
| `2_Props/<Category>/` | standalone props |
| `Extras/Unity/` | optional Unity helper: vertex color shaders (Built-in, URP) and a material setup script |

Both formats are **Y-up**, in meters, with one root object per file and its parts as children. The folders and file
names are the same as in the full edition, so the free models keep their names when you upgrade.

## Using the models

The only thing your engine needs is a material that shows **vertex colors**.

- **GLB (Godot 4, three.js, Babylon.js, Blender and other glTF viewers):** import the `.glb` files.
  The vertex colors are stored as `COLOR_0` with a white base color, so they show up directly.
- **FBX:** most engines import vertex colors, but their default material may ignore them. Use a material whose
  base color comes from the vertex color, for example:
  - **Unreal Engine:** a material with the *Vertex Color* node plugged into *Base Color*.
  - **Blender:** a *Color Attribute* node plugged into *Base Color*.
  - **Godot (FBX):** enable *Vertex Color ▸ Use as Albedo* on the material.
- **Unity:** see the optional helper below, or import the `.glb` files with the glTFast package.

FBX vertex colors are stored in sRGB.

### Optional: Unity helper (`Extras/Unity/`)

1. Copy the `Snapscape` folder into `Assets/`, so the pack lives in `Assets/Snapscape/City/`.
2. **Built-in pipeline:** delete `Extras/Unity/Shaders/SnapscapeVertexColor_URP.shader`, because it needs URP to compile.
   **URP:** keep both shader files.
3. Run **Tools ▸ Snapscape ▸ City ▸ Setup Materials**. It creates `Materials/*.mat` with the vertex color shader
   and remaps every FBX model to them. HDRP is not supported.

All Snapscape packs ship the same shaders; if several packs are in one project, you can delete the extra copies.

## Tile conventions

Heights are measured along the up axis.

| Property | Value |
|---|---|
| Tile size | 10 × 10 m, pivot in the centre at ground-bottom (height 0) |
| Grass / lot ground | 1.0 m (the level of the whole series) |
| Road surface | 1.1 m (curbs 0.1 m high) |
| Sidewalk | 1.2 m, the level at most tile borders |
| Street | 4 m carriageway (2 × 2 m lanes) centred on the edge midpoint, 3 m sidewalks |
| Alley | one 3 m lane centred on the edge midpoint |
| Parking bay | 2 × 4 m |
| Raised level (`H1`) | everything 1 m higher; any tile raised by 1 m onto `Base_H1` continues it |
| Water surface (canal, fountain) | 0.6 m; the canal is 10 m wide |

Snap tiles on a 10 m grid and rotate them in 90° steps. Streets, alleys, sidewalks, paths, canals and walls meet the
tile border at the same spots, so any tile can sit next to any other tile whose edge type matches.

**Autotile sets.** Green lot edges, the parking lot, the H1 retaining wall and the Countryside verge follow the
series' layout: `Edge` covers one half of the tile, `Corner_Outer` one quarter and `Corner_Inner` three quarters.
Kerb parking runs `Street_Parking_Start` → `_Middle` (repeat) → `_End`.

## Tiles

| # | Tile | Notes |
|---|---|---|
| 01–05 | Street_Straight, _Turn, _T, _X, _End | two-lane street with sidewalks |
| 07–09 | Street_Crosswalk, Street_T_Crosswalks, Street_X_Crosswalks | zebra crossings |
| 11 | Street_Parking | short kerb parking on both sides |
| 13–15 | Street_Parking_Start, _Middle, _End | kerb parking run: 2 bays per tile |
| 19 | Street_Lot_Entrance | drive from the street into a lot |
| 24 | Street_Alley_T | an alley joins the street |
| 27–31 | Alley_Straight, _Turn, _T, _X, _End | one-lane alley |
| 32–35 | Pedestrian_Straight, _Turn, _T, _X | paved pedestrian street |
| 52, 53, 58 | Lot_Paved, Lot_Grass, Lot_Garden | |
| 54–56 | Lot_Green_Edge, _Corner_Outer, _Corner_Inner | grass ↔ paving autotile set |
| 60 | Lot_Parking_Small | |
| 61, 62, 64, 65, 67 | Parking_Lot_Bays, _Lane, _Edge, _Corner_Outer, _Entrance | modular parking lot |
| 68 | Plaza_Paved | |
| 111, 112, 116 | Canal_Straight, Canal_Turn, Canal_Stairs | 10 m canal |
| 140, 141 | Canal_Bridge_Beam, Canal_Footbridge | |
| 154 | Base_H1 | 1 m plinth for raised tiles |
| 155–157 | Wall_H1_Edge, _Corner_Outer, _Corner_Inner | 1 m retaining wall set |
| 158 | Street_Ramp_H1 | the street climbs to H1 |
| 163–165 | Park_Path_Straight, _Turn, _T | gravel paths on grass |
| 168–170 | Park_Fence_Edge, Park_Fence_Corner, Park_Gate | |
| 173 | Park_Fountain | |
| 185, 188 | Playground, Basketball_Half | |
| 199, 200 | Transition_Verge_Edge, _Corner_Outer | city sidewalk → Countryside grass |
| 202 | Transition_Verge_Street | city street → Countryside road, with town signs |

The numbers are the same as in the full edition. The `Transition_*` tiles join the city to Snapscape – Countryside.

## Props

`Models/*/2_Props/` holds standalone props, one asset per file. The pivot is at the ground contact point under the
middle and all props face the same way (the model's front).

| Prop | |
|---|---|
| `Prop_Lamp_Street_01`, `Prop_Lamp_Park_01` | street lamp, park lamp |
| `Prop_Traffic_Light_01`, `Prop_Sign_Stop_01`, `Prop_Sign_Street_Name_01` | traffic light, stop sign, street name sign |
| `Prop_Traffic_Cone_01`, `Prop_Bollard_Steel_01` | |
| `Prop_Fire_Hydrant_01`, `Prop_Mailbox_01`, `Prop_Phone_Booth_01`, `Prop_Parking_Meter_01` | |
| `Prop_Trash_Bin_01`, `Prop_Bench_Metal_01`, `Prop_Bike_Rack_01` | |
| `Prop_Tree_Street_01`, `Prop_Tree_Park_01`, `Prop_Bush_City_01` | |
| `Prop_Sedan_01` | sedan; the wheels are separate child objects pivoted on the axle (`_Wheel_FL`, `_FR`, `_BL`, `_BR`) |

## Hierarchy and materials

Each tile has a root terrain mesh plus children: `NN_Pavement` (sidewalks, paving), `NN_Road` (carriageways and road
markings), `NN_Water`, `NN_Tree_*`, `NN_Signs` and `NN_Accents`, a single mesh that holds the small decoration of the
tile. Delete or hide `NN_Accents` for a cleaner look.

The models use 5 material slots. All of them can share one vertex color material; the names let you give water or
roads different settings (for example transparency or smoothness).

| Material | Used for |
|---|---|
| M_LowPolyCity | ground, curbs, walls, bridges, the car and props |
| M_Pavement | sidewalks, plazas, paths |
| M_Road | carriageways and their markings |
| M_LowPolyTree | trees, plants, tile accents |
| Water | canal, fountain |

The models have no colliders. Generate them in your engine (a mesh collider on the root terrain, `NN_Pavement` and
`NN_Road` is enough for walking and driving).
