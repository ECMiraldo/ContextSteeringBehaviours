using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Steering Behaviours > Set Up Player.
/// Turns the "Desire" object into the player, gives it a sword and makes the main camera follow it.
/// Safe to run more than once; the scene changes can be undone and are not saved automatically.
/// </summary>
public static class PlayerSetup
{
    private const string PlayerName = "Desire";
    private const string PivotName = "SwordPivot";
    private const string ParentFolder = "Assets/SteeringBehaviours";
    private const string AnimationFolder = ParentFolder + "/Animations";
    private const string ClipPath = AnimationFolder + "/SwordSwing.anim";
    private const string ControllerPath = AnimationFolder + "/Sword.controller";
    private const string SquareSpritePath =
        "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";

    private const float RestAngle = 50f;

    [MenuItem("Tools/Steering Behaviours/Set Up Player", true)]
    private static bool CanSetUp() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/Steering Behaviours/Set Up Player")]
    public static void SetUp()
    {
        GameObject player = GameObject.Find(PlayerName);
        Camera cam = Camera.main;
        Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
        if (player == null || cam == null || square == null)
        {
            Debug.LogError($"Player setup stopped: '{PlayerName}' found: {player != null}, " +
                           $"main camera found: {cam != null}, square sprite found: {square != null}.");
            return;
        }

        AnimatorController controller = GetOrCreateController();

        Undo.SetCurrentGroupName("Set Up Player");
        int undoGroup = Undo.GetCurrentGroup();

        // Dynamic, so walls stop the player. The script owns its rotation.
        Rigidbody2D body = GetOrAdd<Rigidbody2D>(player);
        Undo.RecordObject(body, "Set Up Player");
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        GetOrAdd<PlayerController2D>(player);

        SwordAttack attack = GetOrAdd<SwordAttack>(player);
        Undo.RecordObject(attack, "Set Up Player");
        attack.swordAnimator = GetOrCreateSword(player.transform, square, controller);

        CameraFollow2D follow = GetOrAdd<CameraFollow2D>(cam.gameObject);
        Undo.RecordObject(follow, "Set Up Player");
        follow.target = player.transform;

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;
        Debug.Log("Player set up. Save the scene to keep it.", player);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        return go.TryGetComponent(out T existing) ? existing : Undo.AddComponent<T>(go);
    }

    // The pivot sits on the player's centre and is what the animation rotates.
    private static Animator GetOrCreateSword(Transform player, Sprite sprite, AnimatorController controller)
    {
        Transform existing = player.Find(PivotName);
        if (existing != null)
        {
            Animator current = GetOrAdd<Animator>(existing.gameObject);
            Undo.RecordObject(current, "Set Up Player");
            current.runtimeAnimatorController = controller;
            return current;
        }

        GameObject pivot = new GameObject(PivotName);
        pivot.transform.SetParent(player, false);
        pivot.transform.localRotation = Quaternion.Euler(0f, 0f, RestAngle);
        Animator animator = pivot.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        GameObject sword = new GameObject("Sword");
        sword.transform.SetParent(pivot.transform, false);
        sword.transform.localPosition = new Vector3(1.05f, 0f, 0f);
        sword.transform.localScale = new Vector3(1.1f, 0.18f, 1f);
        SpriteRenderer renderer = sword.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(0.75f, 0.8f, 0.9f);
        renderer.sortingOrder = 1;
        SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
        if (playerRenderer != null) renderer.sharedMaterial = playerRenderer.sharedMaterial;

        Undo.RegisterCreatedObjectUndo(pivot, "Set Up Player");
        return animator;
    }

    private static AnimatorController GetOrCreateController()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null) return controller;

        if (!AssetDatabase.IsValidFolder(AnimationFolder))
            AssetDatabase.CreateFolder(ParentFolder, "Animations");

        controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine states = controller.layers[0].stateMachine;
        AnimatorState idle = states.AddState("Idle");
        AnimatorState swing = states.AddState("Swing");
        swing.motion = GetOrCreateSwingClip();
        states.defaultState = idle;

        AnimatorStateTransition start = idle.AddTransition(swing);
        start.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        start.hasExitTime = false;
        start.duration = 0f;

        AnimatorStateTransition finish = swing.AddTransition(idle);
        finish.hasExitTime = true;
        finish.exitTime = 1f;
        finish.duration = 0f;

        AssetDatabase.SaveAssetIfDirty(controller);
        return controller;
    }

    private static AnimationClip GetOrCreateSwingClip()
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip != null) return clip;

        clip = new AnimationClip { frameRate = 60f };
        // Wind up, slash across the front of the player, return to rest.
        AnimationCurve angle = new AnimationCurve(
            new Keyframe(0f, RestAngle),
            new Keyframe(0.07f, 90f),
            new Keyframe(0.2f, -80f),
            new Keyframe(0.35f, RestAngle));
        SetRotationCurve(clip, "x", AnimationCurve.Constant(0f, 0.35f, 0f));
        SetRotationCurve(clip, "y", AnimationCurve.Constant(0f, 0.35f, 0f));
        SetRotationCurve(clip, "z", angle);
        AssetDatabase.CreateAsset(clip, ClipPath);
        return clip;
    }

    private static void SetRotationCurve(AnimationClip clip, string axis, AnimationCurve curve)
    {
        EditorCurveBinding binding =
            EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw." + axis);
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }
}
