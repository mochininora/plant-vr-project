using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class ParkSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ParkSpace.unity";
    private const string MaterialsFolder = "Assets/ParkSpace/Materials";

    [MenuItem("Park Space/Build Park Scene")]
    public static void BuildParkScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/ParkSpace");
        EnsureFolder(MaterialsFolder);

        var grass = GetMaterial("Grass Soft", new Color(0.26f, 0.55f, 0.25f));
        var path = GetMaterial("Warm Stone Path", new Color(0.62f, 0.56f, 0.46f));
        var plaza = GetMaterial("Light Plaza Stone", new Color(0.72f, 0.68f, 0.57f));
        var bark = GetMaterial("Tree Bark", new Color(0.34f, 0.19f, 0.09f));
        var leaf = GetMaterial("Tree Leaves", new Color(0.14f, 0.47f, 0.18f));
        var leafDark = GetMaterial("Deep Leaves", new Color(0.08f, 0.32f, 0.16f));
        var wood = GetMaterial("Bench Wood", new Color(0.50f, 0.28f, 0.12f));
        var metal = GetMaterial("Dark Metal", new Color(0.10f, 0.12f, 0.14f), false, 0.15f, 0.55f);
        var water = GetMaterial("Fountain Water", new Color(0.18f, 0.72f, 0.95f, 0.46f), true, 0.0f, 0.92f);
        var flowerPink = GetMaterial("Flower Pink", new Color(1.00f, 0.33f, 0.58f));
        var flowerYellow = GetMaterial("Flower Yellow", new Color(1.00f, 0.78f, 0.18f));
        var flowerBlue = GetMaterial("Flower Blue", new Color(0.28f, 0.48f, 1.00f));
        var sign = GetMaterial("Sign Painted Green", new Color(0.05f, 0.30f, 0.22f));
        var slot = GetMaterial("Model Slot Transparent", new Color(0.35f, 0.86f, 1.0f, 0.28f), true, 0.0f, 0.35f);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "ParkSpace";

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.70f, 0.78f, 0.82f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.62f, 0.74f, 0.76f);
        RenderSettings.fogDensity = 0.006f;

        var root = new GameObject("Park Space - editable environment").transform;
        var groundGroup = CreateGroup("Ground and Paths", root);
        var treeGroup = CreateGroup("Trees", root);
        var amenityGroup = CreateGroup("Benches Fountain and Signs", root);
        var lightGroup = CreateGroup("Lighting", root);
        var slotGroup = CreateGroup("Model Placement Slots", root);

        CreateCube("Grass Field", new Vector3(0f, -0.06f, 0f), new Vector3(64f, 0.08f, 64f), grass, groundGroup);
        CreateCube("North South Walkway", new Vector3(0f, 0f, 0f), new Vector3(4.2f, 0.06f, 58f), path, groundGroup);
        CreateCube("East West Walkway", new Vector3(0f, 0.01f, 0f), new Vector3(58f, 0.06f, 3.7f), path, groundGroup);
        CreateCylinder("Central Plaza", new Vector3(0f, 0.04f, 0f), 7.4f, 0.08f, plaza, groundGroup);
        CreatePathLoop(groundGroup, path);

        CreateFountain(amenityGroup, plaza, water, metal);
        CreateBenches(amenityGroup, wood, metal);
        CreateSign(amenityGroup, sign, wood);
        CreateFlowerBeds(amenityGroup, flowerPink, flowerYellow, flowerBlue, leafDark);
        CreateTrees(treeGroup, bark, leaf, leafDark);
        CreateLamps(lightGroup, metal);
        CreateModelSlots(slotGroup, slot, plaza);
        CreateVisitorStart(root, slot);
        CreateCameraAndSun(lightGroup);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        Selection.activeObject = sceneAsset;
        EditorGUIUtility.PingObject(sceneAsset);
        Debug.Log($"Park scene generated at {ScenePath}");
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent);
        group.localPosition = Vector3.zero;
        return group;
    }

    private static void CreatePathLoop(Transform parent, Material material)
    {
        const int count = 32;
        const float radiusX = 19f;
        const float radiusZ = 14f;

        for (var i = 0; i < count; i++)
        {
            var angle = i * Mathf.PI * 2f / count;
            var x = Mathf.Cos(angle) * radiusX;
            var z = Mathf.Sin(angle) * radiusZ;
            var tx = -Mathf.Sin(angle) * radiusX;
            var tz = Mathf.Cos(angle) * radiusZ;
            var yaw = Mathf.Atan2(tx, tz) * Mathf.Rad2Deg;
            var segment = CreateCube(
                $"Oval Path Segment {i + 1:00}",
                new Vector3(x, 0.015f, z),
                new Vector3(3.0f, 0.045f, 4.3f),
                material,
                parent);
            segment.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }

    private static void CreateFountain(Transform parent, Material stone, Material water, Material metal)
    {
        var group = CreateGroup("Central Fountain", parent);
        CreateCylinder("Fountain Outer Basin", new Vector3(0f, 0.26f, 0f), 3.35f, 0.42f, stone, group);
        CreateCylinder("Fountain Water Surface", new Vector3(0f, 0.52f, 0f), 2.78f, 0.05f, water, group);
        CreateCylinder("Fountain Center Column", new Vector3(0f, 1.05f, 0f), 0.38f, 1.0f, stone, group);
        CreateSphere("Fountain Water Crown", new Vector3(0f, 1.72f, 0f), 0.68f, water, group);
        CreateCylinder("Fountain Metal Spout", new Vector3(0f, 1.95f, 0f), 0.08f, 0.48f, metal, group);
    }

    private static void CreateBenches(Transform parent, Material wood, Material metal)
    {
        var locations = new[]
        {
            new Pose(new Vector3(-7.6f, 0.34f, 5.9f), Quaternion.Euler(0f, 42f, 0f)),
            new Pose(new Vector3(7.6f, 0.34f, 5.9f), Quaternion.Euler(0f, -42f, 0f)),
            new Pose(new Vector3(-7.6f, 0.34f, -5.9f), Quaternion.Euler(0f, 138f, 0f)),
            new Pose(new Vector3(7.6f, 0.34f, -5.9f), Quaternion.Euler(0f, -138f, 0f)),
            new Pose(new Vector3(-18.0f, 0.34f, 0f), Quaternion.Euler(0f, 90f, 0f)),
            new Pose(new Vector3(18.0f, 0.34f, 0f), Quaternion.Euler(0f, -90f, 0f)),
        };

        for (var i = 0; i < locations.Length; i++)
        {
            CreateBench($"Bench {i + 1}", locations[i], wood, metal, parent);
        }
    }

    private static void CreateBench(string name, Pose pose, Material wood, Material metal, Transform parent)
    {
        var group = CreateGroup(name, parent);
        group.position = pose.position;
        group.rotation = pose.rotation;

        CreateCube("Seat", new Vector3(0f, 0.05f, 0f), new Vector3(2.8f, 0.18f, 0.72f), wood, group);
        CreateCube("Back Rest", new Vector3(0f, 0.55f, 0.36f), new Vector3(2.8f, 0.18f, 0.18f), wood, group);
        CreateCube("Back Support Left", new Vector3(-1.0f, 0.34f, 0.32f), new Vector3(0.13f, 0.72f, 0.13f), metal, group);
        CreateCube("Back Support Right", new Vector3(1.0f, 0.34f, 0.32f), new Vector3(0.13f, 0.72f, 0.13f), metal, group);
        CreateCube("Left Leg Front", new Vector3(-1.05f, -0.32f, -0.22f), new Vector3(0.14f, 0.62f, 0.14f), metal, group);
        CreateCube("Right Leg Front", new Vector3(1.05f, -0.32f, -0.22f), new Vector3(0.14f, 0.62f, 0.14f), metal, group);
        CreateCube("Left Leg Back", new Vector3(-1.05f, -0.32f, 0.22f), new Vector3(0.14f, 0.62f, 0.14f), metal, group);
        CreateCube("Right Leg Back", new Vector3(1.05f, -0.32f, 0.22f), new Vector3(0.14f, 0.62f, 0.14f), metal, group);
    }

    private static void CreateSign(Transform parent, Material signMaterial, Material postMaterial)
    {
        var group = CreateGroup("Entrance Sign", parent);
        group.position = new Vector3(0f, 0f, 25.5f);

        CreateCube("Left Post", new Vector3(-1.45f, 1.0f, 0f), new Vector3(0.18f, 2.0f, 0.18f), postMaterial, group);
        CreateCube("Right Post", new Vector3(1.45f, 1.0f, 0f), new Vector3(0.18f, 2.0f, 0.18f), postMaterial, group);
        CreateCube("Painted Board", new Vector3(0f, 1.65f, -0.04f), new Vector3(3.4f, 1.1f, 0.16f), signMaterial, group);

        var textObject = new GameObject("Sign Text");
        textObject.transform.SetParent(group);
        textObject.transform.localPosition = new Vector3(0f, 1.66f, -0.14f);
        textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        textObject.transform.localScale = Vector3.one;

        var text = textObject.AddComponent<TextMesh>();
        text.text = "PARK SPACE";
        text.fontSize = 64;
        text.characterSize = 0.055f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = Color.white;
    }

    private static void CreateFlowerBeds(Transform parent, Material pink, Material yellow, Material blue, Material leaves)
    {
        var centers = new[]
        {
            new Vector3(-11.5f, 0.12f, 9.5f),
            new Vector3(11.5f, 0.12f, 9.5f),
            new Vector3(-11.5f, 0.12f, -9.5f),
            new Vector3(11.5f, 0.12f, -9.5f),
        };

        var flowerMaterials = new[] { pink, yellow, blue };
        for (var i = 0; i < centers.Length; i++)
        {
            var bed = CreateGroup($"Flower Bed {i + 1}", parent);
            CreateCylinder("Planting Bed", centers[i], 1.75f, 0.22f, leaves, bed);

            for (var j = 0; j < 18; j++)
            {
                var angle = j * Mathf.PI * 2f / 18f;
                var radius = 0.45f + (j % 3) * 0.34f;
                var position = centers[i] + new Vector3(Mathf.Cos(angle) * radius, 0.29f, Mathf.Sin(angle) * radius);
                CreateSphere($"Flower {j + 1:00}", position, 0.16f, flowerMaterials[(i + j) % flowerMaterials.Length], bed);
            }
        }
    }

    private static void CreateTrees(Transform parent, Material bark, Material leaf, Material leafDark)
    {
        var treePositions = new[]
        {
            new Vector3(-26f, 0f, 23f), new Vector3(-20f, 0f, 27f), new Vector3(-13f, 0f, 24f),
            new Vector3(13f, 0f, 24f), new Vector3(20f, 0f, 27f), new Vector3(26f, 0f, 23f),
            new Vector3(-27f, 0f, 13f), new Vector3(-25f, 0f, 4f), new Vector3(-26f, 0f, -8f),
            new Vector3(-23f, 0f, -19f), new Vector3(-15f, 0f, -25f), new Vector3(-5f, 0f, -27f),
            new Vector3(5f, 0f, -27f), new Vector3(15f, 0f, -25f), new Vector3(23f, 0f, -19f),
            new Vector3(26f, 0f, -8f), new Vector3(25f, 0f, 4f), new Vector3(27f, 0f, 13f),
            new Vector3(-18f, 0f, 14f), new Vector3(18f, 0f, 14f), new Vector3(-18f, 0f, -14f),
            new Vector3(18f, 0f, -14f),
        };

        for (var i = 0; i < treePositions.Length; i++)
        {
            var height = 2.7f + (i % 4) * 0.35f;
            var canopy = 2.1f + (i % 3) * 0.35f;
            var color = i % 2 == 0 ? leaf : leafDark;
            CreateTree($"Tree {i + 1:00}", treePositions[i], height, canopy, bark, color, parent);
        }
    }

    private static void CreateTree(string name, Vector3 position, float height, float canopySize, Material bark, Material leaf, Transform parent)
    {
        var group = CreateGroup(name, parent);
        group.position = position;

        CreateCylinder("Trunk", new Vector3(0f, height * 0.5f, 0f), 0.22f, height, bark, group);
        CreateSphere("Main Canopy", new Vector3(0f, height + canopySize * 0.34f, 0f), canopySize, leaf, group);
        CreateSphere("Left Canopy", new Vector3(-0.62f, height + canopySize * 0.1f, 0.16f), canopySize * 0.72f, leaf, group);
        CreateSphere("Right Canopy", new Vector3(0.66f, height + canopySize * 0.08f, -0.12f), canopySize * 0.68f, leaf, group);
    }

    private static void CreateLamps(Transform parent, Material metal)
    {
        var positions = new[]
        {
            new Vector3(-4.4f, 0f, 11.8f), new Vector3(4.4f, 0f, 11.8f),
            new Vector3(-4.4f, 0f, -11.8f), new Vector3(4.4f, 0f, -11.8f),
            new Vector3(-14.2f, 0f, 4.8f), new Vector3(14.2f, 0f, 4.8f),
            new Vector3(-14.2f, 0f, -4.8f), new Vector3(14.2f, 0f, -4.8f),
        };

        for (var i = 0; i < positions.Length; i++)
        {
            var group = CreateGroup($"Lamp {i + 1}", parent);
            group.position = positions[i];
            CreateCylinder("Pole", new Vector3(0f, 1.65f, 0f), 0.07f, 3.3f, metal, group);
            CreateSphere("Lamp Globe", new Vector3(0f, 3.42f, 0f), 0.42f, GetMaterial("Warm Lamp Glass", new Color(1.0f, 0.88f, 0.55f, 0.75f), true, 0.0f, 0.8f), group);

            var light = new GameObject("Warm Point Light").AddComponent<Light>();
            light.transform.SetParent(group);
            light.transform.localPosition = new Vector3(0f, 3.42f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.82f, 0.48f);
            light.intensity = 1.1f;
            light.range = 9.5f;
        }
    }

    private static void CreateModelSlots(Transform parent, Material slot, Material baseMaterial)
    {
        CreateModelSlot("Model Slot - Sculpture", new Vector3(0f, 0.12f, -17.5f), new Vector3(2.4f, 0.22f, 2.4f), parent, slot, baseMaterial);
        CreateModelSlot("Model Slot - Playground", new Vector3(-16f, 0.12f, 15f), new Vector3(5.2f, 0.22f, 4.2f), parent, slot, baseMaterial);
        CreateModelSlot("Model Slot - Cafe Kiosk", new Vector3(16f, 0.12f, 15f), new Vector3(4.4f, 0.22f, 3.6f), parent, slot, baseMaterial);
        CreateModelSlot("Model Slot - Art Object", new Vector3(16f, 0.12f, -15f), new Vector3(3.6f, 0.22f, 3.6f), parent, slot, baseMaterial);
    }

    private static void CreateModelSlot(string name, Vector3 position, Vector3 scale, Transform parent, Material slot, Material baseMaterial)
    {
        var group = CreateGroup(name, parent);
        group.position = position;
        CreateCube("Placement Base", Vector3.zero, scale, baseMaterial, group);
        CreateCube("Transparent Volume Guide", new Vector3(0f, 1.35f, 0f), new Vector3(scale.x, 2.5f, scale.z), slot, group);
    }

    private static void CreateVisitorStart(Transform parent, Material marker)
    {
        var group = CreateGroup("Visitor Start - place XR rig or camera here", parent);
        group.position = new Vector3(0f, 0.05f, 20.5f);
        CreateCylinder("Start Marker", Vector3.zero, 1.05f, 0.08f, marker, group);
        CreateCube("Forward Arrow", new Vector3(0f, 0.1f, -0.65f), new Vector3(0.45f, 0.08f, 1.2f), marker, group);
    }

    private static void CreateCameraAndSun(Transform parent)
    {
        var sunObject = new GameObject("Sun - soft afternoon light");
        sunObject.transform.SetParent(parent);
        sunObject.transform.rotation = Quaternion.Euler(48f, -34f, 0f);
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.92f, 0.78f);
        sun.intensity = 1.55f;

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 14f, 25f);
        cameraObject.transform.LookAt(new Vector3(0f, 1.3f, 0f));
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 50f;
        camera.nearClipPlane = 0.03f;
        camera.farClipPlane = 160f;
        camera.clearFlags = CameraClearFlags.Skybox;
    }

    private static GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var gameObject = CreatePrimitive(name, PrimitiveType.Cube, position, scale, material, parent);
        return gameObject;
    }

    private static GameObject CreateCylinder(string name, Vector3 position, float radius, float height, Material material, Transform parent)
    {
        return CreatePrimitive(name, PrimitiveType.Cylinder, position, new Vector3(radius * 2f, height * 0.5f, radius * 2f), material, parent);
    }

    private static GameObject CreateSphere(string name, Vector3 position, float diameter, Material material, Transform parent)
    {
        return CreatePrimitive(name, PrimitiveType.Sphere, position, Vector3.one * diameter, material, parent);
    }

    private static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var gameObject = GameObject.CreatePrimitive(type);
        gameObject.name = name;
        gameObject.transform.SetParent(parent);
        gameObject.transform.localPosition = position;
        gameObject.transform.localScale = scale;
        gameObject.isStatic = true;

        var renderer = gameObject.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        return gameObject;
    }

    private static Material GetMaterial(string name, Color color, bool transparent = false, float metallic = 0.0f, float smoothness = 0.35f)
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

    private static Shader FindShader()
    {
        return Shader.Find("Universal Render Pipeline/Lit")
            ?? Shader.Find("Standard")
            ?? Shader.Find("Unlit/Color")
            ?? Shader.Find("Sprites/Default");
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
}
