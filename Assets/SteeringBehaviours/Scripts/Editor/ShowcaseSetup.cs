using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Tools > Steering Behaviours > Set Up Showcase.
/// Gives the player and every agent health, creates the unit prefabs, and adds the agent info overlay,
/// the spawn buttons and the health readout. Also puts walls and units on their own layers.
/// Existing prefabs and settings are otherwise never overwritten.
/// Safe to run more than once; the scene changes can be undone and are not saved automatically.
/// </summary>
public static class ShowcaseSetup
{
    private const int PlayerHealth = 5;
    private const int WaterLayer = 4;
    private const int WallsLayer = 7;
    private const int EnemiesLayer = 9;
    public const string AgentPrefabPath = "Assets/SteeringBehaviours/Scripts/Agent.prefab";

    [MenuItem("Tools/Steering Behaviours/Set Up Showcase", true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/Steering Behaviours/Set Up Showcase")]
    public static void SetUp()
    {
        PlayerController2D player = Object.FindFirstObjectByType<PlayerController2D>();
        if (player == null)
        {
            Debug.LogError("Showcase setup stopped: no player in the open scene. Run 'Set Up Player' first.");
            return;
        }

        // The prefab goes first, so its instances in the scene inherit the component.
        SetUpAgentPrefab();

        Undo.SetCurrentGroupName("Set Up Showcase");
        int undoGroup = Undo.GetCurrentGroup();

        AddHealth(player.gameObject);
        foreach (UnitContext unit in Object.FindObjectsByType<UnitContext>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            AddHealth(unit.gameObject);
            MoveToLayer(unit.gameObject, WallsLayer, EnemiesLayer);
        }
        foreach (TilemapCollider2D walls in Object.FindObjectsByType<TilemapCollider2D>(FindObjectsSortMode.None))
            MoveToLayer(walls.gameObject, WaterLayer, WallsLayer);

        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null) eventSystem = CreateEventSystem();
        // The UI is mouse only. Otherwise Space would dash and also press the last clicked button.
        Undo.RecordObject(eventSystem, "Set Up Showcase");
        eventSystem.sendNavigationEvents = false;

        if (Object.FindFirstObjectByType<AgentDebugOverlay>() == null) CreateOverlay();
        if (Object.FindFirstObjectByType<UnitSpawner>() == null)
        {
            SetPlayerHealth(player);
            CreateSpawner(player);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Debug.Log("Showcase set up. Save the scene to keep it.");
    }

    private static void SetUpAgentPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AgentPrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning($"No agent prefab at {AgentPrefabPath}; only agents in the scene get health.");
            return;
        }
        bool hasHealth = prefab.TryGetComponent(out HealthComponent _);
        if (hasHealth && prefab.layer != WallsLayer) return;

        using var scope = new PrefabUtility.EditPrefabContentsScope(AgentPrefabPath);
        if (!hasHealth) scope.prefabContentsRoot.AddComponent<HealthComponent>();
        if (prefab.layer == WallsLayer) scope.prefabContentsRoot.layer = EnemiesLayer;
    }

    // Units used to share the Walls layer, so they couldn't tell each other from a wall.
    private static void MoveToLayer(GameObject go, int from, int to)
    {
        if (go.layer != from) return;
        Undo.RecordObject(go, "Set Up Showcase");
        go.layer = to;
        PrefabUtility.RecordPrefabInstancePropertyModifications(go);
    }

    private static void AddHealth(GameObject go)
    {
        if (!go.TryGetComponent(out HealthComponent _)) Undo.AddComponent<HealthComponent>(go);
    }

    // Units deal damage now, so the default of one hit is too harsh for the player.
    private static void SetPlayerHealth(PlayerController2D player)
    {
        SerializedObject health = new SerializedObject(player.GetComponent<HealthComponent>());
        health.FindProperty("maxHealth").intValue = PlayerHealth;
        health.ApplyModifiedProperties();
    }

