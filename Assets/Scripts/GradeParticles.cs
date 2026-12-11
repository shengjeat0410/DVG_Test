using UnityEngine;
using UnityEngine.UI;
using StarType = ResultSystem.StarType;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class GradeParticles : MaskableGraphic
{
    [SerializeField, Range(1, 24)] private int particleCount = 9;
    [SerializeField] private StarType starType = StarType.Gold;

    private void Update()
    {
        SetVerticesDirty();
    }

    public void SetStarType(StarType type)
    {
        starType = type;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float time = Time.unscaledTime;

        (Color baseColor, float speedMul, int countMul) = starType switch
        {
            StarType.Diamond => (new Color(0.7f, 0.9f, 1f, 1f), 1.4f, 14),
            StarType.Gold => (new Color(1f, 0.85f, 0.3f, 1f), 1f, 9),
            _ => (color, 1f, 0)
        };

        int count = particleCount * countMul / 9;
        if (count == 0) return;

        for (int i = 0; i < count; i++)
        {
            float phase = i * 2.399963f;
            float angle = phase + time * speedMul * (0.18f + 0.035f * (i % 4));
            Vector2 position = rect.center + new Vector2(
                Mathf.Cos(angle) * rect.width * 0.44f,
                Mathf.Sin(angle) * rect.height * 0.52f + Mathf.Sin(time * 1.5f * speedMul + phase) * 8f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 2.2f * speedMul + phase);
            float radius = Mathf.Lerp(2f, 6f, pulse) * (i % 3 == 0 ? 1f : 0.6f);
            Color tint = baseColor;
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
