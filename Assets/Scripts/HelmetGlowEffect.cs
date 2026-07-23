using UnityEngine;

/// <summary>
/// ヘルメットがキノコに近づいたとき光るエフェクト
/// </summary>
public class HelmetGlowEffect : MonoBehaviour
{
    public Color glowColor  = new Color(0.8f, 0.6f, 1f);
    public float glowRadius = 4f;
    public float pulseSpeed = 3f;

    private Light _pointLight;
    private Renderer _renderer;
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    void Start()
    {
        // グロー用ポイントライト
        var lightObj = new GameObject("HelmetGlow");
        lightObj.transform.SetParent(transform);
        lightObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);

        _pointLight = lightObj.AddComponent<Light>();
        _pointLight.type      = LightType.Point;
        _pointLight.color     = glowColor;
        _pointLight.intensity = 0f;
        _pointLight.range     = 3f;

        // メッシュのRenderer
        _renderer = GetComponentInChildren<Renderer>();
    }

    void Update()
    {
        // 近くのDecoMushroomAnimを検索
        var mushrooms = FindObjectsOfType<DecoMushroomAnim>();
        float closestDist = float.MaxValue;
        foreach (var m in mushrooms)
        {
            float d = Vector3.Distance(transform.position, m.transform.position);
            if (d < closestDist) closestDist = d;
        }

        // 近さに応じてグロー強度を変化
        float proximity = 1f - Mathf.Clamp01(closestDist / glowRadius);
        float pulse     = (Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f) * proximity;

        if (_pointLight != null)
            _pointLight.intensity = pulse * 2.5f;

        if (_renderer != null && _renderer.material.IsKeywordEnabled("_EMISSION"))
        {
            _renderer.material.SetColor(EmissionColor, glowColor * pulse * 1.5f);
        }
    }
}
