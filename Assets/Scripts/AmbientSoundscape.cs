using UnityEngine;
using System.Collections;

/// <summary>
/// 環境音サウンドスケープ - 森の雰囲気を作る手続き的サウンド
/// Takのオーディオデザイン: 「音楽ゲームなら音の世界観が命。
///                           メロディを奏でる前から音の世界に没入させたい」
/// 全て AudioClip.Create で手続き的に生成するので外部ファイル不要
/// </summary>
public class AmbientSoundscape : MonoBehaviour
{
    [Header("Volumes")]
    [Range(0f, 1f)] public float windVolume    = 0.12f;
    [Range(0f, 1f)] public float cricketVolume = 0.08f;
    [Range(0f, 1f)] public float toneVolume    = 0.04f;

    [Header("Wind Modulation")]
    public float windSwooshInterval = 6f;  // 何秒おきに風がそよぐか

    private AudioSource windSrc;
    private AudioSource cricketSrc;
    private AudioSource toneSrc;
    private float nextWind;
    private float swooshBoost = 1f; // windSwooshIntervalで周期的に膨らむ突風感（以前は宣言だけで未使用だった）

    // -------------------------------------------------------------------
    void Start()
    {
        windSrc    = CreateLoopSource("Wind",    GenerateWind(),    windVolume);
        cricketSrc = CreateLoopSource("Cricket", GenerateCricket(), cricketVolume);
        toneSrc    = CreateLoopSource("Drone",   GenerateDrone(),   toneVolume);

        nextWind = Time.time + windSwooshInterval;
    }

    void Update()
    {
        // 風のそよぎ：周期的にボリュームを揺らす
        float breathe = 0.5f + 0.5f * Mathf.Sin(Time.time * 0.3f);
        windSrc.volume = windVolume * (0.6f + breathe * 0.4f) * swooshBoost;

        // 夜の虫の声：ゆっくりフェード
        float cricket = 0.5f + 0.5f * Mathf.Sin(Time.time * 0.07f + 1.2f);
        cricketSrc.volume = cricketVolume * (0.5f + cricket * 0.5f);

        // windSwooshInterval おきに一瞬だけ強い突風を吹かせる（単調なループを崩す）
        if (Time.time >= nextWind)
        {
            nextWind = Time.time + windSwooshInterval + Random.Range(-1.5f, 1.5f);
            StartCoroutine(WindSwoosh());
        }
    }

    IEnumerator WindSwoosh()
    {
        float duration = 1.6f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float phase = elapsed / duration;
            swooshBoost = 1f + Mathf.Sin(phase * Mathf.PI) * 0.8f; // 山なりに一瞬膨らむ
            yield return null;
        }
        swooshBoost = 1f;
    }

    // -------------------------------------------------------------------
    AudioSource CreateLoopSource(string name, AudioClip clip, float volume)
    {
        var obj = new GameObject("Ambient_" + name);
        obj.transform.SetParent(transform);
        var src = obj.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.loop = true;
        src.spatialBlend = 0f; // 2D (global ambient)
        src.playOnAwake = false;
        src.Play();
        return src;
    }

    // -------------------------------------------------------------------
    // 風のノイズ（ローパスフィルタ的なブラウンノイズ）
    AudioClip GenerateWind()
    {
        int sr = 22050;
        int len = sr * 8; // 8秒ループ
        float[] data = new float[len];
        float prev = 0f;
        System.Random rng = new System.Random(42);

        for (int i = 0; i < len; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            prev = prev * 0.98f + white * 0.02f; // ローパス
            data[i] = prev * 0.8f;
        }

        // フェードイン・アウトでループが滑らか
        int fade = sr / 4;
        for (int i = 0; i < fade; i++)
        {
            float t = (float)i / fade;
            data[i] *= t;
            data[len - 1 - i] *= t;
        }

        var clip = AudioClip.Create("Wind", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    // -------------------------------------------------------------------
    // 虫の声（高周波バンドパスノイズ）
    AudioClip GenerateCricket()
    {
        int sr = 22050;
        int len = sr * 6; // 6秒ループ
        float[] data = new float[len];
        System.Random rng = new System.Random(7);

        float chirpFreq = 4200f;
        float modFreq   = 18f;   // チリチリのリズム

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float mod = (Mathf.Sin(2 * Mathf.PI * modFreq * t) > 0.3f) ? 1f : 0f;
            float carrier = Mathf.Sin(2 * Mathf.PI * chirpFreq * t);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            data[i] = (carrier * 0.5f + noise * 0.5f) * mod * 0.3f;
        }

        // フェード
        int fade = sr / 4;
        for (int i = 0; i < fade; i++)
        {
            float tt = (float)i / fade;
            data[i] *= tt;
            data[len - 1 - i] *= tt;
        }

        var clip = AudioClip.Create("Cricket", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    // -------------------------------------------------------------------
    // 神秘的なドローン音（魔法の森感）
    AudioClip GenerateDrone()
    {
        int sr = 22050;
        int len = sr * 12;
        float[] data = new float[len];

        // ド(C2) の低いドローン
        float baseFreq = 65.41f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float env = 0.5f + 0.5f * Mathf.Sin(t * 0.2f); // ゆっくりサスティン
            data[i] = (
                Mathf.Sin(2 * Mathf.PI * baseFreq * t) * 0.5f +
                Mathf.Sin(2 * Mathf.PI * baseFreq * 2f * t) * 0.3f +
                Mathf.Sin(2 * Mathf.PI * baseFreq * 3f * t) * 0.1f +
                Mathf.Sin(2 * Mathf.PI * baseFreq * 1.5f * t) * 0.1f
            ) * env * 0.2f;
        }

        int fade = sr;
        for (int i = 0; i < fade; i++)
        {
            float tt = (float)i / fade;
            data[i] *= tt;
            data[len - 1 - i] *= tt;
        }

        var clip = AudioClip.Create("Drone", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
