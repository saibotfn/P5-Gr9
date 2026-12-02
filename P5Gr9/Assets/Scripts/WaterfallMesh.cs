using System.Collections.Generic;
using UnityEngine;

// Builds a waterfall strip: flows flat along +Z, goes over the edge at the object's origin,
// then falls down in a curve. Change the numbers in the Inspector and the mesh updates live.
// Place the object at the cliff edge with the blue (Z) arrow pointing out from the cliff.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WaterfallMesh : MonoBehaviour
{
    [Header("Shape (meters)")]
    [Tooltip("How far the water flows flat before it goes over the edge")]
    public float lipLength = 1f;
    [Tooltip("How far down the water falls")]
    public float dropHeight = 8f;
    [Tooltip("How far out from the cliff the water is at the bottom")]
    public float outwardDrift = 1.5f;
    public float topWidth = 2f;
    public float bottomWidth = 3f;
    [Tooltip("Pushes the middle of the water outwards so it isn't completely flat")]
    public float bulge = 0.15f;

    [Header("Detail")]
    [Range(4, 100)] public int lengthSegments = 30;
    [Range(1, 16)] public int widthSegments = 4;

    Mesh mesh;
    bool dirty = true;

    void OnEnable() { dirty = true; }
    void OnValidate() { dirty = true; }

    void Update()
    {
        if (!dirty) return;
        dirty = false;
        Build();
    }

    void OnDestroy()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }

    void Build()
    {
        if (mesh == null)
        {
            mesh = new Mesh { name = "Waterfall (generated)" };
            mesh.hideFlags = HideFlags.DontSave;
        }
        GetComponent<MeshFilter>().sharedMesh = mesh;

        float lip = Mathf.Max(0f, lipLength);
        float drop = Mathf.Max(0.1f, dropHeight);

        // 1. Dense centre line: flat lip, then a curve like a thrown stream (z grows, y falls faster and faster)
        var pts = new List<Vector3>();
        const int lipSteps = 20, fallSteps = 180;
        for (int i = 0; i < lipSteps; i++)
            pts.Add(new Vector3(0f, 0f, -lip + lip * i / lipSteps));
        for (int i = 0; i <= fallSteps; i++)
        {
            float a = (float)i / fallSteps;
            pts.Add(new Vector3(0f, -drop * a * a, outwardDrift * a));
        }

        // 2. Distance along the line, so the segments end up evenly spaced
        var cum = new float[pts.Count];
        for (int i = 1; i < pts.Count; i++)
            cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
        float total = cum[cum.Length - 1];

        int cols = widthSegments + 1, rows = lengthSegments + 1;
        var verts = new List<Vector3>(rows * cols);
        var uvMask = new List<Vector2>(rows * cols);
        var uvFlow = new List<Vector2>(rows * cols);
        var tris = new List<int>(lengthSegments * widthSegments * 6);

        int seg = 0;
        for (int r = 0; r < rows; r++)
        {
            float s = total * r / lengthSegments;
            while (seg < pts.Count - 2 && cum[seg + 1] < s) seg++;

            float segLen = cum[seg + 1] - cum[seg];
            float f = segLen > 0f ? (s - cum[seg]) / segLen : 0f;
            Vector3 p = Vector3.Lerp(pts[seg], pts[seg + 1], f);
            Vector3 tangent = (pts[seg + 1] - pts[seg]).normalized;
            Vector3 outward = Vector3.Cross(tangent, Vector3.right); // up on the lip, away from cliff in the fall

            float fallT = Mathf.Clamp01((s - lip) / Mathf.Max(0.001f, total - lip));
            float width = Mathf.Lerp(topWidth, bottomWidth, fallT);

            for (int c = 0; c < cols; c++)
            {
                float u = (float)c / widthSegments;
                float x = (u - 0.5f) * width;
                float b = bulge * (1f - Mathf.Pow(2f * u - 1f, 2f));

                verts.Add(p + Vector3.right * x + outward * b);
                uvMask.Add(new Vector2(u, s / total));                 // 0-1, used for foam edges and fade
                // measured in "waterfall widths", so the pattern looks the same at any size
                uvFlow.Add(new Vector2(u - 0.5f, s / Mathf.Max(0.01f, topWidth)));
            }
        }

        for (int r = 0; r < lengthSegments; r++)
        {
            for (int c = 0; c < widthSegments; c++)
            {
                int i = r * cols + c;
                tris.Add(i); tris.Add(i + cols); tris.Add(i + 1);
                tris.Add(i + 1); tris.Add(i + cols); tris.Add(i + cols + 1);
            }
        }

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvMask);
        mesh.SetUVs(1, uvFlow);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