    private static EventSystem CreateEventSystem()
    {
        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        Undo.RegisterCreatedObjectUndo(go, "Set Up Showcase");
        return go.GetComponent<EventSystem>();
    }

    private static GameObject CreateCanvas(string name)
    {
        GameObject root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.layer = LayerMask.NameToLayer("UI");
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return root;
    }

    // Buttons are stacked in the top left corner; row 0 is the top one.
    private static Button CreateButton(string name, string text, int row, Transform parent, out TextMeshProUGUI label)
    {
        RectTransform button = CreateUiObject(name, parent);
        button.anchorMin = button.anchorMax = button.pivot = new Vector2(0f, 1f);
        button.anchoredPosition = new Vector2(24f, -24f - row * 76f);
        button.sizeDelta = new Vector2(280f, 64f);
        Image background = button.gameObject.AddComponent<Image>();
        background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        background.type = Image.Type.Sliced;
        background.color = new Color(0.12f, 0.14f, 0.18f, 0.9f);
        Button toggle = button.gameObject.AddComponent<Button>();
        toggle.targetGraphic = background;
        toggle.navigation = new Navigation { mode = Navigation.Mode.None }; // WASD moves the player, not the UI

        RectTransform labelRect = CreateUiObject("Label", button);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.sizeDelta = Vector2.zero;
        label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = 28f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return toggle;
    }

    private static void CreateOverlay()
    {
        GameObject root = CreateCanvas("Agent Debug Overlay");
        Button toggle = CreateButton("Toggle Agent Info", "Show agent info", 0, root.transform, out TextMeshProUGUI label);

        AgentDebugOverlay overlay = root.AddComponent<AgentDebugOverlay>();
        SerializedObject serialized = new SerializedObject(overlay);
        serialized.FindProperty("toggleButton").objectReferenceValue = toggle;
        serialized.FindProperty("toggleLabel").objectReferenceValue = label;
        serialized.FindProperty("lineMaterial").objectReferenceValue =
            AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterCreatedObjectUndo(root, "Set Up Showcase");
    }

    private static void CreateSpawner(PlayerController2D player)
    {
        ShowcaseUnits.Unit[] units = ShowcaseUnits.GetOrCreate();
        GameObject root = CreateCanvas("Unit Spawner");

        UnitSpawner spawner = root.AddComponent<UnitSpawner>();
        SerializedObject serialized = new SerializedObject(spawner);
        serialized.FindProperty("player").objectReferenceValue = player.transform;
        SerializedProperty entries = serialized.FindProperty("entries");
        entries.arraySize = units.Length;
        for (int i = 0; i < units.Length; i++)
        {
            string name = units[i].name;
            SerializedProperty entry = entries.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("button").objectReferenceValue =
                CreateButton("Spawn " + name, "Spawn " + name.ToLowerInvariant(), i + 1, root.transform, out _);
            entry.FindPropertyRelative("prefab").objectReferenceValue = units[i].prefab;
            entry.FindPropertyRelative("points").intValue = units[i].points;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // Top right corner.
        RectTransform textRect = CreateUiObject("Health And Points", root.transform);
        textRect.anchorMin = textRect.anchorMax = textRect.pivot = Vector2.one;
        textRect.anchoredPosition = new Vector2(-24f, -24f);
        textRect.sizeDelta = new Vector2(480f, 64f);
        TextMeshProUGUI text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 36f;
        text.alignment = TextAlignmentOptions.MidlineRight;
        text.raycastTarget = false;

        PlayerHud hud = root.AddComponent<PlayerHud>();
        SerializedObject serializedHud = new SerializedObject(hud);
        serializedHud.FindProperty("text").objectReferenceValue = text;
        serializedHud.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<HealthComponent>();
        serializedHud.FindProperty("spawner").objectReferenceValue = spawner;
        serializedHud.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterCreatedObjectUndo(root, "Set Up Showcase");
    }

    private static RectTransform CreateUiObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
