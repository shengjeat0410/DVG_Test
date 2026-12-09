using UnityEngine;
using UnityEngine.UI;

public sealed class ResultStringLights : MaskableGraphic
{
    [SerializeField, Range(4, 40)] private int strands = 18;
    [SerializeField, Min(10f)] private float drop = 78f;
    [SerializeField] private Color bulbColor = new Color(1f, 0.88f, 0.61f);
    [SerializeField] private Color wireColor = new Color(0.63f, 0.48f, 0.29f, 0.7f);

    private int seed;
    private float elapsed;

    protected override void OnEnable()
    {
        base.OnEnable();
        seed = System.Environment.TickCount & 0xffff;
    }

    private void Update()
    {
        elapsed = Time.unscaledTime;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        float spacing = bounds.width / strands;
        float scale = Mathf.Min(1f, spacing / 58f);
        if (scale <= 0f) return;

        float top = bounds.yMax - 6f * scale;


        for (int i = 0; i < strands; i++)
        {
            float x = bounds.xMin + spacing * (i + 0.5f);
            float edge = Mathf.Abs(2f * (i + 0.5f) / strands - 1f);
            if (edge < 0.55f) continue;
            float frame = Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.55f, 0.95f, edge));
            Quad(mesh, x - spacing * 0.5f, top, x + spacing * 0.5f, top + 1.5f * scale, wireColor);
            float length = drop * scale * frame * (0.58f + 0.42f * Mathf.Abs(Mathf.Sin(i * 2.19f)));
            Quad(mesh, x - scale * 0.65f, top - length, x + scale * 0.65f, top, wireColor);

            int bulbs = Mathf.Clamp(Mathf.RoundToInt(length / (21f * scale)), 1, 5);
            for (int j = 1; j <= bulbs; j++)
            {
                float key = seed * 0.021f + i * 7.61f + j * 2.39f;
                float noise = Mathf.PerlinNoise(key, elapsed * (1.1f + j * 0.26f));
                float brightness = Mathf.Lerp(0.32f, 1f, Mathf.InverseLerp(0.22f, 0.72f, noise));
                float y = top - length * j / bulbs;
                Glow(mesh, new Vector2(x, y), 8f * scale, bulbColor, brightness * 0.34f);
                Color core = Color.Lerp(bulbColor, Color.white, 0.55f);
                core.a *= brightness;
                Quad(mesh, x - 2f * scale, y - 3.5f * scale, x + 2f * scale, y + 3.5f * scale, core);
            }
        }
    }

    private static void Glow(VertexHelper mesh, Vector2 point, float radius, Color color, float alpha)
    {
        const int sides = 10;
        int first = mesh.currentVertCount;
        color.a *= alpha;
        mesh.AddVert(point, color, Vector2.zero);
        color.a = 0f;
        for (int i = 0; i < sides; i++)
        {
            float angle = i * (2f * Mathf.PI / sides);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            mesh.AddVert(point + offset, color, Vector2.zero);
        }
        for (int i = 0; i < sides; i++)
            mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % sides);
    }

    private static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color color)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector2(left, bottom), color, Vector2.zero);
        mesh.AddVert(new Vector2(left, top), color, Vector2.zero);
        mesh.AddVert(new Vector2(right, top), color, Vector2.zero);
        mesh.AddVert(new Vector2(right, bottom), color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
