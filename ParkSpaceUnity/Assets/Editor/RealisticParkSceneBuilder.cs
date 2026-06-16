using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class RealisticParkSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/RealisticPark.unity";
    private const string ParkFolder = "Assets/ParkSpace";
    private const string MaterialsFolder = "Assets/ParkSpace/Materials";
    private const string TexturesFolder = "Assets/ParkSpace/Textures";
    private const int Seed = 1427;

    private static readonly Vector3[] MainPath =
    {
        new Vector3(-33f, 0f, 16f),
        new Vector3(-22f, 0f, 11f),
        new Vector3(-10f, 0f, 7f),
        new Vector3(-1f, 0f, 3f),
        new Vector3(9f, 0f, -1f),
        new Vector3(20f, 0f, -7f),
        new Vector3(33f, 0f, -9f),
    };

    private static readonly Vector3[] SecondaryPath =
    {
        new Vector3(-8f, 0f, -28f),
        new Vector3(-4f, 0f, -16f),
        new Vector3(2f, 0f, -6f),
        new Vector3(8f, 0f, 4f),
        new Vector3(12f, 0f, 16f),
        new Vector3(17f, 0f, 29f),
    };

    [MenuItem("Park Space/Build Realistic Park Scene")]
    public static void BuildRealisticParkScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureFolder("Assets/Scenes");
        EnsureFolder(ParkFolder);
        EnsureFolder(MaterialsFolder);
        EnsureFolder(TexturesFolder);

        var rng = new System.Random(Seed);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "RealisticPark";

        var materials = CreateMaterials();
        ConfigureLightingAndAtmosphere();

        var root = new GameObject("Realistic Park - editable environment").transform;
        var terrainGroup = CreateGroup("Terrain Ground and Paths", root);
        var waterGroup = CreateGroup("Pond Water and Shoreline", root);
        var vegetationGroup = CreateGroup("Trees Shrubs Grass and Flowers", root);
        var furnitureGroup = CreateGroup("Benches Signs Bins and Park Details", root);
        var lightingGroup = CreateGroup("Lighting", root);
        var slotGroup = CreateGroup("Model Replacement Slots", root);

        CreateGroundMesh(terrainGroup, materials.Grass);
        CreatePathMesh("Curved Gravel Path - main", MainPath, 3.1f, materials.GravelPath, terrainGroup, true);
        CreatePathMesh("Curved Gravel Path - secondary", SecondaryPath, 2.1f, materials.GravelPath, terrainGroup, true);
        CreateIrregularPlaza("Small Stone Plaza", new Vector3(8f, 0f, 6f), 5.1f, 4.0f, materials.Paving, terrainGroup);
        CreatePond(waterGroup, materials);
        CreatePathEdgeDetails(terrainGroup, materials, rng);

        CreateRealisticTreeLayout(vegetationGroup, materials, rng);
        CreateShrubsAndGroundCover(vegetationGroup, materials, rng);
        CreateFurnitureAndDetails(furnitureGroup, materials, rng);
        CreateWarmLamps(lightingGroup, materials);
        CreateReplacementSlots(slotGroup, materials);
        CreateCamerasAndLight(lightingGroup);
        CreateSceneNotes(root);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        Selection.activeObject = sceneAsset;
        EditorGUIUtility.PingObject(sceneAsset);
        Debug.Log($"Realistic park scene generated at {ScenePath}");
    }

    private static ParkMaterials CreateMaterials()
    {
        return new ParkMaterials
        {
            Grass = GetMaterial("Realistic Grass Mix", new Color(0.24f, 0.42f, 0.19f), "grass_mix", 14f, 0.0f, 0.52f),
            GravelPath = GetMaterial("Compacted Gravel Path", new Color(0.48f, 0.43f, 0.35f), "gravel_path", 8f, 0.0f, 0.62f),
            Paving = GetMaterial("Aged Stone Paving", new Color(0.55f, 0.53f, 0.48f), "aged_paving", 7f, 0.0f, 0.7f),
            Bark = GetMaterial("Rough Tree Bark", new Color(0.28f, 0.16f, 0.08f), "bark", 3f, 0.0f, 0.8f),
            Leaves = GetMaterial("Leaf Cluster Spring", new Color(0.16f, 0.36f, 0.13f), "leaf_cluster", 5f, 0.0f, 0.5f),
            LeavesDark = GetMaterial("Leaf Cluster Deep", new Color(0.08f, 0.25f, 0.12f), "leaf_deep", 5f, 0.0f, 0.55f),
            Shrub = GetMaterial("Mixed Shrubs", new Color(0.12f, 0.31f, 0.12f), "shrubs", 5f, 0.0f, 0.55f),
            Stone = GetMaterial("Mottled Park Stone", new Color(0.43f, 0.42f, 0.39f), "stone_mottle", 4f, 0.0f, 0.82f),
            Wood = GetMaterial("Weathered Bench Wood", new Color(0.45f, 0.29f, 0.16f), "weathered_wood", 3f, 0.0f, 0.72f),
            Metal = GetMaterial("Powder Coated Dark Metal", new Color(0.08f, 0.09f, 0.09f), "dark_metal", 2f, 0.25f, 0.34f),
            Water = GetMaterial("Still Pond Water", new Color(0.15f, 0.37f, 0.42f, 0.58f), "water_soft", 5f, 0.0f, 0.08f, true),
            Reed = GetMaterial("Dry Reeds", new Color(0.62f, 0.51f, 0.30f), "reeds", 4f, 0.0f, 0.7f),
            FlowerWhite = GetMaterial("Small White Flowers", new Color(0.92f, 0.88f, 0.75f), "white_flowers", 3f, 0.0f, 0.5f),
            FlowerPurple = GetMaterial("Small Purple Flowers", new Color(0.45f, 0.33f, 0.66f), "purple_flowers", 3f, 0.0f, 0.5f),
            LampGlass = GetMaterial("Warm Lamp Glass", new Color(1.0f, 0.84f, 0.48f, 0.72f), "lamp_glass", 2f, 0.0f, 0.18f, true),
            Slot = GetMaterial("Transparent Replacement Volume", new Color(0.28f, 0.72f, 0.95f, 0.24f), "slot_volume", 2f, 0.0f, 0.35f, true),
        };
    }

    private static void ConfigureLightingAndAtmosphere()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.70f, 0.78f, 0.83f);
        RenderSettings.ambientEquatorColor = new Color(0.43f, 0.48f, 0.43f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.20f, 0.17f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.70f, 0.78f, 0.78f);
        RenderSettings.fogDensity = 0.0045f;
    }

    private static void CreateGroundMesh(Transform parent, Material grass)
    {
        const int resolution = 88;
        const float size = 78f;
        var vertices = new Vector3[(resolution + 1) * (resolution + 1)];
        var uvs = new Vector2[vertices.Length];
        var triangles = new int[resolution * resolution * 6];

        for (var z = 0; z <= resolution; z++)
        {
            for (var x = 0; x <= resolution; x++)
            {
                var px = -size * 0.5f + size * x / resolution;
                var pz = -size * 0.5f + size * z / resolution;
                var index = z * (resolution + 1) + x;
                vertices[index] = new Vector3(px, GroundHeight(px, pz), pz);
                uvs[index] = new Vector2(x / 7.5f, z / 7.5f);
            }
        }

        var t = 0;
        for (var z = 0; z < resolution; z++)
        {
            for (var x = 0; x < resolution; x++)
            {
                var i = z * (resolution + 1) + x;
                triangles[t++] = i;
                triangles[t++] = i + resolution + 1;
                triangles[t++] = i + 1;
                triangles[t++] = i + 1;
                triangles[t++] = i + resolution + 1;
                triangles[t++] = i + resolution + 2;
            }
        }

        var mesh = new Mesh
        {
            name = "Rolling park grass terrain mesh",
            indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
            vertices = vertices,
            uv = uvs,
            triangles = triangles,
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var ground = new GameObject("Rolling Grass Terrain");
        ground.transform.SetParent(parent);
        ground.AddComponent<MeshFilter>().sharedMesh = mesh;
        ground.AddComponent<MeshRenderer>().sharedMaterial = grass;
        ground.AddComponent<MeshCollider>().sharedMesh = mesh;
        ground.isStatic = true;
    }

    private static void CreatePond(Transform parent, ParkMaterials materials)
    {
        var center = new Vector3(-18.5f, 0f, -12.2f);
        CreateIrregularEllipse("Damp Earth Pond Bank", center, 8.8f, 5.8f, 0.022f, materials.Stone, parent, 32, 0.22f);
        CreateIrregularEllipse("Reflective Pond Surface", center + new Vector3(0f, 0.045f, 0f), 7.2f, 4.7f, 0f, materials.Water, parent, 40, 0.14f);

        var rng = new System.Random(Seed + 21);
        for (var i = 0; i < 46; i++)
        {
            var angle = i * Mathf.PI * 2f / 46f + Range(rng, -0.055f, 0.055f);
            var radiusX = Range(rng, 7.5f, 9.5f);
            var radiusZ = Range(rng, 4.8f, 6.2f);
            var position = center + new Vector3(Mathf.Cos(angle) * radiusX, 0f, Mathf.Sin(angle) * radiusZ);
            position.y = GroundHeight(position.x, position.z) + 0.13f;
            var rock = CreatePrimitive("Shore Stone", PrimitiveType.Sphere, position, new Vector3(Range(rng, 0.45f, 1.0f), Range(rng, 0.18f, 0.42f), Range(rng, 0.35f, 0.9f)), materials.Stone, parent);
            rock.transform.rotation = Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 360f), Range(rng, -8f, 8f));

            if (i % 3 == 0)
            {
                CreateReedCluster($"Reeds {i:00}", position + new Vector3(Range(rng, -0.45f, 0.45f), 0f, Range(rng, -0.45f, 0.45f)), materials.Reed, parent, rng);
            }
        }

        CreateWoodenFootbridge(center + new Vector3(0.6f, 0.16f, 0.15f), Quaternion.Euler(0f, -17f, 0f), materials, parent);
    }

    private static void CreatePathEdgeDetails(Transform parent, ParkMaterials materials, System.Random rng)
    {
        ScatterPebblesAlongPath("Main Path Pebbles", MainPath, 2.0f, 55, materials.Stone, parent, rng);
        ScatterPebblesAlongPath("Secondary Path Pebbles", SecondaryPath, 1.4f, 34, materials.Stone, parent, rng);
    }

    private static void CreatePathMesh(string name, IReadOnlyList<Vector3> points, float width, Material material, Transform parent, bool addShoulders)
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        var distance = 0f;

        for (var i = 0; i < points.Count; i++)
        {
            if (i > 0)
            {
                distance += Vector3.Distance(points[i], points[i - 1]);
            }

            var previous = i == 0 ? points[i] : points[i - 1];
            var next = i == points.Count - 1 ? points[i] : points[i + 1];
            var tangent = (next - previous).normalized;
            var normal = new Vector3(-tangent.z, 0f, tangent.x);
            var p = points[i];
            var y = GroundHeight(p.x, p.z) + 0.045f;
            vertices.Add(new Vector3(p.x, y, p.z) - normal * (width * 0.5f));
            vertices.Add(new Vector3(p.x, y, p.z) + normal * (width * 0.5f));
            uvs.Add(new Vector2(0f, distance * 0.22f));
            uvs.Add(new Vector2(1f, distance * 0.22f));

            if (i < points.Count - 1)
            {
                var start = i * 2;
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 1);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        var mesh = new Mesh
        {
            name = $"{name} mesh",
            vertices = vertices.ToArray(),
            uv = uvs.ToArray(),
            triangles = triangles.ToArray(),
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var pathObject = new GameObject(name);
        pathObject.transform.SetParent(parent);
        pathObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        pathObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        pathObject.isStatic = true;

        if (!addShoulders)
        {
            return;
        }

        for (var i = 0; i < points.Count; i++)
        {
            var previous = i == 0 ? points[i] : points[i - 1];
            var next = i == points.Count - 1 ? points[i] : points[i + 1];
            var tangent = (next - previous).normalized;
            var normal = new Vector3(-tangent.z, 0f, tangent.x);
            var p = points[i];
            CreatePathShoulderStone($"{name} left shoulder {i + 1}", p - normal * (width * 0.62f), material, parent);
            CreatePathShoulderStone($"{name} right shoulder {i + 1}", p + normal * (width * 0.62f), material, parent);
        }
    }

    private static void CreatePathShoulderStone(string name, Vector3 position, Material material, Transform parent)
    {
        position.y = GroundHeight(position.x, position.z) + 0.03f;
        var stone = CreatePrimitive(name, PrimitiveType.Cube, position, new Vector3(1.3f, 0.05f, 0.75f), material, parent);
        stone.transform.rotation = Quaternion.Euler(0f, Mathf.PerlinNoise(position.x, position.z) * 360f, 0f);
    }

    private static void ScatterPebblesAlongPath(string name, IReadOnlyList<Vector3> path, float sideOffset, int count, Material material, Transform parent, System.Random rng)
    {
        var group = CreateGroup(name, parent);
        for (var i = 0; i < count; i++)
        {
            var segment = rng.Next(0, path.Count - 1);
            var t = Range(rng, 0f, 1f);
            var a = path[segment];
            var b = path[segment + 1];
            var tangent = (b - a).normalized;
            var normal = new Vector3(-tangent.z, 0f, tangent.x);
            var side = rng.NextDouble() > 0.5 ? 1f : -1f;
            var position = Vector3.Lerp(a, b, t) + normal * side * Range(rng, sideOffset, sideOffset + 0.8f);
            position += new Vector3(Range(rng, -0.55f, 0.55f), 0f, Range(rng, -0.55f, 0.55f));
            position.y = GroundHeight(position.x, position.z) + 0.09f;

            var pebble = CreatePrimitive($"Pebble {i + 1:00}", PrimitiveType.Sphere, position, new Vector3(Range(rng, 0.22f, 0.55f), Range(rng, 0.10f, 0.23f), Range(rng, 0.18f, 0.48f)), material, group);
            pebble.transform.rotation = Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 360f), Range(rng, -8f, 8f));
        }
    }

    private static void CreateIrregularPlaza(string name, Vector3 center, float radiusX, float radiusZ, Material material, Transform parent)
    {
        CreateIrregularEllipse(name, center, radiusX, radiusZ, 0.045f, material, parent, 36, 0.12f);
    }

    private static void CreateIrregularEllipse(string name, Vector3 center, float radiusX, float radiusZ, float yOffset, Material material, Transform parent, int segments, float wobble)
    {
        var vertices = new Vector3[segments + 1];
        var uvs = new Vector2[segments + 1];
        var triangles = new int[segments * 3];
        vertices[0] = new Vector3(center.x, GroundHeight(center.x, center.z) + yOffset, center.z);
        uvs[0] = new Vector2(0.5f, 0.5f);

        for (var i = 0; i < segments; i++)
        {
            var angle = i * Mathf.PI * 2f / segments;
            var noise = 1f + (Mathf.PerlinNoise(center.x + i * 0.3f, center.z - i * 0.2f) - 0.5f) * wobble;
            var x = center.x + Mathf.Cos(angle) * radiusX * noise;
            var z = center.z + Mathf.Sin(angle) * radiusZ * noise;
            vertices[i + 1] = new Vector3(x, GroundHeight(x, z) + yOffset, z);
            uvs[i + 1] = new Vector2(Mathf.Cos(angle) * 0.5f + 0.5f, Mathf.Sin(angle) * 0.5f + 0.5f);

            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i == segments - 1 ? 1 : i + 2;
        }

        var mesh = new Mesh
        {
            name = $"{name} mesh",
            vertices = vertices,
            uv = uvs,
            triangles = triangles,
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        go.isStatic = true;
    }

    private static void CreateRealisticTreeLayout(Transform parent, ParkMaterials materials, System.Random rng)
    {
        var positions = new List<Vector3>();
        for (var i = 0; i < 42; i++)
        {
            Vector3 position;
            var attempts = 0;
            do
            {
                var angle = Range(rng, 0f, Mathf.PI * 2f);
                var radius = Range(rng, 18f, 38f);
                position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                attempts++;
            } while (attempts < 80 && (IsNearPath(position, 4f) || IsNearPond(position, 10f) || IsNearAny(position, positions, 3.4f)));

            positions.Add(position);
        }

        for (var i = 0; i < positions.Count; i++)
        {
            var position = positions[i];
            position.y = GroundHeight(position.x, position.z);
            if (i % 6 == 0)
            {
                CreateConiferTree($"Conifer Tree {i + 1:00}", position, Range(rng, 4.2f, 6.8f), materials, parent, rng);
            }
            else
            {
                CreateDeciduousTree($"Deciduous Tree {i + 1:00}", position, Range(rng, 3.4f, 5.6f), materials, parent, rng);
            }
        }
    }

    private static void CreateDeciduousTree(string name, Vector3 position, float height, ParkMaterials materials, Transform parent, System.Random rng)
    {
        var tree = CreateGroup(name, parent);
        tree.position = position;
        tree.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);

        var trunkRadius = height * Range(rng, 0.055f, 0.075f);
        CreateCylinder("Slightly Irregular Trunk", new Vector3(0f, height * 0.42f, 0f), trunkRadius, height * 0.84f, materials.Bark, tree);

        for (var i = 0; i < 5; i++)
        {
            var angle = i * Mathf.PI * 2f / 5f + Range(rng, -0.22f, 0.22f);
            var start = new Vector3(0f, height * Range(rng, 0.52f, 0.72f), 0f);
            var end = new Vector3(Mathf.Cos(angle) * Range(rng, 0.8f, 1.65f), height * Range(rng, 0.78f, 1.05f), Mathf.Sin(angle) * Range(rng, 0.8f, 1.65f));
            CreateCylinderBetween($"Branch {i + 1}", start, end, trunkRadius * Range(rng, 0.34f, 0.48f), materials.Bark, tree);
        }

        var leaves = rng.NextDouble() > 0.45 ? materials.Leaves : materials.LeavesDark;
        for (var i = 0; i < 7; i++)
        {
            var offset = new Vector3(Range(rng, -1.25f, 1.25f), height * Range(rng, 0.82f, 1.17f), Range(rng, -1.25f, 1.25f));
            var scale = new Vector3(Range(rng, 1.8f, 2.9f), Range(rng, 1.2f, 2.0f), Range(rng, 1.7f, 2.8f));
            CreatePrimitive($"Leaf Mass {i + 1}", PrimitiveType.Sphere, offset, scale, leaves, tree);
        }
    }

    private static void CreateConiferTree(string name, Vector3 position, float height, ParkMaterials materials, Transform parent, System.Random rng)
    {
        var tree = CreateGroup(name, parent);
        tree.position = position;
        tree.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);

        CreateCylinder("Narrow Trunk", new Vector3(0f, height * 0.38f, 0f), height * 0.045f, height * 0.76f, materials.Bark, tree);
        CreateCone("Lower Needle Crown", new Vector3(0f, height * 0.22f, 0f), height * 0.46f, height * 0.70f, materials.LeavesDark, tree);
        CreateCone("Middle Needle Crown", new Vector3(0f, height * 0.50f, 0f), height * 0.36f, height * 0.62f, materials.LeavesDark, tree);
        CreateCone("Top Needle Crown", new Vector3(0f, height * 0.76f, 0f), height * 0.24f, height * 0.48f, materials.LeavesDark, tree);
    }

    private static void CreateShrubsAndGroundCover(Transform parent, ParkMaterials materials, System.Random rng)
    {
        var shrubGroup = CreateGroup("Layered Shrub Beds", parent);
        var centers = new[]
        {
            new Vector3(-11f, 0f, 10f), new Vector3(14f, 0f, 11f),
            new Vector3(23f, 0f, -13f), new Vector3(-28f, 0f, 7f),
            new Vector3(4f, 0f, -22f), new Vector3(-10f, 0f, -26f),
        };

        for (var i = 0; i < centers.Length; i++)
        {
            CreateShrubBed($"Shrub Bed {i + 1}", centers[i], Range(rng, 3.2f, 5.4f), materials, shrubGroup, rng);
        }

        var grassGroup = CreateGroup("Tall Grass Tufts", parent);
        for (var i = 0; i < 120; i++)
        {
            var position = RandomGroundPosition(rng, 34f);
            if (IsNearPath(position, 2.1f) || IsNearPond(position, 7.8f))
            {
                continue;
            }

            CreateGrassTuft($"Grass Tuft {i + 1:000}", position, materials.Grass, grassGroup, rng);
        }

        var flowerGroup = CreateGroup("Small Wildflower Patches", parent);
        for (var i = 0; i < 12; i++)
        {
            var position = RandomGroundPosition(rng, 25f);
            if (IsNearPath(position, 1.6f))
            {
                CreateWildflowerPatch($"Wildflower Patch {i + 1}", position, materials, flowerGroup, rng);
            }
        }
    }

    private static void CreateShrubBed(string name, Vector3 center, float radius, ParkMaterials materials, Transform parent, System.Random rng)
    {
        var group = CreateGroup(name, parent);
        for (var i = 0; i < 18; i++)
        {
            var angle = Range(rng, 0f, Mathf.PI * 2f);
            var distance = Mathf.Sqrt(Range(rng, 0f, 1f)) * radius;
            var position = center + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
            position.y = GroundHeight(position.x, position.z) + Range(rng, 0.22f, 0.42f);
            var scale = new Vector3(Range(rng, 0.8f, 1.7f), Range(rng, 0.45f, 1.15f), Range(rng, 0.8f, 1.7f));
            CreatePrimitive($"Shrub Clump {i + 1:00}", PrimitiveType.Sphere, position, scale, materials.Shrub, group);
        }
    }

    private static void CreateGrassTuft(string name, Vector3 position, Material material, Transform parent, System.Random rng)
    {
        var group = CreateGroup(name, parent);
        group.position = new Vector3(position.x, GroundHeight(position.x, position.z), position.z);

        for (var i = 0; i < 5; i++)
        {
            var height = Range(rng, 0.35f, 0.9f);
            var blade = CreatePrimitive($"Blade {i + 1}", PrimitiveType.Cube, new Vector3(Range(rng, -0.12f, 0.12f), height * 0.5f, Range(rng, -0.12f, 0.12f)), new Vector3(0.025f, height, 0.012f), material, group);
            blade.transform.localRotation = Quaternion.Euler(Range(rng, -12f, 12f), Range(rng, 0f, 360f), Range(rng, -8f, 8f));
        }
    }

    private static void CreateWildflowerPatch(string name, Vector3 center, ParkMaterials materials, Transform parent, System.Random rng)
    {
        var group = CreateGroup(name, parent);
        for (var i = 0; i < 18; i++)
        {
            var position = center + new Vector3(Range(rng, -1.0f, 1.0f), 0f, Range(rng, -1.0f, 1.0f));
            position.y = GroundHeight(position.x, position.z) + 0.12f;
            var material = rng.NextDouble() > 0.5 ? materials.FlowerWhite : materials.FlowerPurple;
            CreatePrimitive($"Flower Head {i + 1:00}", PrimitiveType.Sphere, position, Vector3.one * Range(rng, 0.10f, 0.17f), material, group);
        }
    }

    private static void CreateFurnitureAndDetails(Transform parent, ParkMaterials materials, System.Random rng)
    {
        CreateBench("Weathered Bench - pond view", new Vector3(-10.2f, GroundHeight(-10.2f, -6.7f) + 0.45f, -6.7f), Quaternion.Euler(0f, -37f, 0f), materials, parent);
        CreateBench("Weathered Bench - plaza", new Vector3(4.0f, GroundHeight(4.0f, 12.0f) + 0.45f, 12.0f), Quaternion.Euler(0f, 170f, 0f), materials, parent);
        CreateBench("Weathered Bench - entry", new Vector3(-23.0f, GroundHeight(-23.0f, 14.3f) + 0.45f, 14.3f), Quaternion.Euler(0f, 112f, 0f), materials, parent);

        CreateParkSign("Park Map Sign", new Vector3(-30.5f, GroundHeight(-30.5f, 17.3f), 17.3f), Quaternion.Euler(0f, 116f, 0f), "RIVERSIDE PARK", materials, parent);
        CreateTrashBin("Trash Bin - main path", new Vector3(-4.4f, GroundHeight(-4.4f, 6.4f) + 0.45f, 6.4f), materials, parent);
        CreateTrashBin("Trash Bin - plaza", new Vector3(11.7f, GroundHeight(11.7f, 3.3f) + 0.45f, 3.3f), materials, parent);

        var detailGroup = CreateGroup("Fallen Leaves and Small Stones", parent);
        for (var i = 0; i < 80; i++)
        {
            var position = RandomGroundPosition(rng, 34f);
            if (!IsNearPath(position, 3.4f))
            {
                continue;
            }

            position.y = GroundHeight(position.x, position.z) + 0.055f;
            var leaf = CreatePrimitive($"Fallen Leaf {i + 1:000}", PrimitiveType.Cube, position, new Vector3(Range(rng, 0.10f, 0.22f), 0.01f, Range(rng, 0.05f, 0.12f)), materials.LeavesDark, detailGroup);
            leaf.transform.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
        }
    }

    private static void CreateBench(string name, Vector3 position, Quaternion rotation, ParkMaterials materials, Transform parent)
    {
        var group = CreateGroup(name, parent);
        group.position = position;
        group.rotation = rotation;

        for (var i = 0; i < 4; i++)
        {
            CreatePrimitive($"Seat Slat {i + 1}", PrimitiveType.Cube, new Vector3(0f, 0f, -0.36f + i * 0.24f), new Vector3(2.8f, 0.12f, 0.11f), materials.Wood, group);
        }

        for (var i = 0; i < 3; i++)
        {
            CreatePrimitive($"Back Slat {i + 1}", PrimitiveType.Cube, new Vector3(0f, 0.42f + i * 0.22f, 0.42f), new Vector3(2.8f, 0.11f, 0.10f), materials.Wood, group);
        }

        CreatePrimitive("Left Cast Iron Side", PrimitiveType.Cube, new Vector3(-1.26f, -0.28f, 0.05f), new Vector3(0.11f, 0.75f, 0.78f), materials.Metal, group);
        CreatePrimitive("Right Cast Iron Side", PrimitiveType.Cube, new Vector3(1.26f, -0.28f, 0.05f), new Vector3(0.11f, 0.75f, 0.78f), materials.Metal, group);
        CreateCylinderBetween("Front Crossbar", new Vector3(-1.25f, -0.24f, -0.36f), new Vector3(1.25f, -0.24f, -0.36f), 0.035f, materials.Metal, group);
        CreateCylinderBetween("Back Crossbar", new Vector3(-1.25f, -0.05f, 0.42f), new Vector3(1.25f, -0.05f, 0.42f), 0.035f, materials.Metal, group);
    }

    private static void CreateParkSign(string name, Vector3 position, Quaternion rotation, string label, ParkMaterials materials, Transform parent)
    {
        var group = CreateGroup(name, parent);
        group.position = position;
        group.rotation = rotation;
        CreatePrimitive("Left Timber Post", PrimitiveType.Cube, new Vector3(-1.2f, 1.05f, 0f), new Vector3(0.16f, 2.1f, 0.16f), materials.Wood, group);
        CreatePrimitive("Right Timber Post", PrimitiveType.Cube, new Vector3(1.2f, 1.05f, 0f), new Vector3(0.16f, 2.1f, 0.16f), materials.Wood, group);
        CreatePrimitive("Map Board", PrimitiveType.Cube, new Vector3(0f, 1.45f, -0.04f), new Vector3(2.9f, 1.35f, 0.10f), materials.Wood, group);

        var textObject = new GameObject("Readable Sign Text");
        textObject.transform.SetParent(group);
        textObject.transform.localPosition = new Vector3(0f, 1.68f, -0.13f);
        textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var text = textObject.AddComponent<TextMesh>();
        text.text = label;
        text.fontSize = 52;
        text.characterSize = 0.05f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color(0.97f, 0.93f, 0.82f);
    }

    private static void CreateTrashBin(string name, Vector3 position, ParkMaterials materials, Transform parent)
    {
        var group = CreateGroup(name, parent);
        group.position = position;
        CreateCylinder("Dark Metal Bin Body", Vector3.zero, 0.33f, 0.9f, materials.Metal, group);
        CreateCylinder("Bin Rim", new Vector3(0f, 0.49f, 0f), 0.39f, 0.09f, materials.Metal, group);
        CreatePrimitive("Small Recycling Label", PrimitiveType.Cube, new Vector3(0f, 0.12f, -0.34f), new Vector3(0.38f, 0.22f, 0.025f), materials.Slot, group);
    }

    private static void CreateWoodenFootbridge(Vector3 position, Quaternion rotation, ParkMaterials materials, Transform parent)
    {
        var group = CreateGroup("Low Wooden Footbridge", parent);
        group.position = position;
        group.rotation = rotation;

        for (var i = 0; i < 9; i++)
        {
            CreatePrimitive($"Bridge Deck Plank {i + 1}", PrimitiveType.Cube, new Vector3(-2.4f + i * 0.6f, 0.18f + Mathf.Sin(i / 8f * Mathf.PI) * 0.18f, 0f), new Vector3(0.48f, 0.12f, 2.2f), materials.Wood, group);
        }

        CreateCylinderBetween("Left Handrail", new Vector3(-2.9f, 0.95f, -1.05f), new Vector3(2.9f, 0.95f, -1.05f), 0.055f, materials.Wood, group);
        CreateCylinderBetween("Right Handrail", new Vector3(-2.9f, 0.95f, 1.05f), new Vector3(2.9f, 0.95f, 1.05f), 0.055f, materials.Wood, group);
        for (var i = 0; i < 5; i++)
        {
            var x = -2.4f + i * 1.2f;
            CreateCylinderBetween($"Left Rail Post {i + 1}", new Vector3(x, 0.22f, -1.05f), new Vector3(x, 0.95f, -1.05f), 0.045f, materials.Wood, group);
            CreateCylinderBetween($"Right Rail Post {i + 1}", new Vector3(x, 0.22f, 1.05f), new Vector3(x, 0.95f, 1.05f), 0.045f, materials.Wood, group);
        }
    }

    private static void CreateWarmLamps(Transform parent, ParkMaterials materials)
    {
        var positions = new[]
        {
            new Vector3(-24f, 0f, 13f), new Vector3(-8f, 0f, 7f),
            new Vector3(9f, 0f, 4f), new Vector3(25f, 0f, -7f),
            new Vector3(-1f, 0f, -12f), new Vector3(10f, 0f, 17f),
        };

        for (var i = 0; i < positions.Length; i++)
        {
            var position = positions[i];
            position.y = GroundHeight(position.x, position.z);
            CreateLamp($"Warm Path Lamp {i + 1}", position, materials, parent);
        }
    }

    private static void CreateLamp(string name, Vector3 position, ParkMaterials materials, Transform parent)
    {
        var group = CreateGroup(name, parent);
        group.position = position;
        CreateCylinder("Tapered Lamp Pole", new Vector3(0f, 1.45f, 0f), 0.055f, 2.9f, materials.Metal, group);
        CreatePrimitive("Lamp Cap", PrimitiveType.Cube, new Vector3(0f, 2.98f, 0f), new Vector3(0.55f, 0.08f, 0.55f), materials.Metal, group);
        CreatePrimitive("Lamp Glass Box", PrimitiveType.Cube, new Vector3(0f, 2.72f, 0f), new Vector3(0.42f, 0.42f, 0.42f), materials.LampGlass, group);

        var lightObject = new GameObject("Warm Light");
        lightObject.transform.SetParent(group);
        lightObject.transform.localPosition = new Vector3(0f, 2.72f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1.0f, 0.82f, 0.52f);
        light.range = 8.5f;
        light.intensity = 1.25f;
    }

    private static void CreateReplacementSlots(Transform parent, ParkMaterials materials)
    {
        CreateReplacementSlot("Replace With High Detail Playground", new Vector3(23f, 0f, 16f), new Vector3(7f, 3f, 5f), materials, parent);
        CreateReplacementSlot("Replace With Real Cafe Kiosk", new Vector3(-25f, 0f, -22f), new Vector3(5f, 3.2f, 4f), materials, parent);
        CreateReplacementSlot("Replace With Sculpture FBX", new Vector3(8f, 0f, 6f), new Vector3(2.4f, 3.5f, 2.4f), materials, parent);
        CreateReplacementSlot("Replace With Photoreal Tree Cluster", new Vector3(30f, 0f, 25f), new Vector3(7f, 6f, 7f), materials, parent);
    }

    private static void CreateReplacementSlot(string name, Vector3 position, Vector3 scale, ParkMaterials materials, Transform parent)
    {
        position.y = GroundHeight(position.x, position.z);
        var group = CreateGroup(name, parent);
        group.position = position;
        CreatePrimitive("Subtle Ground Pad", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(scale.x, 0.06f, scale.z), materials.Paving, group);
        CreatePrimitive("Transparent Volume - delete after placing final model", PrimitiveType.Cube, new Vector3(0f, scale.y * 0.5f, 0f), scale, materials.Slot, group);
    }

    private static void CreateCamerasAndLight(Transform parent)
    {
        var sunObject = new GameObject("Sun - late afternoon");
        sunObject.transform.SetParent(parent);
        sunObject.transform.rotation = Quaternion.Euler(43f, -38f, 0f);
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.89f, 0.72f);
        sun.intensity = 1.45f;
        sun.shadows = LightShadows.Soft;

        var cameraObject = new GameObject("Main Camera - human eye path view");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(-25f, GroundHeight(-25f, 13f) + 1.7f, 13f);
        cameraObject.transform.LookAt(new Vector3(-7f, GroundHeight(-7f, 6f) + 1.2f, 6f));
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 58f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 180f;

        var overview = new GameObject("Overview Camera - layout check");
        overview.transform.position = new Vector3(4f, 42f, 38f);
        overview.transform.LookAt(new Vector3(0f, 0f, 0f));
        var overviewCamera = overview.AddComponent<Camera>();
        overviewCamera.fieldOfView = 42f;
        overviewCamera.enabled = false;

        var probeObject = new GameObject("Reflection Probe - pond and plaza");
        probeObject.transform.SetParent(parent);
        probeObject.transform.position = new Vector3(-8f, 3.5f, -6f);
        var probe = probeObject.AddComponent<ReflectionProbe>();
        probe.size = new Vector3(45f, 12f, 45f);
        probe.mode = ReflectionProbeMode.Baked;
        probe.intensity = 0.45f;
    }

    private static void CreateSceneNotes(Transform parent)
    {
        var notes = new GameObject("Scene Notes - replace procedural placeholders with final assets");
        notes.transform.SetParent(parent);
        notes.transform.position = new Vector3(-31f, GroundHeight(-31f, -28f) + 1.4f, -28f);
        notes.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
        var text = notes.AddComponent<TextMesh>();
        text.text = "Realistic Park Scene\nUse Model Replacement Slots for final FBX/GLB assets.\nPlace XR Origin at the main path camera position for VR.";
        text.fontSize = 34;
        text.characterSize = 0.08f;
        text.color = new Color(0.95f, 0.92f, 0.82f);
        text.anchor = TextAnchor.MiddleLeft;
    }

    private static void CreateReedCluster(string name, Vector3 position, Material material, Transform parent, System.Random rng)
    {
        var group = CreateGroup(name, parent);
        group.position = new Vector3(position.x, GroundHeight(position.x, position.z), position.z);
        for (var i = 0; i < 7; i++)
        {
            var height = Range(rng, 0.75f, 1.45f);
            var reed = CreatePrimitive($"Reed {i + 1}", PrimitiveType.Cube, new Vector3(Range(rng, -0.16f, 0.16f), height * 0.5f, Range(rng, -0.16f, 0.16f)), new Vector3(0.025f, height, 0.025f), material, group);
            reed.transform.localRotation = Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 360f), Range(rng, -8f, 8f));
        }
    }

    private static GameObject CreateCone(string name, Vector3 basePosition, float radius, float height, Material material, Transform parent)
    {
        const int segments = 18;
        var vertices = new Vector3[segments + 2];
        var triangles = new List<int>();
        vertices[0] = Vector3.zero;
        for (var i = 0; i < segments; i++)
        {
            var angle = i * Mathf.PI * 2f / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }
        vertices[segments + 1] = new Vector3(0f, height, 0f);

        for (var i = 0; i < segments; i++)
        {
            var next = i == segments - 1 ? 1 : i + 2;
            triangles.Add(0);
            triangles.Add(next);
            triangles.Add(i + 1);
            triangles.Add(i + 1);
            triangles.Add(next);
            triangles.Add(segments + 1);
        }

        var mesh = new Mesh
        {
            name = $"{name} mesh",
            vertices = vertices,
            triangles = triangles.ToArray(),
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.localPosition = basePosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        go.isStatic = true;
        return go;
    }

    private static GameObject CreateCylinder(string name, Vector3 position, float radius, float height, Material material, Transform parent)
    {
        return CreatePrimitive(name, PrimitiveType.Cylinder, position, new Vector3(radius * 2f, height * 0.5f, radius * 2f), material, parent);
    }

    private static GameObject CreateCylinderBetween(string name, Vector3 start, Vector3 end, float radius, Material material, Transform parent)
    {
        var direction = end - start;
        var length = direction.magnitude;
        var cylinder = CreateCylinder(name, (start + end) * 0.5f, radius, length, material, parent);
        cylinder.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
        return cylinder;
    }

    private static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var gameObject = GameObject.CreatePrimitive(type);
        gameObject.name = name;
        gameObject.transform.SetParent(parent);
        gameObject.transform.localPosition = position;
        gameObject.transform.localScale = scale;
        gameObject.GetComponent<Renderer>().sharedMaterial = material;
        gameObject.isStatic = true;
        return gameObject;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent);
        group.localPosition = Vector3.zero;
        return group;
    }

    private static float GroundHeight(float x, float z)
    {
        var rolling = (Mathf.PerlinNoise(x * 0.035f + 13.1f, z * 0.035f - 4.2f) - 0.5f) * 0.55f;
        var detail = (Mathf.PerlinNoise(x * 0.11f - 2.8f, z * 0.11f + 8.7f) - 0.5f) * 0.16f;
        var pondDip = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, z), new Vector2(-18.5f, -12.2f)) / 9.5f) * -0.22f;
        return rolling + detail + pondDip;
    }

    private static Vector3 RandomGroundPosition(System.Random rng, float radius)
    {
        var angle = Range(rng, 0f, Mathf.PI * 2f);
        var distance = Mathf.Sqrt(Range(rng, 0f, 1f)) * radius;
        return new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
    }

    private static bool IsNearPath(Vector3 point, float distance)
    {
        return DistanceToPolyline(point, MainPath) < distance || DistanceToPolyline(point, SecondaryPath) < distance;
    }

    private static bool IsNearPond(Vector3 point, float distance)
    {
        return Vector2.Distance(new Vector2(point.x, point.z), new Vector2(-18.5f, -12.2f)) < distance;
    }

    private static bool IsNearAny(Vector3 point, IReadOnlyList<Vector3> points, float distance)
    {
        for (var i = 0; i < points.Count; i++)
        {
            if (Vector3.Distance(point, points[i]) < distance)
            {
                return true;
            }
        }

        return false;
    }

    private static float DistanceToPolyline(Vector3 point, IReadOnlyList<Vector3> path)
    {
        var best = float.MaxValue;
        for (var i = 0; i < path.Count - 1; i++)
        {
            var a = new Vector2(path[i].x, path[i].z);
            var b = new Vector2(path[i + 1].x, path[i + 1].z);
            var p = new Vector2(point.x, point.z);
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
        }

        return best;
    }

    private static float Range(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    private static Material GetMaterial(string name, Color color, string textureName, float textureScale, float metallic, float smoothness, bool transparent = false)
    {
        EnsureFolder(MaterialsFolder);
        var path = $"{MaterialsFolder}/{Sanitize(name)}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(FindShader());
            AssetDatabase.CreateAsset(material, path);
        }

        material.name = name;
        SetMaterialColor(material, color);
        SetMaterialFloat(material, "_Metallic", metallic);
        SetMaterialFloat(material, "_Smoothness", smoothness);
        SetMaterialFloat(material, "_Glossiness", smoothness);

        var texture = GetNoiseTexture(textureName, color);
        AssignTexture(material, texture, Vector2.one * textureScale);

        if (transparent)
        {
            ConfigureTransparent(material);
        }
        else
        {
            ConfigureOpaque(material);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D GetNoiseTexture(string name, Color baseColor)
    {
        EnsureFolder(TexturesFolder);
        var assetPath = $"{TexturesFolder}/{Sanitize(name)}.png";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (texture != null)
        {
            return texture;
        }

        const int size = 128;
        var generated = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var n1 = Mathf.PerlinNoise((x + Seed) * 0.055f, (y - Seed) * 0.055f);
                var n2 = Mathf.PerlinNoise((x - 19f) * 0.18f, (y + 31f) * 0.18f);
                var v = 0.72f + n1 * 0.34f + (n2 - 0.5f) * 0.20f;
                var pixel = new Color(
                    Mathf.Clamp01(baseColor.r * v),
                    Mathf.Clamp01(baseColor.g * v),
                    Mathf.Clamp01(baseColor.b * v),
                    baseColor.a);
                generated.SetPixel(x, y, pixel);
            }
        }
        generated.Apply();

        var absolutePath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(absolutePath, generated.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(generated);
        AssetDatabase.ImportAsset(assetPath);

        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static Shader FindShader()
    {
        return Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Standard")
            ?? Shader.Find("Unlit/Texture")
            ?? Shader.Find("Sprites/Default");
    }

    private static void AssignTexture(Material material, Texture2D texture, Vector2 scale)
    {
        if (texture == null)
        {
            return;
        }

        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", scale);
        }

        if (material.HasProperty("_MainTex"))
        {
            material.SetTexture("_MainTex", texture);
            material.SetTextureScale("_MainTex", scale);
        }
    }

    private static void SetMaterialColor(Material material, Color color)
    {
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
    }

    private static void SetMaterialFloat(Material material, string property, float value)
    {
        if (material.HasProperty(property))
        {
            material.SetFloat(property, value);
        }
    }

    private static void ConfigureTransparent(Material material)
    {
        material.SetOverrideTag("RenderType", "Transparent");
        SetMaterialFloat(material, "_Surface", 1f);
        SetMaterialFloat(material, "_Blend", 0f);
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = (int)RenderQueue.Transparent;
    }

    private static void ConfigureOpaque(Material material)
    {
        material.SetOverrideTag("RenderType", "Opaque");
        SetMaterialFloat(material, "_Surface", 0f);
        material.SetInt("_SrcBlend", (int)BlendMode.One);
        material.SetInt("_DstBlend", (int)BlendMode.Zero);
        material.SetInt("_ZWrite", 1);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = -1;
    }

    private static string Sanitize(string name)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '-');
        }

        return name.Replace(' ', '_');
    }

    private static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private sealed class ParkMaterials
    {
        public Material Grass;
        public Material GravelPath;
        public Material Paving;
        public Material Bark;
        public Material Leaves;
        public Material LeavesDark;
        public Material Shrub;
        public Material Stone;
        public Material Wood;
        public Material Metal;
        public Material Water;
        public Material Reed;
        public Material FlowerWhite;
        public Material FlowerPurple;
        public Material LampGlass;
        public Material Slot;
    }
}
