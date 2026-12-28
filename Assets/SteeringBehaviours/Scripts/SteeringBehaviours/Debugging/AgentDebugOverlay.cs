using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Shows what every agent is thinking, in the Game view and in builds: its context map,
/// the direction it picked, and the name and weight of each of its behaviours above it.
/// </summary>
public class AgentDebugOverlay : MonoBehaviour
{
    [Header("Button")]
    [SerializeField] private Button toggleButton;
    [SerializeField] private TMP_Text toggleLabel;
    [SerializeField] private bool visibleOnStart;

    [Header("Gizmo")]
    [Tooltip("Needs a shader that uses vertex colours, such as Sprites/Default.")]
    [SerializeField] private Material lineMaterial;
    [SerializeField, Min(0.001f)] private float lineWidth = 0.05f;
    [SerializeField] private Color interestColor = new Color(0.25f, 0.6f, 1f);
    [SerializeField] private Color dangerColor = new Color(1f, 0.25f, 0.25f);
    [SerializeField] private Color directionColor = Color.yellow;

    [Header("Text")]
    [SerializeField, Min(0.1f)] private float fontSize = 3f;
    [Tooltip("Distance from the agent's centre to the bottom of the text.")]
    [SerializeField] private float textHeight = 2.1f;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color idleTextColor = new Color(1f, 1f, 1f, 0.5f);
    [SerializeField] private int sortingOrder = 100;

    private readonly List<TextMeshPro> labels = new();
    private readonly List<Vector3> vertices = new();
    private readonly List<Color> colors = new();
    private readonly List<int> triangles = new();
    private readonly StringBuilder text = new();

    private List<ActiveBehaviour> behaviours = new();
    private GameObject visuals;
    private Mesh mesh;

    public bool IsVisible => visuals != null && visuals.activeSelf;

    private void Awake()
    {
        mesh = new Mesh { name = "Agent Debug Lines", indexFormat = IndexFormat.UInt32 };
        mesh.MarkDynamic();

        // Left at the scene root so the line vertices can be written in world space.
        visuals = new GameObject("Agent Debug Visuals");
        visuals.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer lines = visuals.AddComponent<MeshRenderer>();
        lines.sharedMaterial = lineMaterial;
        lines.sortingOrder = sortingOrder;

        if (toggleButton != null) toggleButton.onClick.AddListener(Toggle);
        SetVisible(visibleOnStart);
    }

    private void OnDestroy()
    {
        if (toggleButton != null) toggleButton.onClick.RemoveListener(Toggle);
        Destroy(visuals);
        Destroy(mesh);
    }

    public void Toggle() => SetVisible(!IsVisible);

    public void SetVisible(bool visible)
    {
        visuals.SetActive(visible);
        if (toggleLabel != null) toggleLabel.text = visible ? "Hide agent info" : "Show agent info";
    }

    private void LateUpdate()
    {
        if (!IsVisible) return;

        vertices.Clear();
        colors.Clear();
        triangles.Clear();

        IReadOnlyList<UnitContext> units = UnitContext.Active;
        for (int i = 0; i < units.Count; i++)
        {
            AddGizmo(units[i].agent);
            UpdateLabel(GetLabel(i), units[i]);
        }
        for (int i = units.Count; i < labels.Count; i++)
            labels[i].gameObject.SetActive(false);

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
    }

    // Same picture as CSAgent2D.OnDrawGizmos.
    private void AddGizmo(CSAgent2D agent)
    {
        Vector3 center = agent.transform.position;
        foreach (ContextMap cm in agent.contextMap)
        {
            if (Mathf.Approximately(cm.value, 0f)) continue;
            Vector3 start = center + cm.direction;
            AddLine(start, start + cm.direction * Mathf.Abs(cm.value), cm.value > 0 ? interestColor : dangerColor);
        }

        if (agent.desiredDirection != Vector3.zero)
            AddLine(center, center + agent.desiredDirection, directionColor);
    }

    private void AddLine(Vector3 from, Vector3 to, Color color)
    {
        Vector3 side = Vector3.Cross(to - from, Vector3.forward).normalized * (lineWidth * 0.5f);
        int first = vertices.Count;
        vertices.Add(from - side);
        vertices.Add(from + side);
        vertices.Add(to + side);
        vertices.Add(to - side);
        for (int i = 0; i < 4; i++) colors.Add(color);

        triangles.Add(first);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
        triangles.Add(first);
        triangles.Add(first + 2);
        triangles.Add(first + 3);
    }

    private TextMeshPro GetLabel(int index)
    {
        while (labels.Count <= index)
        {
            GameObject go = new GameObject("Agent Label");
            go.transform.SetParent(visuals.transform, false);
            TextMeshPro label = go.AddComponent<TextMeshPro>();
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Bottom;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            label.rectTransform.sizeDelta = new Vector2(4f, 1f);
            label.sortingOrder = sortingOrder + 1;
            labels.Add(label);
        }

        labels[index].gameObject.SetActive(true);
        return labels[index];
    }

    private void UpdateLabel(TextMeshPro label, UnitContext unit)
    {
        behaviours = unit.agent.data.contextSolver.GetBehaviours(unit);

        text.Clear();
        foreach (ActiveBehaviour active in behaviours)
        {
            // An idle unit runs none of its behaviours.
            float weight = unit.IsAggroed ? active.weight : 0f;
            if (text.Length > 0) text.Append('\n');
            text.Append(active.behaviour.DisplayName).Append(' ')
                .Append(weight.ToString("0.00", CultureInfo.InvariantCulture));
        }

        label.SetText(text);
        label.color = unit.IsAggroed ? textColor : idleTextColor;
        label.transform.position = unit.transform.position + Vector3.up * textHeight;
    }
}
