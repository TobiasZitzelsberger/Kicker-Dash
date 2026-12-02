using UnityEngine;

/// <summary>
/// Pulsing tint on all figures of a rod while its team has an ability armed, so the other side
/// can see it coming. Uses a MaterialPropertyBlock, the shared materials are not touched.
/// </summary>
[DisallowMultipleComponent]
public class RodGlow : MonoBehaviour
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Renderer[] renderers;
    private Color[] baseColors;
    private MaterialPropertyBlock block;
    private bool glowing;
    private Color glowColor;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        Renderer[] all = GetComponentsInChildren<Renderer>(true);
        int count = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (IsTintable(all[i]))
            {
                count++;
            }
        }
        renderers = new Renderer[count];
        baseColors = new Color[count];
        int index = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (!IsTintable(all[i]))
            {
                continue;
            }
            renderers[index] = all[i];
            baseColors[index] = all[i].sharedMaterial.color;
            index++;
        }
    }

    public void SetGlow(bool on, Color color)
    {
        glowColor = color;
        if (on == glowing)
        {
            return;
        }
        glowing = on;
        if (!on)
        {
            block.Clear();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(block);
                }
            }
        }
    }

    private void Update()
    {
        if (!glowing)
        {
            return;
        }
        float pulse = 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
            {
                continue;
            }
            Color tint = Color.Lerp(baseColors[i], glowColor, pulse);
            tint.a = baseColors[i].a; // keep (in)visible parts as they are
            block.SetColor(ColorId, tint);
            renderers[i].SetPropertyBlock(block);
        }
    }

    private void OnDisable()
    {
        SetGlow(false, glowColor);
    }

    private static bool IsTintable(Renderer renderer)
    {
        if (renderer == null || renderer is TrailRenderer || renderer is ParticleSystemRenderer)
        {
            return false;
        }
        if (renderer.gameObject.name.Contains("Invisible"))
        {
            return false;
        }
        Material material = renderer.sharedMaterial;
        return material != null && material.HasProperty(ColorId);
    }
}
