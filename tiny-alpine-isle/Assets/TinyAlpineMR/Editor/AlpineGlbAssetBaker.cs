#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TinyAlpineMR.Editor
{
    /// <summary>
    /// 零冲突离线 GLB 原生资产烘焙器：
    /// - 不注册默认 .glb ScriptedImporter，彻底避免与 PICO Unity SDK (UnityGLTF) 冲突；
    /// - 读取 Assets/TinyAlpineMR/RawGLB/*.glb，将 glTF 右手系翻 Z 转为 Unity 左手系 (x, y, -z) 并翻转三角形绕序；
    /// - 将 glTF 线性 COLOR_0 精确编码为 sRGB 无压缩点采样调色板 PNG 贴图，赋给标准 URP/Lit 材质；
    /// - 为 Window_Glow / Fire_Glow / Lamp_Glow 分别烘焙独立亮/灭双材质（兼容 PICO Spatial Engine，不使用 MaterialPropertyBlock）；
    /// - 将 Alpine_Nature_Props.glb 中的 5 个独立道具拆分为各自原点归零的原生 .prefab。
    /// </summary>
    public static class AlpineGlbAssetBaker
    {
        public const string RawGlbFolder = "Assets/TinyAlpineMR/RawGLB";
        public const string BakedRootFolder = "Assets/TinyAlpineMR/Baked";
        public const string BakedMeshesFolder = "Assets/TinyAlpineMR/Baked/Meshes";
        public const string BakedMaterialsFolder = "Assets/TinyAlpineMR/Baked/Materials";
        public const string BakedPrefabsFolder = "Assets/TinyAlpineMR/Baked/Prefabs";
        public const string PalettePngPath = "Assets/TinyAlpineMR/Baked/Materials/Alpine_SharedPalette.png";

        public class BakedMaterialBank
        {
            public Material alpineMatte;
            public Material glacierWater;
            public Material windowLit;
            public Material windowDim;
            public Material fireLit;
            public Material fireDim;
            public Material lampLit;
            public Material lampDim;
        }

        [MenuItem("TinyAlpineMR/0. Bake Raw GLB Models to Native URP Prefabs (离线烘焙 6 套真模型)")]
        public static BakedMaterialBank BakeAllRawGlbs()
        {
            EnsureFolders();

            string[] glbFiles = new[]
            {
                "Alpine_Island_Base.glb",
                "Alpine_Log_Cabin.glb",
                "Alpine_Watermill.glb",
                "Alpine_Nature_Props.glb",
                "Alpine_Weather_Cloud.glb",
                "Alpine_Villager_Puppet.glb"
            };

            // 第一遍：收集全部 6 个 GLB 里的唯一线性 COLOR_0 颜色，生成全局共享无损调色板 PNG
            var colorToIndex = new Dictionary<Color32, int>();
            var paletteColors = new List<Color32>();
            // 0 号色固定预留纯白
            Color32 pureWhite = new Color32(255, 255, 255, 255);
            colorToIndex[pureWhite] = 0;
            paletteColors.Add(pureWhite);

            var parsedGlbs = new Dictionary<string, ParsedGlb>();
            foreach (string fn in glbFiles)
            {
                string fullPath = Path.Combine(Directory.GetCurrentDirectory(), RawGlbFolder, fn);
                if (!File.Exists(fullPath))
                {
                    Debug.LogWarning($"[AlpineGlbAssetBaker] 未找到 {fullPath}，跳过该模型。");
                    continue;
                }

                ParsedGlb parsed = ParseGlbBinary(fullPath);
                parsedGlbs[fn] = parsed;

                foreach (var mesh in parsed.meshes)
                {
                    foreach (var prim in mesh.primitives)
                    {
                        if (prim.linearColors == null) continue;
                        for (int i = 0; i < prim.linearColors.Length; i++)
                        {
                            Color32 srgb = LinearToSrgbColor32(prim.linearColors[i]);
                            if (!colorToIndex.ContainsKey(srgb))
                            {
                                colorToIndex[srgb] = paletteColors.Count;
                                paletteColors.Add(srgb);
                            }
                        }
                    }
                }
            }

            Texture2D paletteTex = BakeAndImportPaletteTexture(paletteColors, out int gridCellsPerRow);
            BakedMaterialBank matBank = CreateOrUpdateMaterialBank(paletteTex);

            // 第二遍：生成原生 Mesh .asset 与层级 .prefab
            foreach (var kv in parsedGlbs)
            {
                string fn = kv.Key;
                string baseName = Path.GetFileNameWithoutExtension(fn);
                ParsedGlb glb = kv.Value;

                if (baseName == "Alpine_Nature_Props")
                {
                    // 将 5 个横向展示的顶层节点各自归零局部偏移，导出为 5 个独立原生 Prefab
                    foreach (int rootIdx in glb.sceneRootNodes)
                    {
                        GlbNode rNode = glb.nodes[rootIdx];
                        string propName = string.IsNullOrEmpty(rNode.name) ? $"Prop_{rootIdx}" : rNode.name;
                        GameObject go = BuildNodeHierarchy(glb, rootIdx, baseName, colorToIndex, gridCellsPerRow, matBank, true);
                        SaveAsPrefab(go, $"{BakedPrefabsFolder}/{propName}.prefab");
                    }
                }
                else
                {
                    GameObject rootGo;
                    if (glb.sceneRootNodes.Count == 1)
                    {
                        rootGo = BuildNodeHierarchy(glb, glb.sceneRootNodes[0], baseName, colorToIndex, gridCellsPerRow, matBank, false);
                        rootGo.name = baseName;
                    }
                    else
                    {
                        rootGo = new GameObject(baseName);
                        foreach (int rootIdx in glb.sceneRootNodes)
                        {
                            GameObject child = BuildNodeHierarchy(glb, rootIdx, baseName, colorToIndex, gridCellsPerRow, matBank, false);
                            child.transform.SetParent(rootGo.transform, false);
                        }
                    }
                    SaveAsPrefab(rootGo, $"{BakedPrefabsFolder}/{baseName}.prefab");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AlpineGlbAssetBaker] 成功烘焙 {parsedGlbs.Count} 个 GLB 文件（共 {paletteColors.Count} 种精确 sRGB 色格）到 {BakedPrefabsFolder}！");
            return matBank;
        }

        private static GameObject BuildNodeHierarchy(
            ParsedGlb glb,
            int nodeIndex,
            string filePrefix,
            Dictionary<Color32, int> colorToIndex,
            int gridCellsPerRow,
            BakedMaterialBank matBank,
            bool zeroOutTopTranslation)
        {
            GlbNode node = glb.nodes[nodeIndex];
            string nodeName = string.IsNullOrEmpty(node.name) ? $"Node_{nodeIndex}" : node.name;
            GameObject go = new GameObject(nodeName);

            // glTF 右手系翻 Z -> Unity 左手系: pos = (x, y, -z), rot = (-qx, -qy, qz, qw)
            if (!zeroOutTopTranslation)
            {
                go.transform.localPosition = new Vector3(node.translation.x, node.translation.y, -node.translation.z);
            }
            else
            {
                go.transform.localPosition = Vector3.zero;
            }

            go.transform.localRotation = new Quaternion(-node.rotation.x, -node.rotation.y, node.rotation.z, node.rotation.w);
            go.transform.localScale = node.scale;

            if (node.meshIndex.HasValue && node.meshIndex.Value >= 0 && node.meshIndex.Value < glb.meshes.Count)
            {
                GlbMesh gMesh = glb.meshes[node.meshIndex.Value];
                if (gMesh.primitives.Count == 1)
                {
                    AttachPrimitiveMesh(go, filePrefix, nodeIndex, 0, gMesh.name, gMesh.primitives[0], glb.materials, colorToIndex, gridCellsPerRow, matBank);
                }
                else
                {
                    for (int pi = 0; pi < gMesh.primitives.Count; pi++)
                    {
                        GameObject sub = new GameObject($"{nodeName}_Prim_{pi}");
                        sub.transform.SetParent(go.transform, false);
                        AttachPrimitiveMesh(sub, filePrefix, nodeIndex, pi, gMesh.name, gMesh.primitives[pi], glb.materials, colorToIndex, gridCellsPerRow, matBank);
                    }
                }
            }

            foreach (int childIdx in node.children)
            {
                GameObject childGo = BuildNodeHierarchy(glb, childIdx, filePrefix, colorToIndex, gridCellsPerRow, matBank, false);
                childGo.transform.SetParent(go.transform, false);
            }

            return go;
        }

        private static void AttachPrimitiveMesh(
            GameObject targetGo,
            string filePrefix,
            int nodeIndex,
            int primIndex,
            string meshName,
            GlbPrimitive prim,
            List<string> matNames,
            Dictionary<Color32, int> colorToIndex,
            int gridCellsPerRow,
            BakedMaterialBank matBank)
        {
            int vCount = prim.positions.Length;
            var uPos = new Vector3[vCount];
            var uNorm = new Vector3[vCount];
            var uUv = new Vector2[vCount];

            bool hasNorm = prim.normals != null && prim.normals.Length == vCount;
            bool hasColor = prim.linearColors != null && prim.linearColors.Length == vCount;

            for (int i = 0; i < vCount; i++)
            {
                Vector3 p = prim.positions[i];
                uPos[i] = new Vector3(p.x, p.y, -p.z);

                if (hasNorm)
                {
                    Vector3 n = prim.normals[i];
                    uNorm[i] = new Vector3(n.x, n.y, -n.z).normalized;
                }

                int palIdx = 0;
                if (hasColor)
                {
                    Color32 c32 = LinearToSrgbColor32(prim.linearColors[i]);
                    if (!colorToIndex.TryGetValue(c32, out palIdx)) palIdx = 0;
                }

                int cx = palIdx % gridCellsPerRow;
                int cy = palIdx / gridCellsPerRow;
                uUv[i] = new Vector2((cx + 0.5f) / gridCellsPerRow, (cy + 0.5f) / gridCellsPerRow);
            }

            int[] rawIdx = prim.indices;
            if (rawIdx == null || rawIdx.Length == 0)
            {
                rawIdx = new int[vCount];
                for (int i = 0; i < vCount; i++) rawIdx[i] = i;
            }

            // 翻转轴 Z 后交换三角形第 2、3 顶点以维持正面朝外绕序
            int[] uTris = new int[rawIdx.Length];
            for (int t = 0; t + 2 < rawIdx.Length; t += 3)
            {
                uTris[t] = rawIdx[t];
                uTris[t + 1] = rawIdx[t + 2];
                uTris[t + 2] = rawIdx[t + 1];
            }

            string safeMeshName = string.IsNullOrEmpty(meshName) ? $"Mesh_{nodeIndex}_{primIndex}" : $"{meshName}_{nodeIndex}_{primIndex}";
            string meshAssetPath = $"{BakedMeshesFolder}/{filePrefix}_{SanitizeFileName(safeMeshName)}.asset";

            Mesh unityMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);
            bool isNew = unityMesh == null;
            if (isNew) unityMesh = new Mesh();
            else unityMesh.Clear();

            unityMesh.name = safeMeshName;
            if (vCount > 65535) unityMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            unityMesh.vertices = uPos;
            if (hasNorm) unityMesh.normals = uNorm;
            unityMesh.uv = uUv;
            unityMesh.triangles = uTris;
            if (!hasNorm) unityMesh.RecalculateNormals();
            unityMesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(unityMesh, meshAssetPath);
            else EditorUtility.SetDirty(unityMesh);

            MeshFilter mf = targetGo.AddComponent<MeshFilter>();
            mf.sharedMesh = unityMesh;

            MeshRenderer mr = targetGo.AddComponent<MeshRenderer>();
            string gltfMatName = (prim.materialIndex.HasValue && prim.materialIndex.Value >= 0 && prim.materialIndex.Value < matNames.Count)
                ? matNames[prim.materialIndex.Value]
                : "Alpine_Matte";

            mr.sharedMaterial = ResolveMaterial(targetGo.name, gltfMatName, matBank);
        }

        private static Material ResolveMaterial(string nodeName, string gltfMatName, BakedMaterialBank bank)
        {
            if (nodeName.IndexOf("Window_Glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gltfMatName.IndexOf("Hearth", StringComparison.OrdinalIgnoreCase) >= 0)
                return bank.windowDim;

            if (nodeName.IndexOf("Fire_Glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gltfMatName.IndexOf("Fire", StringComparison.OrdinalIgnoreCase) >= 0)
                return bank.fireDim;

            if (nodeName.IndexOf("Lamp_Glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                gltfMatName.IndexOf("Lamp", StringComparison.OrdinalIgnoreCase) >= 0)
                return bank.lampDim;

            if (gltfMatName.IndexOf("Glacier", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nodeName.IndexOf("Stream_Water", StringComparison.OrdinalIgnoreCase) >= 0)
                return bank.glacierWater;

            return bank.alpineMatte;
        }

        private static Texture2D BakeAndImportPaletteTexture(List<Color32> colors, out int cellsPerRow)
        {
            cellsPerRow = 16; // 16x16 = 256 种颜色上限（当前全套共约 100 种颜色）
            while (cellsPerRow * cellsPerRow < colors.Count) cellsPerRow *= 2;

            const int cellPixelSize = 4;
            int texSize = cellsPerRow * cellPixelSize;
            var tempTex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false, false);
            var pixels = new Color32[texSize * texSize];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);

            for (int idx = 0; idx < colors.Count; idx++)
            {
                int cx = idx % cellsPerRow;
                int cy = idx / cellsPerRow;
                Color32 col = colors[idx];
                for (int py = 0; py < cellPixelSize; py++)
                {
                    for (int px = 0; px < cellPixelSize; px++)
                    {
                        int x = cx * cellPixelSize + px;
                        int y = cy * cellPixelSize + py;
                        pixels[y * texSize + x] = col;
                    }
                }
            }

            tempTex.SetPixels32(pixels);
            tempTex.Apply(false, false);
            byte[] pngBytes = tempTex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tempTex);

            string diskPath = Path.Combine(Directory.GetCurrentDirectory(), PalettePngPath);
            File.WriteAllBytes(diskPath, pngBytes);
            AssetDatabase.ImportAsset(PalettePngPath, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter ti = AssetImporter.GetAtPath(PalettePngPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Point;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePngPath);
        }

        private static BakedMaterialBank CreateOrUpdateMaterialBank(Texture2D paletteTex)
        {
            var bank = new BakedMaterialBank
            {
                alpineMatte  = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Alpine_Matte_URP.mat", Color.white, 0.20f, paletteTex, false, Color.black),
                glacierWater = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Alpine_Glacier_URP.mat", Color.white, 0.80f, paletteTex, false, Color.black),

                // 保留原始 GLB 中三组发光体各自不同的琥珀/火焰/风灯色泽与强度
                windowLit = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Hearth_Amber_Lit.mat", new Color(1.0f, 0.75f, 0.36f), 0.35f, null, true, new Color(1.25f, 0.72f, 0.22f)),
                windowDim = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Hearth_Amber_Dim.mat", new Color(0.30f, 0.23f, 0.18f), 0.30f, null, false, Color.black),

                fireLit   = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Fire_Amber_Lit.mat",   new Color(1.0f, 0.48f, 0.12f), 0.25f, null, true, new Color(1.35f, 0.42f, 0.08f)),
                fireDim   = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Fire_Amber_Dim.mat",   new Color(0.34f, 0.20f, 0.14f), 0.20f, null, false, Color.black),

                lampLit   = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Lamp_Warm_Lit.mat",    new Color(1.0f, 0.70f, 0.28f), 0.35f, null, true, new Color(1.18f, 0.65f, 0.18f)),
                lampDim   = CreateOrUpdateUrpMat($"{BakedMaterialsFolder}/Lamp_Warm_Dim.mat",    new Color(0.32f, 0.25f, 0.19f), 0.30f, null, false, Color.black)
            };
            return bank;
        }

        private static Material CreateOrUpdateUrpMat(string path, Color baseCol, float smoothness, Texture2D baseMap, bool emissive, Color emissionCol)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = mat == null;
            if (isNew) mat = new Material(sh);
            else mat.shader = sh;

            mat.color = baseCol;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseMap);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }

            if (isNew) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SaveAsPrefab(GameObject tempRoot, string prefabPath)
        {
            PrefabUtility.SaveAsPrefabAsset(tempRoot, prefabPath);
            UnityEngine.Object.DestroyImmediate(tempRoot);
        }

        private static Color32 LinearToSrgbColor32(Vector3 lin)
        {
            return new Color32(LinearChannelToSrgbByte(lin.x), LinearChannelToSrgbByte(lin.y), LinearChannelToSrgbByte(lin.z), 255);
        }

        private static byte LinearChannelToSrgbByte(float c)
        {
            c = Mathf.Clamp01(c);
            float s = c <= 0.0031308f ? (12.92f * c) : (1.055f * Mathf.Pow(c, 1f / 2.4f) - 0.055f);
            return (byte)Mathf.Clamp(Mathf.RoundToInt(s * 255f), 0, 255);
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }

        private static void EnsureFolders()
        {
            CreateFolderIfNeeded("Assets", "TinyAlpineMR");
            CreateFolderIfNeeded("Assets/TinyAlpineMR", "RawGLB");
            CreateFolderIfNeeded("Assets/TinyAlpineMR", "Baked");
            CreateFolderIfNeeded("Assets/TinyAlpineMR/Baked", "Meshes");
            CreateFolderIfNeeded("Assets/TinyAlpineMR/Baked", "Materials");
            CreateFolderIfNeeded("Assets/TinyAlpineMR/Baked", "Prefabs");
            CreateFolderIfNeeded("Assets/TinyAlpineMR", "Scenes");
        }

        private static void CreateFolderIfNeeded(string parent, string folderName)
        {
            string combined = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(combined))
                AssetDatabase.CreateFolder(parent, folderName);
        }

        #region Minimal Self-Contained glTF 2.0 Binary (.glb) Parser

        private class ParsedGlb
        {
            public readonly List<string> materials = new List<string>();
            public readonly List<GlbMesh> meshes = new List<GlbMesh>();
            public readonly List<GlbNode> nodes = new List<GlbNode>();
            public readonly List<int> sceneRootNodes = new List<int>();
        }

        private class GlbNode
        {
            public string name;
            public int? meshIndex;
            public Vector3 translation = Vector3.zero;
            public Quaternion rotation = Quaternion.identity;
            public Vector3 scale = Vector3.one;
            public readonly List<int> children = new List<int>();
        }

        private class GlbMesh
        {
            public string name;
            public readonly List<GlbPrimitive> primitives = new List<GlbPrimitive>();
        }

        private class GlbPrimitive
        {
            public int? materialIndex;
            public Vector3[] positions;
            public Vector3[] normals;
            public Vector3[] linearColors;
            public int[] indices;
        }

        private static ParsedGlb ParseGlbBinary(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            using (var ms = new MemoryStream(bytes))
            using (var br = new BinaryReader(ms))
            {
                uint magic = br.ReadUInt32();
                if (magic != 0x46546C67) throw new InvalidDataException($"Not a valid GLB: {path}");
                br.ReadUInt32(); // version
                br.ReadUInt32(); // total length

                uint jsonLen = br.ReadUInt32();
                uint jsonType = br.ReadUInt32();
                if (jsonType != 0x4E4F534A) throw new InvalidDataException("Missing JSON chunk in GLB");
                string jsonText = Encoding.UTF8.GetString(br.ReadBytes((int)jsonLen));

                byte[] binChunk = Array.Empty<byte>();
                if (ms.Position + 8 <= ms.Length)
                {
                    uint binLen = br.ReadUInt32();
                    br.ReadUInt32(); // BIN type
                    binChunk = br.ReadBytes((int)binLen);
                }

                var root = MiniJsonParser.Parse(jsonText) as Dictionary<string, object>;
                var result = new ParsedGlb();

                var bufferViews = GetList(root, "bufferViews");
                var accessors = GetList(root, "accessors");

                foreach (var mObj in GetList(root, "materials"))
                {
                    var mDict = mObj as Dictionary<string, object>;
                    result.materials.Add(GetString(mDict, "name") ?? "Alpine_Matte");
                }

                foreach (var meshObj in GetList(root, "meshes"))
                {
                    var mDict = meshObj as Dictionary<string, object>;
                    var gMesh = new GlbMesh { name = GetString(mDict, "name") };
                    foreach (var pObj in GetList(mDict, "primitives"))
                    {
                        var pDict = pObj as Dictionary<string, object>;
                        var attrs = GetDict(pDict, "attributes");
                        int? posAcc = GetNullableInt(attrs, "POSITION");
                        if (!posAcc.HasValue) continue;

                        int? normAcc = GetNullableInt(attrs, "NORMAL");
                        int? colAcc = GetNullableInt(attrs, "COLOR_0");
                        int? idxAcc = GetNullableInt(pDict, "indices");

                        var prim = new GlbPrimitive
                        {
                            materialIndex = GetNullableInt(pDict, "material"),
                            positions = ReadVec3Accessor(accessors, bufferViews, binChunk, posAcc.Value),
                            normals = normAcc.HasValue ? ReadVec3Accessor(accessors, bufferViews, binChunk, normAcc.Value) : null,
                            linearColors = colAcc.HasValue ? ReadColorVec3Accessor(accessors, bufferViews, binChunk, colAcc.Value) : null,
                            indices = idxAcc.HasValue ? ReadIndicesAccessor(accessors, bufferViews, binChunk, idxAcc.Value) : null
                        };
                        gMesh.primitives.Add(prim);
                    }
                    result.meshes.Add(gMesh);
                }

                foreach (var nObj in GetList(root, "nodes"))
                {
                    var nDict = nObj as Dictionary<string, object>;
                    var gNode = new GlbNode
                    {
                        name = GetString(nDict, "name"),
                        meshIndex = GetNullableInt(nDict, "mesh")
                    };

                    var tList = GetList(nDict, "translation");
                    if (tList.Count == 3)
                        gNode.translation = new Vector3(ToFloat(tList[0]), ToFloat(tList[1]), ToFloat(tList[2]));

                    var rList = GetList(nDict, "rotation");
                    if (rList.Count == 4)
                        gNode.rotation = new Quaternion(ToFloat(rList[0]), ToFloat(rList[1]), ToFloat(rList[2]), ToFloat(rList[3]));

                    var sList = GetList(nDict, "scale");
                    if (sList.Count == 3)
                        gNode.scale = new Vector3(ToFloat(sList[0]), ToFloat(sList[1]), ToFloat(sList[2]));

                    foreach (var cObj in GetList(nDict, "children"))
                        gNode.children.Add(Convert.ToInt32(cObj, CultureInfo.InvariantCulture));

                    result.nodes.Add(gNode);
                }

                int sceneIdx = GetNullableInt(root, "scene") ?? 0;
                var scenes = GetList(root, "scenes");
                if (sceneIdx >= 0 && sceneIdx < scenes.Count)
                {
                    var sDict = scenes[sceneIdx] as Dictionary<string, object>;
                    foreach (var rIdxObj in GetList(sDict, "nodes"))
                        result.sceneRootNodes.Add(Convert.ToInt32(rIdxObj, CultureInfo.InvariantCulture));
                }

                return result;
            }
        }

        private static Vector3[] ReadVec3Accessor(List<object> accessors, List<object> bufferViews, byte[] bin, int accIdx)
        {
            var acc = accessors[accIdx] as Dictionary<string, object>;
            int count = GetNullableInt(acc, "count") ?? 0;
            int bvIdx = GetNullableInt(acc, "bufferView") ?? 0;
            int accOffset = GetNullableInt(acc, "byteOffset") ?? 0;

            var bv = bufferViews[bvIdx] as Dictionary<string, object>;
            int bvOffset = GetNullableInt(bv, "byteOffset") ?? 0;
            int stride = GetNullableInt(bv, "byteStride") ?? 12;
            if (stride == 0) stride = 12;

            var arr = new Vector3[count];
            int baseOff = bvOffset + accOffset;
            for (int i = 0; i < count; i++)
            {
                int o = baseOff + i * stride;
                arr[i] = new Vector3(
                    BitConverter.ToSingle(bin, o),
                    BitConverter.ToSingle(bin, o + 4),
                    BitConverter.ToSingle(bin, o + 8));
            }
            return arr;
        }

        private static Vector3[] ReadColorVec3Accessor(List<object> accessors, List<object> bufferViews, byte[] bin, int accIdx)
        {
            var acc = accessors[accIdx] as Dictionary<string, object>;
            int count = GetNullableInt(acc, "count") ?? 0;
            int compType = GetNullableInt(acc, "componentType") ?? 5126;
            string typeStr = GetString(acc, "type") ?? "VEC3";
            int numComps = typeStr == "VEC4" ? 4 : 3;

            int bvIdx = GetNullableInt(acc, "bufferView") ?? 0;
            int accOffset = GetNullableInt(acc, "byteOffset") ?? 0;
            var bv = bufferViews[bvIdx] as Dictionary<string, object>;
            int bvOffset = GetNullableInt(bv, "byteOffset") ?? 0;
            int compBytes = compType == 5126 ? 4 : (compType == 5123 ? 2 : 1);
            int stride = GetNullableInt(bv, "byteStride") ?? (numComps * compBytes);
            if (stride == 0) stride = numComps * compBytes;

            var arr = new Vector3[count];
            int baseOff = bvOffset + accOffset;
            for (int i = 0; i < count; i++)
            {
                int o = baseOff + i * stride;
                if (compType == 5126)
                {
                    arr[i] = new Vector3(
                        BitConverter.ToSingle(bin, o),
                        BitConverter.ToSingle(bin, o + 4),
                        BitConverter.ToSingle(bin, o + 8));
                }
                else if (compType == 5123)
                {
                    arr[i] = new Vector3(
                        BitConverter.ToUInt16(bin, o) / 65535f,
                        BitConverter.ToUInt16(bin, o + 2) / 65535f,
                        BitConverter.ToUInt16(bin, o + 4) / 65535f);
                }
                else
                {
                    arr[i] = new Vector3(bin[o] / 255f, bin[o + 1] / 255f, bin[o + 2] / 255f);
                }
            }
            return arr;
        }

        private static int[] ReadIndicesAccessor(List<object> accessors, List<object> bufferViews, byte[] bin, int accIdx)
        {
            var acc = accessors[accIdx] as Dictionary<string, object>;
            int count = GetNullableInt(acc, "count") ?? 0;
            int compType = GetNullableInt(acc, "componentType") ?? 5123;
            int bvIdx = GetNullableInt(acc, "bufferView") ?? 0;
            int accOffset = GetNullableInt(acc, "byteOffset") ?? 0;
            var bv = bufferViews[bvIdx] as Dictionary<string, object>;
            int bvOffset = GetNullableInt(bv, "byteOffset") ?? 0;

            var res = new int[count];
            int baseOff = bvOffset + accOffset;
            for (int i = 0; i < count; i++)
            {
                if (compType == 5125) res[i] = (int)BitConverter.ToUInt32(bin, baseOff + i * 4);
                else if (compType == 5123) res[i] = BitConverter.ToUInt16(bin, baseOff + i * 2);
                else res[i] = bin[baseOff + i];
            }
            return res;
        }

        private static List<object> GetList(Dictionary<string, object> d, string key)
        {
            if (d != null && d.TryGetValue(key, out object v) && v is List<object> l) return l;
            return new List<object>();
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> d, string key)
        {
            if (d != null && d.TryGetValue(key, out object v) && v is Dictionary<string, object> sub) return sub;
            return null;
        }

        private static string GetString(Dictionary<string, object> d, string key)
        {
            if (d != null && d.TryGetValue(key, out object v) && v != null) return v.ToString();
            return null;
        }

        private static int? GetNullableInt(Dictionary<string, object> d, string key)
        {
            if (d != null && d.TryGetValue(key, out object v) && v != null)
                return Convert.ToInt32(v, CultureInfo.InvariantCulture);
            return null;
        }

        private static float ToFloat(object v) => Convert.ToSingle(v, CultureInfo.InvariantCulture);

        /// <summary>
        /// 极简自包含 JSON 解析器（仅服务于编辑器离线解析 GLB JSON 头，无任何第三方包依赖）
        /// </summary>
        private sealed class MiniJsonParser
        {
            private readonly string _s;
            private int _p;

            private MiniJsonParser(string s) { _s = s; _p = 0; }
            public static object Parse(string json) => new MiniJsonParser(json).ParseValue();

            private void SkipWs()
            {
                while (_p < _s.Length && char.IsWhiteSpace(_s[_p])) _p++;
            }

            private object ParseValue()
            {
                SkipWs();
                if (_p >= _s.Length) return null;
                char c = _s[_p];
                if (c == '{') return ParseObj();
                if (c == '[') return ParseArr();
                if (c == '"') return ParseStr();
                if (c == 't' || c == 'f') return ParseBool();
                if (c == 'n') { _p += 4; return null; }
                return ParseNum();
            }

            private Dictionary<string, object> ParseObj()
            {
                var d = new Dictionary<string, object>();
                _p++; // '{'
                while (true)
                {
                    SkipWs();
                    if (_p >= _s.Length || _s[_p] == '}') { _p++; break; }
                    string k = ParseStr();
                    SkipWs();
                    if (_p < _s.Length && _s[_p] == ':') _p++;
                    d[k] = ParseValue();
                    SkipWs();
                    if (_p < _s.Length && _s[_p] == ',') _p++;
                }
                return d;
            }

            private List<object> ParseArr()
            {
                var l = new List<object>();
                _p++; // '['
                while (true)
                {
                    SkipWs();
                    if (_p >= _s.Length || _s[_p] == ']') { _p++; break; }
                    l.Add(ParseValue());
                    SkipWs();
                    if (_p < _s.Length && _s[_p] == ',') _p++;
                }
                return l;
            }

            private string ParseStr()
            {
                _p++; // '"'
                var sb = new StringBuilder();
                while (_p < _s.Length)
                {
                    char c = _s[_p++];
                    if (c == '"') break;
                    if (c == '\\' && _p < _s.Length)
                    {
                        char esc = _s[_p++];
                        if (esc == '"' || esc == '\\' || esc == '/') sb.Append(esc);
                        else if (esc == 'n') sb.Append('\n');
                        else if (esc == 'r') sb.Append('\r');
                        else if (esc == 't') sb.Append('\t');
                        else if (esc == 'u' && _p + 4 <= _s.Length)
                        {
                            sb.Append((char)Convert.ToInt32(_s.Substring(_p, 4), 16));
                            _p += 4;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            private bool ParseBool()
            {
                if (_s[_p] == 't') { _p += 4; return true; }
                _p += 5; return false;
            }

            private object ParseNum()
            {
                int start = _p;
                bool isFloat = false;
                while (_p < _s.Length)
                {
                    char c = _s[_p];
                    if ((c >= '0' && c <= '9') || c == '-' || c == '+') _p++;
                    else if (c == '.' || c == 'e' || c == 'E') { isFloat = true; _p++; }
                    else break;
                }
                string sub = _s.Substring(start, _p - start);
                if (isFloat) return double.Parse(sub, CultureInfo.InvariantCulture);
                if (long.TryParse(sub, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lv)) return lv;
                return double.Parse(sub, CultureInfo.InvariantCulture);
            }
        }

        #endregion
    }
}
#endif
