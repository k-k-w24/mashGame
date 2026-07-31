using UnityEngine;
using System.Collections;

/// <summary>
/// プレイヤーの足音システム
/// 移動中に一定間隔でサイン波足音を生成し、地形タグによって音を変える
/// PlayerController と同じ GameObject にアタッチ
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FootstepSystem : MonoBehaviour
{
    [Header("Footstep Settings")]
    public float stepInterval = 0.45f;       // 足音の間隔（秒）
    public float stepVolume   = 0.4f;        // 足音の音量
    public float minMoveSpeed = 0.2f;        // この速度未満では足音を鳴らさない

    [Header("Run (gameplay-programmer連携・リアリティUP)")]
    [Tooltip("走行中に足音の間隔を短縮する倍率（0.6=4割速く刻む）")]
    [Range(0.3f, 1f)] public float runIntervalMultiplier = 0.62f;
    private bool isRunning = false;

    /// <summary>PlayerControllerのShift走り状態を受け取る</summary>
    public void SetRunning(bool running) => isRunning = running;

    [Header("Terrain Tags")]
    [Tooltip("地面タグごとの足音設定")]
    public TerrainSound[] terrainSounds = new TerrainSound[]
    {
        new TerrainSound { tag = "Grass",   frequency = 180f, duration = 0.12f, harmonics = 0.2f },
        new TerrainSound { tag = "Ground",  frequency = 120f, duration = 0.10f, harmonics = 0.1f },
        new TerrainSound { tag = "Stone",   frequency = 280f, duration = 0.08f, harmonics = 0.4f },
        new TerrainSound { tag = "Wood",    frequency = 200f, duration = 0.11f, harmonics = 0.3f },
        new TerrainSound { tag = "Untagged",frequency = 150f, duration = 0.10f, harmonics = 0.15f },
    };

    [System.Serializable]
    public class TerrainSound
    {
        public string tag = "Ground";
        public float frequency = 150f;
        public float duration  = 0.10f;
        [Range(0f, 1f)]
        public float harmonics = 0.2f;
    }

    private CharacterController cc;
    private AudioSource audioSource;
    private float stepTimer = 0f;
    private bool wasGrounded = true;
    private float fallSpeedTracked = 0f;

    // 着地音
    [Header("Landing Sound")]
    public float landingVolume = 0.5f;
    public float landingFrequency = 100f;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f; // 2Dサウンド（プレイヤー自身の音なので）
        audioSource.volume = stepVolume;
    }

    void Update()
    {
        if (cc == null) return;

        // 落下速度を追跡（着地音の強弱に使う）
        if (!cc.isGrounded)
            fallSpeedTracked = Mathf.Min(fallSpeedTracked, cc.velocity.y);

        // 着地検知
        if (!wasGrounded && cc.isGrounded)
        {
            PlayLandingSound(fallSpeedTracked);
            fallSpeedTracked = 0f;
        }
        wasGrounded = cc.isGrounded;

        // 移動中かつ地面にいるときだけ足音（走行中はテンポアップ）
        float speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;
        if (cc.isGrounded && speed > minMoveSpeed)
        {
            stepTimer += Time.deltaTime;
            float effectiveInterval = isRunning ? stepInterval * runIntervalMultiplier : stepInterval;
            if (stepTimer >= effectiveInterval)
            {
                stepTimer = 0f;
                PlayFootstep();
            }
        }
        else
        {
            // 止まったらタイマーをリセット（次の一歩をすぐ鳴らすため）
            stepTimer = stepInterval * 0.5f;
        }
    }

    void PlayFootstep()
    {
        var sound = GetTerrainSound();
        PlayTone(sound.frequency, sound.duration, sound.harmonics, stepVolume);
    }

    /// <summary>着地の衝撃(fallSpeed=着地直前の下向き速度、負の値)に応じて音量・音程を変える</summary>
    void PlayLandingSound(float fallSpeed)
    {
        const float referenceFallSpeed = 10f; // これくらいの落下速度で「強い着地」とみなす
        float intensity = Mathf.Clamp01(-fallSpeed / referenceFallSpeed);

        float vol  = landingVolume * Mathf.Lerp(0.5f, 1.3f, intensity);
        float freq = landingFrequency * Mathf.Lerp(1.3f, 0.7f, intensity); // 強い着地ほど低音
        PlayTone(freq, 0.15f, 0.3f, vol);
    }

    void PlayTone(float freq, float dur, float harmonicRatio, float vol)
    {
        int sampleRate = 22050; // 足音は低品質でOK（メモリ節約）
        int samples    = Mathf.RoundToInt(sampleRate * dur);
        float[] data   = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t   = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 20f); // 素早いディケイ

            // 基音 + ノイズ風の倍音
            float sample = Mathf.Sin(2 * Mathf.PI * freq * t) * (1f - harmonicRatio)
                         + Mathf.Sin(2 * Mathf.PI * freq * 2.7f * t) * harmonicRatio;

            data[i] = sample * env * 0.5f;
        }

        AudioClip clip = AudioClip.Create("Footstep", samples, 1, sampleRate, false);
        clip.SetData(data, 0);

        audioSource.volume = vol;
        audioSource.PlayOneShot(clip);
    }

    TerrainSound GetTerrainSound()
    {
        // 足元にレイキャストして地形タグを取得
        if (Physics.Raycast(transform.position + Vector3.up * 0.1f,
                            Vector3.down, out RaycastHit hit, 2.0f))
        {
            string groundTag = hit.collider.tag;
            foreach (var ts in terrainSounds)
            {
                if (ts.tag == groundTag) return ts;
            }
        }

        // デフォルト
        return terrainSounds.Length > 0 ? terrainSounds[0] : new TerrainSound();
    }
}
