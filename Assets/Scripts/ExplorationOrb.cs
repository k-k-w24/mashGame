using UnityEngine;
using System.Collections;

/// <summary>
/// 探索オーブ - 森の中に浮かぶ光の玉
/// プレイヤーが近づくと自動で回収され、EPが加算される
/// OrbSpawner によって森の各所に配置される
/// </summary>
public class ExplorationOrb : MonoBehaviour
{
    [Header("Orb Settings")]
    public float collectRadius = 2.0f;
    public float floatSpeed = 1.2f;
    public float floatHeight = 0.4f;
    public float rotateSpeed = 90f;
    public Color orbColor = new Color(1f, 0.9f, 0.3f); // golden yellow

    [Header("Visual")]
    public float glowIntensity = 2.0f;
    public float pulseSpeed = 2.5f;

    private Vector3 startPosition;
    private Renderer orbRenderer;
    private bool collected = false;
    private float phaseOffset;
    private Transform playerTransform;

    void Start()
    {
        startPosition = transform.position;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        orbRenderer = GetComponentInChildren<Renderer>();

        if (orbRenderer != null)
        {
            orbRenderer.material.color = orbColor;
            orbRenderer.material.EnableKeyword("_EMISSION");
        }

        // 少し遅らせて収集判定を始める（生成直後にプレイヤーが近くにいても拾えないように）
        StartCoroutine(BeginCollectionCheck());
    }

    void Update()
    {
        if (collected) return;

        // 浮遊アニメーション
        float y = startPosition.y + Mathf.Sin(Time.time * floatSpeed + phaseOffset) * floatHeight;
        transform.position = new Vector3(startPosition.x, y, startPosition.z);

        // 回転
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);

        // グロー pulse
        if (orbRenderer != null)
        {
            float pulse = (Mathf.Sin(Time.time * pulseSpeed + phaseOffset) + 1f) * 0.5f;
            float intensity = glowIntensity * (0.6f + pulse * 0.4f);
            orbRenderer.material.SetColor("_EmissionColor", orbColor * intensity);
        }
    }

    IEnumerator BeginCollectionCheck()
    {
        yield return new WaitForSeconds(0.5f);

        while (!collected)
        {
            // 毎回FindWithTagするのではなく、一度取得できたらキャッシュする
            if (playerTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            if (playerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, playerTransform.position);
                if (dist < collectRadius)
                {
                    StartCoroutine(Collect());
                }
            }
            yield return new WaitForSeconds(0.1f); // 100ms毎にチェック（パフォーマンス考慮）
        }
    }

    IEnumerator Collect()
    {
        collected = true;

        // PointSystem にEP通知
        PointSystem.Instance?.CollectOrb();

        // 収集エフェクト: 上に浮かびながらフェードアウト
        float duration = 0.5f;
        float elapsed = 0f;
        Vector3 initPos = transform.position;
        Vector3 targetPos = initPos + Vector3.up * 1.5f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            transform.position = Vector3.Lerp(initPos, targetPos, t);

            // スケールを縮める
            float scale = Mathf.Lerp(1f, 0f, t);
            transform.localScale = Vector3.one * scale;

            // 輝度を上げる
            if (orbRenderer != null)
            {
                float brightness = Mathf.Lerp(glowIntensity, glowIntensity * 5f, t);
                orbRenderer.material.SetColor("_EmissionColor", orbColor * brightness);
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    // Gizmos でデバッグ表示
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, collectRadius);
    }
}
