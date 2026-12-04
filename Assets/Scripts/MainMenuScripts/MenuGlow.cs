using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MenuGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] TMP_Text label;
    [SerializeField] Image paw;          // optional
    [SerializeField] Image underline;    // optional
    [SerializeField] Color glowColor = new Color32(0xFF, 0xD0, 0x6A, 255);
    [SerializeField] float maxPower = 0.6f;
    [SerializeField] float maxOuter = 0.5f;
    [SerializeField] float speed = 8f;

    Material mat;
    bool hovered;
    float t;

    void Start()
    {
        mat = label.fontMaterial;
        mat.EnableKeyword("GLOW_ON");
        mat.SetColor("_GlowColor", glowColor);
        Apply(0f);
    }

    void Update()
    {
        bool selected = EventSystem.current != null &&
                        EventSystem.current.currentSelectedGameObject == gameObject;
        float target = (hovered || selected) ? 1f : 0f;
        t = Mathf.MoveTowards(t, target, speed * Time.unscaledDeltaTime);
        Apply(t);
    }

    void Apply(float k)
    {
        mat.SetFloat("_GlowPower", maxPower * k);
        mat.SetFloat("_GlowOuter", maxOuter * k);
        SetAlpha(paw, k);
        SetAlpha(underline, k);
    }

    static void SetAlpha(Image img, float a)
    {
        if (img == null) return;
        Color c = img.color;
        c.a = a;
        img.color = c;
    }

    public void OnPointerEnter(PointerEventData e) { hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = false; }
}