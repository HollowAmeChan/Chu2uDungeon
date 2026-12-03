using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Generates standardized, seamless 2m x 2m dungeon architecture prefabs (Floors, Chasm Water,
    /// Walls, Doors, One-Way Shortcuts) with named DungeonModuleSockets mount points, plus standardized
    /// socket-mountable alpha-cutout prop prefabs and the outer HDR atmospheric skybox material.
    /// </summary>
    public static class Chu2uDungeonModulesBuilder
    {
        public const string ModuleDir = "Assets/_Project/Prefabs/Dungeon";
        internal const string ViridisModuleDir = ModuleDir + "/F2_Viridis";
        public const string PropDir   = "Assets/_Project/Prefabs/Dungeon/Props";
        public const string MatDir    = "Assets/_Project/Art/Palettes";
        public const string SkyMatPath = "Assets/_Project/Art/Palettes/M_Chu2u_HdrAtmosphereSky.mat";

        public const float CellSize = 2.0f;
        public const float WallHeight = 1.78f;
        public const float WallThickness = 0.24f;

        [MenuItem("Chu2uDungeon/Visual/Build Standardized Dungeon Modules & HDR Skybox")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Path.GetFullPath(ModuleDir));
            Directory.CreateDirectory(Path.GetFullPath(PropDir));
            Directory.CreateDirectory(Path.GetFullPath(ViridisModuleDir));

            Chu2uPixelTexturesGenerator.GenerateAll();
            EnsureHdrAtmosphereSkyMaterial();

            Material floorWarm   = LoadMat("M_Env_FloorWarm");
            Material floorMint   = LoadMat("M_Env_FloorMint");
            Material chasmWater  = LoadMat("M_Env_ChasmWater");
            Material wallLight   = LoadMat("M_Env_WallLight");
            Material wallTrim    = LoadMat("M_Env_WallTrimBlue");
            Material wallCap     = LoadMat("M_Env_WallCapDark");
            Material signalGreen = LoadMat("M_Env_SignalGreen");
            Material doorBlue    = LoadMat("M_Prop_DoorBlue");

            Chu2uScenePropsBuilder.BuildAll();
            var biomeMaterials = Chu2uScenePropsBuilder.GetMaterials();
            // 1. Standardized Seamless 2.0m x 2.0m Floor & Chasm Modules (ZERO gaps between tiles!)
            BuildFloorPrefab("PF_Dungeon_Floor_WarmStone", floorWarm, isChasm: false);
            BuildFloorPrefab("PF_Dungeon_Floor_MintSignal", floorMint, isChasm: false);
            BuildFloorPrefab("PF_Tile_F0_BedroomFloor", biomeMaterials["M_Env_F0_BedroomFloor"], isChasm: false);
            BuildFloorPrefab("PF_Tile_F1_OfficeTerrazzo", biomeMaterials["M_Env_F1_OfficeTerrazzo"], isChasm: false);
            BuildFloorPrefab("PF_Tile_F1_OfficeCarpet", biomeMaterials["M_Env_F1_OfficeCarpet"], isChasm: false);
            BuildFloorPrefab("PF_Dungeon_Chasm_Water", chasmWater, isChasm: true);

            // 2. Standardized 2.0m Wall, Door & One-Way Shortcut Modules with 6 Inward Mount Sockets!
            BuildStandardWallPrefab("PF_Dungeon_Wall_Standard", wallLight, wallTrim, wallCap, signalGreen);
            BuildStandardWallPrefab("PF_Wall_F0_Bedroom", biomeMaterials["M_Env_F0_BedroomWall"], wallTrim, wallCap, signalGreen);
            BuildStandardWallPrefab("PF_Wall_F1_Office", biomeMaterials["M_Env_F1_OfficeWall"], wallTrim, wallCap, signalGreen);
            BuildGateWallPrefab("PF_Dungeon_Wall_Door", wallLight, doorBlue, signalGreen, isShortcut: false);
            BuildGateWallPrefab("PF_Dungeon_Wall_OneWayShortcut", wallLight, signalGreen, signalGreen, isShortcut: true);

            BuildFloorPrefab("PF_Tile_F2A_Soil", biomeMaterials["M_Env_F2A_GardenSoil"], false, ViridisModuleDir);
            BuildFloorPrefab("PF_Tile_F2A_Path", biomeMaterials["M_Env_F2A_SteppingStones"], false, ViridisModuleDir);
            BuildFloorPrefab("PF_Tile_F2B_Epoxy", biomeMaterials["M_Env_F2B_LabEpoxy"], false, ViridisModuleDir);
            BuildFloorPrefab("PF_Tile_F2B_Accent", biomeMaterials["M_Env_F2B_LabTileAccent"], false, ViridisModuleDir);
            BuildStandardWallPrefab("PF_Wall_F2A_Conservatory", biomeMaterials["M_Env_F2A_ConservatoryWall"], wallTrim, wallCap, signalGreen, ViridisModuleDir);
            BuildStandardWallPrefab("PF_Wall_F2B_Lab", biomeMaterials["M_Env_F2B_LabWall"], wallTrim, wallCap, signalGreen, ViridisModuleDir);

            // 3. Standardized Socket-Mountable Cutout Prop Prefabs (Vines, Ferns, Reeds, Poster, Cable, FloorMoss!)
            Material LoadCutout(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Chu2uPixelTexturesGenerator.CutoutMatDir}/{n}.mat");
            BuildSingleQuadPropPrefab("PF_Prop_Cutout_VineHang",   LoadCutout("M_Cutout_VineHang"),   new Vector2(1.16f, 0.92f), Vector3.zero, Quaternion.identity);
            BuildSingleQuadPropPrefab("PF_Prop_Cutout_WallPoster", LoadCutout("M_Cutout_WallPoster"), new Vector2(0.76f, 0.76f), Vector3.zero, Quaternion.Euler(0f, 0f, -3.5f));
            BuildSingleQuadPropPrefab("PF_Prop_Cutout_CableLoop",  LoadCutout("M_Cutout_CableLoop"),  new Vector2(1.66f, 0.86f), Vector3.zero, Quaternion.identity);
            BuildSingleQuadPropPrefab("PF_Prop_Cutout_FloorMoss",  LoadCutout("M_Cutout_FloorMoss"),  new Vector2(1.48f, 1.48f), new Vector3(0f, 0.012f, 0f), Quaternion.Euler(90f, 0f, 0f));
            BuildCrossedPropPrefab("PF_Prop_Cutout_CornerFern",    LoadCutout("M_Cutout_CornerFern"), new Vector2(0.68f, 0.62f), new Vector3(0f, 0.30f, 0f));
            BuildCrossedPropPrefab("PF_Prop_Cutout_ChasmReed",     LoadCutout("M_Cutout_ChasmReed"),  new Vector2(0.58f, 0.62f), new Vector3(0f, -0.02f, 0f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Chu2uDungeonModulesBuilder] Built standardized modular dungeon prefabs, sockets & HDR skybox.");
        }

        public static Material EnsureHdrAtmosphereSkyMaterial()
        {
            Shader skyShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/Chu2u_HdrAtmosphereSkybox.shader")
                ?? Shader.Find("Chu2u/HdrAtmosphereSkybox");
            if (skyShader == null)
            {
                Debug.LogWarning("[Chu2uDungeonModulesBuilder] Shader 'Chu2u/HdrAtmosphereSkybox' not found yet.");
                return null;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, SkyMatPath);
            }
            else
            {
                mat.shader = skyShader;
            }
            // Dreamy Y2K Cyber-Twilight HDR Atmosphere framing 1F Signal Atrium
            mat.SetFloat("_Exposure", 1.12f);
            mat.SetColor("_ZenithColor",  new Color(0.08f, 0.12f, 0.26f, 1f));
            mat.SetColor("_HorizonColor", new Color(0.24f, 0.42f, 0.62f, 1f));
            mat.SetColor("_NadirColor",   new Color(0.06f, 0.08f, 0.14f, 1f));
            mat.SetColor("_NebulaTint",   new Color(0.18f, 0.56f, 0.50f, 1f));
            mat.SetFloat("_HorizonPower", 2.5f);
            mat.SetVector("_SunDirection", new Vector4(0.42f, 0.48f, 0.77f, 0f));
            mat.SetColor("_SunGlowColor", new Color(0.92f, 0.96f, 0.64f, 1f));
            mat.SetFloat("_SunHaloPower", 16f);
            mat.SetFloat("_StarIntensity", 0.78f);
            mat.SetFloat("_UsePanorama", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");

        private static void BuildFloorPrefab(string prefabName, Material mat, bool isChasm, string directory = ModuleDir)
        {
            var root = new GameObject(prefabName);
            try
            {
                if (isChasm)
                {
                    // Seamless 2.0m x 2.0m recessed chasm water surface (zero gaps!)
                    AddBox(root.transform, "ChasmWaterMesh", new Vector3(0f, -0.38f, 0f), new Vector3(CellSize, 0.16f, CellSize), mat);
                }
                else
                {
                    // Seamless flush 2.00m x 2.00m stone/mint tile (ZERO 2cm seam gap, ZERO outline!)
                    AddBox(root.transform, "FloorMesh", new Vector3(0f, -0.10f, 0f), new Vector3(CellSize, 0.20f, CellSize), mat);
                }

                // Standardized 9 Floor Mount Sockets (Center + 4 Corners + 4 Edge Midpoints)
                var sockRoot = new GameObject("Sockets").transform;
                sockRoot.SetParent(root.transform, false);
                var list = new List<DungeonSocketEntry>
                {
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorCenter,   new Vector3( 0.00f, 0f,  0.00f), 0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorCornerNE, new Vector3( 0.72f, 0f,  0.72f), 225f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorCornerNW, new Vector3(-0.72f, 0f,  0.72f), 135f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorCornerSE, new Vector3( 0.72f, 0f, -0.72f), 315f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorCornerSW, new Vector3(-0.72f, 0f, -0.72f), 45f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorEdgeN,    new Vector3( 0.00f, 0f,  0.80f), 180f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorEdgeS,    new Vector3( 0.00f, 0f, -0.80f), 0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorEdgeE,    new Vector3( 0.80f, 0f,  0.00f), 270f),
                    MakeSocket(sockRoot, DungeonSocketSlot.FloorEdgeW,    new Vector3(-0.80f, 0f,  0.00f), 90f)
                };
                var comp = root.AddComponent<DungeonModuleSockets>();
                comp.SetSockets(list);

                SavePrefab(root, $"{directory}/{prefabName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildStandardWallPrefab(string prefabName, Material wallLight, Material wallTrim, Material wallCap, Material signalGreen, string directory = ModuleDir)
        {
            // Canonical orientation: Wall spans local X (-1..+1), height Y (0..1.78), inward face looks toward local -Z!
            // (So placing at North edge with rotY = 0 faces inward South toward the room center; rotate Y = 90/180/270 for E/S/W!)
            var root = new GameObject(prefabName);
            try
            {
                AddBox(root.transform, "WallBody",       new Vector3(0f, WallHeight * 0.5f, 0f), new Vector3(CellSize, WallHeight, WallThickness), wallLight);

                // Use one consistently upright inward-facing UV surface. Built-in cube side UVs
                // invert the bedroom wainscot on the canonical -Z room-facing wall.
                var wallFace = GameObject.CreatePrimitive(PrimitiveType.Quad);
                wallFace.name = "WallInteriorSurface";
                wallFace.transform.SetParent(root.transform, false);
                wallFace.transform.localRotation = Quaternion.identity;
                wallFace.transform.localPosition = new Vector3(0f, WallHeight * 0.5f, -(WallThickness * 0.5f + 0.006f));
                wallFace.transform.localScale = new Vector3(CellSize - 0.01f, WallHeight, 1f);
                Object.DestroyImmediate(wallFace.GetComponent<Collider>());
                wallFace.GetComponent<Renderer>().sharedMaterial = wallLight;

                AddBox(root.transform, "WallTopCap",     new Vector3(0f, WallHeight + 0.04f, 0f), new Vector3(CellSize, 0.10f, WallThickness + 0.04f), wallCap);
                AddBox(root.transform, "WallUpperTrim",  new Vector3(0f, WallHeight - 0.18f, -0.02f), new Vector3(CellSize - 0.01f, 0.14f, WallThickness + 0.02f), wallTrim);
                AddBox(root.transform, "WallSignalLine", new Vector3(0f, 0.36f, -(WallThickness * 0.5f + 0.01f)), new Vector3(CellSize - 0.14f, 0.08f, 0.04f), signalGreen);

                // Standardized 6 Wall Mount Sockets facing inward (-Z)
                float faceZ = -(WallThickness * 0.5f + 0.036f);
                var sockRoot = new GameObject("Sockets").transform;
                sockRoot.SetParent(root.transform, false);
                var list = new List<DungeonSocketEntry>
                {
                    MakeSocket(sockRoot, DungeonSocketSlot.WallTopHang,   new Vector3( 0.00f, WallHeight - 0.34f, faceZ - 0.015f), 0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.WallCenter,    new Vector3( 0.00f, 1.04f,              faceZ),          0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.WallLeft,      new Vector3(-0.62f, 1.14f,              faceZ),          0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.WallRight,     new Vector3( 0.62f, 1.14f,              faceZ),          0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.WallBaseLeft,  new Vector3(-0.64f, 0.00f,              faceZ - 0.14f),  0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.WallBaseRight, new Vector3( 0.64f, 0.00f,              faceZ - 0.14f),  0f)
                };
                var comp = root.AddComponent<DungeonModuleSockets>();
                comp.SetSockets(list);

                SavePrefab(root, $"{directory}/{prefabName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildGateWallPrefab(string prefabName, Material wallLight, Material frameMat, Material signalGreen, bool isShortcut)
        {
            var root = new GameObject(prefabName);
            try
            {
                AddBox(root.transform, "PillarLeft",  new Vector3(-0.78f, WallHeight * 0.5f, 0f), new Vector3(0.46f, WallHeight, WallThickness), wallLight);
                AddBox(root.transform, "PillarRight", new Vector3( 0.78f, WallHeight * 0.5f, 0f), new Vector3(0.46f, WallHeight, WallThickness), wallLight);
                AddBox(root.transform, "TopLintel",   new Vector3( 0.00f, WallHeight - 0.12f, 0f), new Vector3(CellSize + 0.08f, 0.34f, WallThickness + 0.04f), frameMat);

                if (isShortcut)
                {
                    AddBox(root.transform, "ShortcutBarrier", new Vector3(0f, 0.55f, 0f), new Vector3(1.12f, 0.90f, 0.10f), signalGreen);
                }

                var sockRoot = new GameObject("Sockets").transform;
                sockRoot.SetParent(root.transform, false);
                float faceZ = -(WallThickness * 0.5f + 0.04f);
                var list = new List<DungeonSocketEntry>
                {
                    MakeSocket(sockRoot, DungeonSocketSlot.WallLeft,  new Vector3(-0.78f, 1.14f, faceZ), 0f),
                    MakeSocket(sockRoot, DungeonSocketSlot.WallRight, new Vector3( 0.78f, 1.14f, faceZ), 0f)
                };
                var comp = root.AddComponent<DungeonModuleSockets>();
                comp.SetSockets(list);

                SavePrefab(root, $"{ModuleDir}/{prefabName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildSingleQuadPropPrefab(string prefabName, Material mat, Vector2 size, Vector3 localPos, Quaternion localRot)
        {
            var root = new GameObject(prefabName);
            try
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "CutoutQuad";
                q.transform.SetParent(root.transform, false);
                q.transform.localPosition = localPos;
                q.transform.localRotation = localRot;
                q.transform.localScale = new Vector3(size.x, size.y, 1f);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                if (mat != null) q.GetComponent<Renderer>().sharedMaterial = mat;
                SavePrefab(root, $"{PropDir}/{prefabName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildCrossedPropPrefab(string prefabName, Material mat, Vector2 size, Vector3 localPos)
        {
            var root = new GameObject(prefabName);
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = i == 0 ? "CutoutQuad_A" : "CutoutQuad_B";
                    q.transform.SetParent(root.transform, false);
                    q.transform.localPosition = localPos;
                    q.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 45f : -45f, 0f);
                    q.transform.localScale = new Vector3(size.x, size.y, 1f);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    if (mat != null) q.GetComponent<Renderer>().sharedMaterial = mat;
                }
                SavePrefab(root, $"{PropDir}/{prefabName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static DungeonSocketEntry MakeSocket(Transform parent, DungeonSocketSlot slot, Vector3 localPos, float yawDeg)
        {
            var go = new GameObject($"Socket_{slot}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            return new DungeonSocketEntry { Slot = slot, Anchor = go.transform };
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void SavePrefab(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
    }
}
