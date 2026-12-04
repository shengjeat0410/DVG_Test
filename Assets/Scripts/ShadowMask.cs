using UnityEngine;

// Put on a camera that looks at the wall/curtain. Assign the torch (Spot Light).
// Wall material: Lit, ambient light = black, so lit area = bright, shadow = dark.
[RequireComponent(typeof(Camera))]
public class ShadowMask : MonoBehaviour
{
    public Light torch;                       // the Spot Light
    public int resolution = 256;
    [Range(0f, 1f)] public float shadowThreshold = 0.15f;

    Camera cam;
    RenderTexture rt;
    Texture2D tex;
    Color32[] pixels;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        rt = new RenderTexture(resolution, resolution, 16, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        Refresh();
    }

    // Call this after rotating an object or moving/tilting the torch.
    public void Refresh()
    {
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, resolution, resolution), 0, 0);
        tex.Apply(false);
        RenderTexture.active = prev;
        pixels = tex.GetPixels32();
    }

    // True if this world position is inside the torch beam AND in shadow.
    public bool IsShadow(Vector3 worldPos)
    {
        if (pixels == null) return false;

        // Must be inside the torch cone, otherwise it is just dark, not shadow.
        Vector3 dir = worldPos - torch.transform.position;
        if (Vector3.Angle(torch.transform.forward, dir) > torch.spotAngle * 0.5f) return false;
        if (dir.magnitude > torch.range) return false;

        Vector3 v = cam.WorldToViewportPoint(worldPos);
        if (v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) return false;

        int x = Mathf.Clamp((int)(v.x * resolution), 0, resolution - 1);
        int y = Mathf.Clamp((int)(v.y * resolution), 0, resolution - 1);
        Color32 c = pixels[y * resolution + x];
        float lum = (c.r + c.g + c.b) / (3f * 255f);
        return lum < shadowThreshold;
    }
}