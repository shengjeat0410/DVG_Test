using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class GradeParticles : MaskableGraphic
{
    [SerializeField, Range(1, 24)] private int particleCount = 9;

    private void Update()
    {
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float time = Time.unscaledTime;
        for (int i = 0; i < particleCount; i++)
        {
            float phase = i * 2.399963f;
            float angle = phase + time * (0.18f + 0.035f * (i % 4));
            Vector2 position = rect.center + new Vector2(
                Mathf.Cos(angle) * rect.width * 0.44f,
                Mathf.Sin(angle) * rect.height * 0.52f + Mathf.Sin(time * 1.5f + phase) * 8f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 2.2f + phase);
            float radius = Mathf.Lerp(2f, 6f, pulse) * (i % 3 == 0 ? 1f : 0.6f);
            Color tint = color;
            tint.a *= Mathf.Lerp(0.35f, 0.9f, pulse);
            int first = mesh.currentVertCount;
            mesh.AddVert(position + Vector2.up * radius * 1.5f, tint, Vector2.zero);
            mesh.AddVert(position + Vector2.right * radius, tint, Vector2.zero);
            mesh.AddVert(position + Vector2.down * radius * 1.5f, tint, Vector2.zero);
            mesh.AddVert(position + Vector2.left * radius, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
