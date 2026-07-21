using UnityEngine;
using UnityEngine.UI;

public enum StrokeDirection
{
    Horizontal,
    Vertical,
}

[RequireComponent(typeof(CanvasRenderer))]
public class MergeStroke : MaskableGraphic, ILayoutIgnorer
{
    /// <summary>
    /// Defaults raycastTarget to false since this is a non-interactive visual element.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    [SerializeField] private Texture texture;
    [SerializeField] private StrokeDirection direction = StrokeDirection.Horizontal;

    [SerializeField] private RectTransform inputTransform_A;
    [SerializeField] private RectTransform inputTransform_B;
    [SerializeField] private RectTransform outputTransform;

    [SerializeField] private float strokeThickness = 4f;

    private DrivenRectTransformTracker tracker;
    private bool populatingMesh;

    private Vector3 cachedPosition_A;
    private Vector3 cachedPosition_B;
    private Vector3 cachedPosition_O;

    [HideInInspector] public Vector3 MergePoint { get; private set; }

    public bool ignoreLayout => true;

    public override Texture mainTexture => texture ?? s_WhiteTexture;

    public Texture Texture
    {
        get => texture;
        set
        {
            texture = value;
            SetMaterialDirty();
        }
    }

    public StrokeDirection Direction
    {
        get => direction;
        set
        {
            direction = value;
            SetVerticesDirty();
        }
    }

    public RectTransform InputTransform_A
    {
        get => inputTransform_A;
        set
        {
            inputTransform_A = value;
            cachedPosition_A = default;
            SetVerticesDirty();
        }
    }

    public RectTransform InputTransform_B
    {
        get => inputTransform_B;
        set
        {
            inputTransform_B = value;
            cachedPosition_B = default;
            SetVerticesDirty();
        }
    }

    public RectTransform OutputTransform
    {
        get => outputTransform;
        set
        {
            outputTransform = value;
            cachedPosition_O = default;
            SetVerticesDirty();
        }
    }

