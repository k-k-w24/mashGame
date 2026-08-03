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
    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    private float scanTimer;
    private float cachedClosestDist = float.MaxValue;
    private const float ScanInterval = 0.15f; // 毎フレームFindObjectsOfTypeするとGC/CPU負荷が大きいため間引く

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

        // [バグ修正] GetComponentInChildren<Renderer>()は最初の1パーツにしか光が反映されず、
        // 顔・体・ヘルメット等の他パーツが光らないムラになっていたため、全パーツを対象にする
        _renderers = GetComponentsInChildren<Renderer>();
        _propBlock = new MaterialPropertyBlock();
    }

    void Update()
    {
        // 近くのDecoMushroomAnimを検索（毎フレームではなく間引いてスキャンする）
        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f)
        {
            scanTimer = ScanInterval;
            float closestDist = float.MaxValue;
            var mushrooms = DecoMushroomAnim.ActiveInstances;
            for (int i = 0; i < mushrooms.Count; i++)
            {
                var m = mushrooms[i];
                if (m == null) continue;
                float d = Vector3.Distance(transform.position, m.transform.position);
                if (d < closestDist) closestDist = d;
            }
            cachedClosestDist = closestDist;
        }

        // 近さに応じてグロー強度を変化
        float proximity = 1f - Mathf.Clamp01(cachedClosestDist / glowRadius);
        float pulse     = (Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f) * proximity;

        if (_pointLight != null)
            _pointLight.intensity = pulse * 2.5f;

        if (_renderers == null) return;
        Color emission = glowColor * pulse * 1.5f;
        for (int i = 0; i < _renderers.Length; i++)
        {
            var r = _renderers[i];
            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.IsKeywordEnabled("_EMISSION")) continue;

            // MaterialPropertyBlock経由にすることで、renderer.materialによる暗黙のインスタンス複製を避ける
            r.GetPropertyBlock(_propBlock);
            _propBlock.SetColor(EmissionColor, emission);
            r.SetPropertyBlock(_propBlock);
        }
    }
}
