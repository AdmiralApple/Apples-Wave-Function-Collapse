using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WaveFunctionCollapse.Editor
{
    public static class BasicTileSetCreator
    {
        private const string RootFolder = "Assets/WaveFunctionCollapse/Generated";
        private const string PrefabFolder = RootFolder + "/Prefabs";
        private const string MaterialFolder = RootFolder + "/Materials";

        [MenuItem("Wave Function Collapse/Create Basic 3D Tile Set")]
        [MenuItem("Assets/Create/Wave Function Collapse/Basic 3D Tile Set")]
        public static void CreateBasic3DTileSet()
        {
            EnsureFolders();

            var groundMat = CreateMaterial("Ground_Mat", new Color(0.24f, 0.72f, 0.36f));
            var wallMat = CreateMaterial("Wall_Mat", new Color(0.2f, 0.2f, 0.25f));
            var pillarMat = CreateMaterial("Pillar_Mat", new Color(0.8f, 0.72f, 0.4f));
            var pathMat = CreateMaterial("Path_Mat", new Color(0.65f, 0.54f, 0.4f));

            var ground = CreateCubePrefab("GroundTile", new Vector3(1f, 0.2f, 1f), groundMat);
            var wall = CreateCubePrefab("WallTile", new Vector3(1f, 1.2f, 1f), wallMat);
            var pillar = CreateCubePrefab("PillarTile", new Vector3(0.6f, 1.4f, 0.6f), pillarMat);
            var path = CreateCubePrefab("PathTile", new Vector3(1f, 0.25f, 1f), pathMat);

            var groundNeighbors = AllowAll("Ground", "Wall", "Pillar", "Path");
            var wallNeighbors = AllowAll("Ground", "Wall");
            var pillarNeighbors = AllowAll("Ground");
            var pathNeighbors = AllowAll("Ground", "Path");

            var tileSet = ScriptableObject.CreateInstance<TileSet>();
            tileSet.tiles = new List<TileDefinition>
            {
                new TileDefinition
                {
                    id = "Ground",
                    prefab = ground,
                    weight = 4f,
                    neighbors = groundNeighbors
                },
                new TileDefinition
                {
                    id = "Wall",
                    prefab = wall,
                    weight = 1.5f,
                    neighbors = wallNeighbors
                },
                new TileDefinition
                {
                    id = "Pillar",
                    prefab = pillar,
                    weight = 0.6f,
                    neighbors = pillarNeighbors
                },
                new TileDefinition
                {
                    id = "Path",
                    prefab = path,
                    weight = 1.2f,
                    neighbors = pathNeighbors
                }
            };

            var assetPath = AssetDatabase.GenerateUniqueAssetPath($"{RootFolder}/Basic3DTileSet.asset");
            AssetDatabase.CreateAsset(tileSet, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = tileSet;
            EditorGUIUtility.PingObject(tileSet);

            EditorUtility.DisplayDialog(
                "Wave Function Collapse",
                $"Created basic 3D tiles and tile set at:\n{assetPath}\n\nPrefabs: {PrefabFolder}\nMaterials: {MaterialFolder}",
                "OK");
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(RootFolder);
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(MaterialFolder);
        }

        private static GameObject CreateCubePrefab(string name, Vector3 scale, Material material)
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = name;
            temp.transform.localScale = scale;

            var renderer = temp.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            var path = AssetDatabase.GenerateUniqueAssetPath($"{PrefabFolder}/{name}.prefab");
            PrefabUtility.SaveAsPrefabAsset(temp, path, out var success);
            Object.DestroyImmediate(temp);

            if (!success)
            {
                Debug.LogError($"Failed to create prefab at {path}");
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static Material CreateMaterial(string name, Color color)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { color = color };
            var path = AssetDatabase.GenerateUniqueAssetPath($"{MaterialFolder}/{name}.mat");
            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static NeighborConstraints AllowAll(params string[] ids)
        {
            return new NeighborConstraints
            {
                north = new List<string>(ids),
                east = new List<string>(ids),
                south = new List<string>(ids),
                west = new List<string>(ids)
            };
        }
    }
}