    public float StrokeThickness
    {
        get => strokeThickness;
        set
        {
            strokeThickness = value;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Tracks input transform movements and passively updates the RectTransform to fit.
    /// </summary>
    protected virtual void LateUpdate()
    {
        if (outputTransform == null || (inputTransform_A == null && inputTransform_B == null))
            return;

        var posA = (inputTransform_A != null) ? inputTransform_A.position : cachedPosition_A;
        var posB = (inputTransform_B != null) ? inputTransform_B.position : cachedPosition_B;
        var posO = outputTransform.position;

        if ((posA == cachedPosition_A) && (posB == cachedPosition_B) && (posO == cachedPosition_O))
            return;

        cachedPosition_A = posA;
        cachedPosition_B = posB;
        cachedPosition_O = posO;

        UpdateRectTransform();
        SetVerticesDirty();
    }

    /// <summary>
    /// Suppresses re-entrant graphic rebuild registration when UpdateRectTransform runs inside OnPopulateMesh.
    /// </summary>
    protected override void OnRectTransformDimensionsChange()
    {
        if (!populatingMesh)
            base.OnRectTransformDimensionsChange();
    }

    /// <summary>
    /// Releases the driven RectTransform properties when disabled.
    /// </summary>
    protected override void OnDisable()
    {
        tracker.Clear();
        base.OnDisable();
    }

    /// <summary>
    /// Sizes and positions this RectTransform to enclose all three reference transforms.
    /// </summary>
    private void UpdateRectTransform()
    {
        var parentRT = transform.parent as RectTransform;
        if (parentRT == null)
            return;

        tracker.Clear();
        tracker.Add(this, rectTransform,
            DrivenTransformProperties.AnchoredPosition
            | DrivenTransformProperties.SizeDelta
            | DrivenTransformProperties.Anchors
            | DrivenTransformProperties.Pivot);

        var localO = (Vector2)parentRT.InverseTransformPoint(cachedPosition_O);
        var min = localO;
        var max = localO;

        if (inputTransform_A != null)
        {
            var localA = (Vector2)parentRT.InverseTransformPoint(cachedPosition_A);
            min = Vector2.Min(min, localA);
            max = Vector2.Max(max, localA);
        }

        if (inputTransform_B != null)
        {
            var localB = (Vector2)parentRT.InverseTransformPoint(cachedPosition_B);
            min = Vector2.Min(min, localB);
            max = Vector2.Max(max, localB);
        }

        var halfThickness = strokeThickness * 0.5f;
        var padding = Vector2.one * halfThickness;
        min -= padding;
        max += padding;

        var center = (min + max) * 0.5f;
        var size = max - min;

        rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = center - parentRT.rect.center;
        rectTransform.sizeDelta = size;
    }

    /// <summary>
    /// Generates right-angle connectors from each input through the merge point to the output.
    /// </summary>
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (outputTransform == null || (inputTransform_A == null && inputTransform_B == null))
            return;

        if (strokeThickness <= 0f)
            return;

        if (inputTransform_A != null)
            cachedPosition_A = inputTransform_A.position;
        if (inputTransform_B != null)
            cachedPosition_B = inputTransform_B.position;
        cachedPosition_O = outputTransform.position;

        populatingMesh = true;
        UpdateRectTransform();
        populatingMesh = false;

        var rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        var localO = (Vector2)transform.InverseTransformPoint(cachedPosition_O);
        var mergePoint = (direction == StrokeDirection.Horizontal)
            ? new Vector2(rect.center.x, localO.y)
            : new Vector2(localO.x, rect.center.y);

        MergePoint = transform.TransformPoint(mergePoint);

        if (inputTransform_A != null)
        {
            var localA = (Vector2)transform.InverseTransformPoint(cachedPosition_A);
            var cornerA = (direction == StrokeDirection.Horizontal)
                ? new Vector2(rect.center.x, localA.y)
                : new Vector2(localA.x, rect.center.y);

            AppendLineSegment(vh, rect, localA, cornerA);
            AppendLineSegment(vh, rect, cornerA, mergePoint);
            AppendJointSquare(vh, rect, cornerA);
        }

        if (inputTransform_B != null)
        {
            var localB = (Vector2)transform.InverseTransformPoint(cachedPosition_B);
            var cornerB = (direction == StrokeDirection.Horizontal)
                ? new Vector2(rect.center.x, localB.y)
                : new Vector2(localB.x, rect.center.y);

            AppendLineSegment(vh, rect, localB, cornerB);
            AppendLineSegment(vh, rect, cornerB, mergePoint);
            AppendJointSquare(vh, rect, cornerB);
        }

        AppendLineSegment(vh, rect, mergePoint, localO);
        AppendJointSquare(vh, rect, mergePoint);
    }

    /// <summary>
    /// Fills the gap at a right-angle junction with a thickness-sized square.
    /// </summary>
    private void AppendJointSquare(VertexHelper vh, Rect rect, Vector2 center)
    {
        var h = strokeThickness * 0.5f;

        var v0 = center + new Vector2(-h, h);
        var v1 = center + new Vector2(-h, -h);
        var v2 = center + new Vector2(h, h);
        var v3 = center + new Vector2(h, -h);

        var baseIndex = vh.currentVertCount;

        vh.AddVert(v0, color, NormalizedUV(rect, v0));
        vh.AddVert(v1, color, NormalizedUV(rect, v1));
        vh.AddVert(v2, color, NormalizedUV(rect, v2));
        vh.AddVert(v3, color, NormalizedUV(rect, v3));

        vh.AddTriangle(baseIndex, baseIndex + 2, baseIndex + 1);
        vh.AddTriangle(baseIndex + 1, baseIndex + 2, baseIndex + 3);
    }

    /// <summary>
    /// Appends a line segment as a quad with UVs mapped to normalized rect position.
    /// </summary>
    private void AppendLineSegment(VertexHelper vh, Rect rect, Vector2 from, Vector2 to)
    {
        var delta = to - from;
        if (delta.sqrMagnitude < 0.001f)
            return;

        var segmentDirection = delta.normalized;
        var perpendicular = new Vector2(-segmentDirection.y, segmentDirection.x) * strokeThickness * 0.5f;

        var v0 = from + perpendicular;
        var v1 = from - perpendicular;
        var v2 = to + perpendicular;
        var v3 = to - perpendicular;

        var baseIndex = vh.currentVertCount;

        vh.AddVert(v0, color, NormalizedUV(rect, v0));
        vh.AddVert(v1, color, NormalizedUV(rect, v1));
        vh.AddVert(v2, color, NormalizedUV(rect, v2));
        vh.AddVert(v3, color, NormalizedUV(rect, v3));

        vh.AddTriangle(baseIndex, baseIndex + 2, baseIndex + 1);
        vh.AddTriangle(baseIndex + 1, baseIndex + 2, baseIndex + 3);
    }

    /// <summary>
    /// Converts a local position to normalized [0,1] UV within the rect.
    /// </summary>
    private static Vector2 NormalizedUV(Rect rect, Vector2 position)
    {
        return new Vector2(
            (rect.width > 0f) ? (position.x - rect.xMin) / rect.width : 0f,
            (rect.height > 0f) ? (position.y - rect.yMin) / rect.height : 0f
        );
    }

#if UNITY_EDITOR
    /// <summary>
    /// Rebuilds the mesh when Inspector values change.
    /// </summary>
    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif
}
