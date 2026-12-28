using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the spawnable units as variants of Agent.prefab, plus their settings and the arrow.
/// Anything that already exists is kept as it is, so the assets are safe to tweak.
/// </summary>
public static class ShowcaseUnits
{
    public struct Unit
    {
        public string name;
        public int points;
        public UnitContext prefab;
    }

    private const string Root = "Assets/SteeringBehaviours";
    private const string UnitFolder = Root + "/Units";
    private const string SettingsFolder = Root + "/AgentSettings";
    private const string TilesetPath = Root + "/0x72_16x16DungeonTileset.v5.png";
    private const string ArrowTexturePath = Root + "/Art/Arrow.png";

    public static Unit[] GetOrCreate()
    {
        if (!AssetDatabase.IsValidFolder(UnitFolder)) AssetDatabase.CreateFolder(Root, "Units");

        SteeringData seek = LoadData("data_seek");
        SteeringData skirmish = LoadData("data_skimish");
        SteeringData keepDistance = GetOrCreateData<KeepDistanceSolver>("keep_distance", skirmish);
        SteeringData flee = GetOrCreateData<FleeSolver>("flee", skirmish);
        Arrow arrow = GetOrCreateArrow();

        return new[]
        {
            GetOrCreateUnit("Chaser", 40, seek, 0, unit => unit.movementSpeed = 4f),
            GetOrCreateUnit("Skirmisher", 41, skirmish, 0, null),
            GetOrCreateUnit("Archer", 39, keepDistance, 0, unit =>
            {
                unit.movementSpeed = 4f;
                unit.attackRange = 8f;
                unit.arrowPrefab = arrow;
            }),
            // Worth a point: catch it if you can.
            GetOrCreateUnit("Runner", 48, flee, 1, unit => unit.attackDamage = 0),
        };
    }

    private static Unit GetOrCreateUnit(string name, int sprite, SteeringData data, int points, Action<UnitContext> tweak)
    {
        string path = $"{UnitFolder}/{name}.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ShowcaseSetup.AgentPrefabPath);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = name;
            instance.transform.position = Vector3.zero;
            instance.GetComponent<SpriteRenderer>().sprite = LoadTile(sprite);
            instance.GetComponent<Rigidbody2D>().freezeRotation = true;
            instance.GetComponent<CSAgent2D>().data = data;
            tweak?.Invoke(instance.GetComponent<UnitContext>());
            prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        return new Unit { name = name, points = points, prefab = prefab.GetComponent<UnitContext>() };
    }

    private static Arrow GetOrCreateArrow()
    {
        string path = UnitFolder + "/Arrow.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab.GetComponent<Arrow>();

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(ArrowTexturePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        GameObject instance = new GameObject("Arrow");
        SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArrowTexturePath);
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        renderer.sortingOrder = 1;
        // Dynamic, because a kinematic trigger is not guaranteed to notice static walls.
        Rigidbody2D body = instance.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D box = instance.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.8f, 0.15f);
        instance.AddComponent<Arrow>();
        prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
        UnityEngine.Object.DestroyImmediate(instance);
        return prefab.GetComponent<Arrow>();
    }

    // Same senses as the template, with its own solver.
    private static SteeringData GetOrCreateData<T>(string name, SteeringData template) where T : SteeringContextSolver
    {
        string path = $"{SettingsFolder}/data_{name}.asset";
        SteeringData data = AssetDatabase.LoadAssetAtPath<SteeringData>(path);
        if (data != null) return data;

        T solver = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(solver, $"{SettingsFolder}/solver_{name}.asset");

        data = UnityEngine.Object.Instantiate(template);
        SerializedObject serialized = new SerializedObject(data);
        serialized.FindProperty("<contextSolver>k__BackingField").objectReferenceValue = solver;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    private static SteeringData LoadData(string name)
    {
        string path = $"{SettingsFolder}/{name}.asset";
        SteeringData data = AssetDatabase.LoadAssetAtPath<SteeringData>(path);
        if (data == null) throw new FileNotFoundException("Steering data is missing.", path);
        return data;
    }

    private static Sprite LoadTile(int index)
    {
        string name = $"{Path.GetFileNameWithoutExtension(TilesetPath)}_{index}";
        return AssetDatabase.LoadAllAssetsAtPath(TilesetPath).OfType<Sprite>().First(sprite => sprite.name == name);
    }
}
