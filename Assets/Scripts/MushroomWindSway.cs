using UnityEngine;

/// <summary>
/// キノコの茎（と傘）をリアルな風でゆらゆらさせる
/// MushroomNote の子Objectではなく、キノコのルート GameObject にアタッチ
/// MushroomNote のボブ（上下）と独立して動作する
/// </summary>
public class MushroomWindSway : MonoBehaviour
{
    [Header("Wind")]
    [Tooltip("風の強さ（揺れ幅）")]
    public float swayAmount = 3.5f;

    [Tooltip("風の速度（揺れの周期）")]
    public float swaySpeed = 0.8f;

    [Tooltip("風の向き（XZ成分のみ使用）")]
    public Vector2 windDirection = new Vector2(1f, 0.3f);

    [Tooltip("ランダムな揺れを加えるか（より自然な動きに）")]
    public bool addNoise = true;

    [Tooltip("ノイズの強さ")]
    [Range(0f, 1f)]
    public float noiseStrength = 0.3f;

    [Header("Gust")]
    [Tooltip("突風を有効にするか")]
    public bool enableGusts = true;

    [Tooltip("突風の最大追加倍率")]
    public float gustMaxMultiplier = 2.5f;

    [Tooltip("突風の発生間隔（秒）")]
    public float gustInterval = 4f;

    [Tooltip("突風の持続時間（秒）")]
    public float gustDuration = 0.8f;

    private Quaternion baseRotation;
    private float phaseOffset;
    private float noiseOffset;
    private float currentGustMultiplier = 1f;
    private float gustTimer = 0f;
    private bool gustActive = false;
    private float gustElapsed = 0f;
    private DecoMushroomAnim linkedAnim; // 同じGameObjectに付くDecoMushroomAnim（MushroomForestSpawner.SpawnDeco参照）

    void Start()
    {
        baseRotation = transform.localRotation;
        phaseOffset  = Random.Range(0f, Mathf.PI * 2f);
        noiseOffset  = Random.Range(0f, 1000f);
        gustTimer    = Random.Range(0f, gustInterval); // 発生タイミングをずらす
        linkedAnim   = GetComponent<DecoMushroomAnim>();
    }

    void Update()
    {
        // [パフォーマンス] ForestCullingManagerに遠距離と判定された個体は風揺れも止める
        if (linkedAnim != null && linkedAnim.IsCulled) return;

        UpdateGust();

        // 風方向の揺れ
        float t = Time.time * swaySpeed + phaseOffset;
        float swayX = Mathf.Sin(t) * swayAmount * windDirection.normalized.x;
        float swayZ = Mathf.Sin(t * 0.93f) * swayAmount * windDirection.normalized.y;

        // パーリン風ノイズで自然なゆらぎを加える
        if (addNoise)
        {
            float nx = Mathf.PerlinNoise(Time.time * 0.4f + noiseOffset, 0f) * 2f - 1f;
            float nz = Mathf.PerlinNoise(0f, Time.time * 0.4f + noiseOffset) * 2f - 1f;
            swayX += nx * swayAmount * noiseStrength;
            swayZ += nz * swayAmount * noiseStrength;
        }

        // 突風の倍率を適用
        swayX *= currentGustMultiplier;
        swayZ *= currentGustMultiplier;

        transform.localRotation = baseRotation * Quaternion.Euler(swayX, 0f, swayZ);
    }

    void UpdateGust()
    {
        if (!enableGusts) return;

        if (!gustActive)
        {
            gustTimer += Time.deltaTime;
            if (gustTimer >= gustInterval)
            {
                gustTimer = 0f;
                gustActive = true;
                gustElapsed = 0f;
            }
        }
        else
        {
            gustElapsed += Time.deltaTime;
            float t = gustElapsed / gustDuration;

            // 突風: 上がって（0→max）から下がる（max→1）
            float curve = Mathf.Sin(t * Mathf.PI); // 0→1→0
            currentGustMultiplier = 1f + curve * (gustMaxMultiplier - 1f);

            if (gustElapsed >= gustDuration)
            {
                gustActive = false;
                currentGustMultiplier = 1f;
            }
        }
    }
}
