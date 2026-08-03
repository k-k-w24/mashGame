using UnityEngine;
using System.Collections;

/// <summary>
/// 光るキノコ - プレイヤーが近づくと音楽を奏でる
/// </summary>
public class MushroomNote : MonoBehaviour
{
    [Header("Musical Note")]
    public int noteIndex = 0; // 0=ド, 1=レ, 2=ミ, 3=ファ, 4=ソ, 5=ラ, 6=シ, 7=ド(高)
    public Color glowColor = Color.green;
    public string noteName = "ド";

    [Header("Gameplay")]
    public float activationDistance = 3.5f;
    public float cooldown = 1.8f;

    [Header("Visual")]
    public float glowBaseIntensity = 1.2f;
    public float glowActiveIntensity = 4.0f;
    public float bobSpeed = 1.4f;
    public float bobAmount = 0.28f;
    public float rotateSpeed = 18f;

    // Note frequencies (C4 major scale)
    private static readonly float[] NoteFrequencies =
        { 261.63f, 293.66f, 329.63f, 349.23f, 392.00f, 440.00f, 493.88f, 523.25f };

    private AudioSource audioSource;
    private Renderer[] renderers;
    private Vector3 startPosition;
    private bool isOnCooldown = false;
    [HideInInspector] public bool isActive = false;
    private float pulseOffset;
    private ParticleSystem sporeParticles;
    private Transform playerTransform;

    void Start()
    {
        startPosition = transform.position;
        pulseOffset = noteIndex * 0.8f; // offset so each mushroom pulses at different phase

        // Setup audio
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f; // 3D sound
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 20f;
        float freq = NoteFrequencies[noteIndex % NoteFrequencies.Length];
        audioSource.clip = GenerateTone(freq, 2.0f);
        audioSource.volume = 0.75f;

        // Setup emission on all child renderers
        renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            r.material.color = glowColor;
            r.material.EnableKeyword("_EMISSION");
        }

        SetupSporeParticles();

        var playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;
    }

    /// <summary>踏んだ後に舞う胞子パーティクル（リアリティUP施策）</summary>
    void SetupSporeParticles()
    {
        var sporeObj = new GameObject("SporeParticles");
        sporeObj.transform.SetParent(transform, false);
        sporeObj.transform.localPosition = Vector3.up * 0.3f;

        sporeParticles = sporeObj.AddComponent<ParticleSystem>();
        var main = sporeParticles.main;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = 1.2f;
        main.startSpeed = 0.5f;
        main.startSize = 0.05f;
        main.startColor = glowColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = sporeParticles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

        var shape = sporeParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.3f;

        var renderer = sporeObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));

        sporeParticles.Stop();
    }

    /// <summary>踏んだ後に胞子を舞わせる</summary>
    void EmitSpores()
    {
        sporeParticles?.Play();
    }

    void Update()
    {
        // Bob animation
        float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed + pulseOffset) * bobAmount;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);

        // Gentle rotation
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f);

        // Glow pulse (more dramatic)
        float pulse = (Mathf.Sin(Time.time * 2.5f + pulseOffset) + 1f) * 0.5f;
        float intensity;
        if (isActive)
            intensity = glowActiveIntensity;
        else if (isOnCooldown)
            intensity = glowBaseIntensity * 0.25f; // クールダウン中は暗めにして「今は反応しない」ことを見た目で伝える
        else
            intensity = glowBaseIntensity * (0.5f + pulse * 0.5f);

        foreach (var r in renderers)
        {
            r.material.SetColor("_EmissionColor", glowColor * intensity);
        }

        // Check proximity to player
        if (!isOnCooldown)
        {
            if (playerTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            if (playerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, playerTransform.position);
                if (dist < activationDistance)
                {
                    StartCoroutine(PlayNote());
                }
            }
        }
    }

    /// <summary>Xキー(「攻撃」)による手動発動。近接自動発動と同じクールダウン/距離判定を使い、
    /// 発動できたかどうかを返す（PlayerController.cs から呼ばれる）。</summary>
    public bool TryManualActivate(Vector3 fromPosition)
    {
        if (isOnCooldown) return false;
        if (Vector3.Distance(transform.position, fromPosition) > activationDistance) return false;

        StartCoroutine(PlayNote());
        return true;
    }

    /// <summary>MelodyChallenge からお題ヒントとして光らせる（音は鳴らさない）</summary>
    public IEnumerator ShowHint()
    {
        isActive = true;
        yield return new WaitForSeconds(0.5f);
        isActive = false;
    }

    /// <summary>クリア時の虹色エフェクト（Momoデザイン）</summary>
    public IEnumerator PlayRainbow(float duration = 2.5f)
    {
        float elapsed = 0f;
        float hueOffset = noteIndex * (1f / 8f); // キノコごとに色相をずらす

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float hue = (Time.time * 0.8f + hueOffset) % 1f;
            Color rainbow = Color.HSVToRGB(hue, 1f, 1f);
            float intensity = 2.5f + Mathf.Sin(Time.time * 8f) * 1.5f;

            foreach (var r in renderers)
            {
                r.material.SetColor("_EmissionColor", rainbow * intensity);
            }
            yield return null;
        }

        // 元の色に戻す
        foreach (var r in renderers)
        {
            r.material.SetColor("_EmissionColor", glowColor * glowBaseIntensity);
        }
    }

    IEnumerator PlayNote()
    {
        isOnCooldown = true;
        isActive = true;

        audioSource.Play();

        // MelodyChallenge に通知
        MelodyChallenge.Instance?.OnMushroomActivated(noteIndex);

        // Scale bounce（リアリティUP: より弾む反応を強調）
        Vector3 orig = transform.localScale;
        float t = 0f;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            float s = 1f + Mathf.Sin(t / 0.15f * Mathf.PI) * 0.4f;
            transform.localScale = orig * s;
            yield return null;
        }
        transform.localScale = orig;

        EmitSpores();

        yield return new WaitForSeconds(0.8f);
        isActive = false;

        yield return new WaitForSeconds(cooldown - 0.8f);
        isOnCooldown = false;
    }

    /// <summary>サイン波で音符を生成（倍音付き）</summary>
    private AudioClip GenerateTone(float frequency, float duration)
    {
        int sampleRate = 44100;
        int numSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] data = new float[numSamples];

        for (int i = 0; i < numSamples; i++)
        {
            float t = (float)i / sampleRate;
            // ADSR-like envelope
            float attack = 0.02f;
            float release = 0.6f;
            float env;
            if (t < attack)
                env = t / attack;
            else if (t > duration - release)
                env = (duration - t) / release;
            else
                env = 1f;

            env = Mathf.Clamp01(env);
            // Fundamental + harmonics for bell-like tone
            data[i] = (
                Mathf.Sin(2 * Mathf.PI * frequency * t) * 0.6f +
                Mathf.Sin(2 * Mathf.PI * frequency * 2f * t) * 0.25f +
                Mathf.Sin(2 * Mathf.PI * frequency * 4f * t) * 0.1f +
                Mathf.Sin(2 * Mathf.PI * frequency * 0.5f * t) * 0.05f
            ) * env * 0.5f;
        }

        AudioClip clip = AudioClip.Create("Note_" + noteIndex, numSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
