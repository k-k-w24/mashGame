using UnityEngine;
using System.Collections;

/// <summary>
/// 装飾キノコのアニメーション＆サウンド
/// - 近づいたときだけ音が鳴る（タッチトリガー）
/// - frequency は MushroomForestSpawner が設定（クラスターは和音）
/// </summary>
public class DecoMushroomAnim : MonoBehaviour
{
    [Header("Sound")]
    public float frequency    = 261.63f; // スポウナーが上書きする
    public float triggerRadius = 3.5f;
    public float noteDuration  = 1.8f;
    public float cooldown      = 2.2f;

    private Vector3 startPos;
    private float phase, bobSpeed, bobAmount, rotSpeed, glowSpeed;
    private Renderer[] renderers;
    private Color[] baseEmission;

    private AudioSource audioSource;
    private Transform playerTransform;
    private bool onCooldown;
    private float cooldownTimer;

    void Start()
    {
        startPos  = transform.position;
        phase     = Random.Range(0f, Mathf.PI * 2f);
        bobSpeed  = Random.Range(0.6f, 1.6f);
        bobAmount = Random.Range(0.04f, 0.18f);
        rotSpeed  = Random.Range(-12f, 12f);
        glowSpeed = Random.Range(1.2f, 2.8f);

        renderers    = GetComponentsInChildren<Renderer>();
        baseEmission = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i].material.HasProperty("_EmissionColor"))
                baseEmission[i] = renderers[i].material.GetColor("_EmissionColor");

        // プレイヤーを一度だけ検索（毎フレームFindしない）
        var playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;

        // AudioSource セットアップ
        audioSource              = gameObject.AddComponent<AudioSource>();
        audioSource.clip         = GenerateTone(frequency, noteDuration);
        audioSource.loop         = false;
        audioSource.spatialBlend = 0.8f;
        audioSource.rolloffMode  = AudioRolloffMode.Linear;
        audioSource.minDistance  = 1f;
        audioSource.maxDistance  = 15f;
        audioSource.volume       = 0.7f;
    }

    void Update()
    {
        // ── ボブ ──
        float newY = startPos.y + Mathf.Sin(Time.time * bobSpeed + phase) * bobAmount;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        transform.Rotate(0f, rotSpeed * Time.deltaTime, 0f);

        // ── グローパルス ──
        float t    = (Mathf.Sin(Time.time * glowSpeed + phase) + 1f) * 0.5f;
        float mult = Mathf.Lerp(0.4f, 1.8f, t);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].material.SetColor("_EmissionColor", baseEmission[i] * mult);
        }

        // ── クールダウン ──
        if (onCooldown)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0f) onCooldown = false;
            return;
        }

        // ── プレイヤー接近チェック ──
        if (playerTransform == null) return;
        float dist = Vector3.Distance(transform.position, playerTransform.position);
        if (dist < triggerRadius)
        {
            StartCoroutine(PlayAndGlow());
            onCooldown    = true;
            cooldownTimer = cooldown;
        }
    }

    IEnumerator PlayAndGlow()
    {
        // 音を鳴らす
        if (audioSource != null && !audioSource.isPlaying)
            audioSource.Play();

        // グロー演出（一瞬強く光る）
        float elapsed = 0f;
        float burstDuration = 0.4f;
        while (elapsed < burstDuration)
        {
            elapsed += Time.deltaTime;
            float burstMult = Mathf.Lerp(4f, 1f, elapsed / burstDuration);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].material.SetColor("_EmissionColor", baseEmission[i] * burstMult);
            }
            yield return null;
        }
    }

    /// <summary>bell-like サイン波トーン生成</summary>
    private AudioClip GenerateTone(float freq, float duration)
    {
        int   sampleRate = 22050;
        int   numSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] data     = new float[numSamples];

        for (int i = 0; i < numSamples; i++)
        {
            float t       = (float)i / sampleRate;
            float release = duration * 0.55f;
            float env;
            if (t < 0.02f)
                env = t / 0.02f;
            else if (t > duration - release)
                env = (duration - t) / release;
            else
                env = 1f;
            env = Mathf.Clamp01(env);

            data[i] = (
                Mathf.Sin(2f * Mathf.PI * freq        * t) * 0.55f +
                Mathf.Sin(2f * Mathf.PI * freq * 2f   * t) * 0.25f +
                Mathf.Sin(2f * Mathf.PI * freq * 3f   * t) * 0.10f +
                Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.10f
            ) * env * 0.5f;
        }

        var clip = AudioClip.Create("DecoTone_" + freq.ToString("F0"),
                                    numSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
