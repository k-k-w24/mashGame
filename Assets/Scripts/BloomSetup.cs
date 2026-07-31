using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// URP Bloom & Post Processing の自動セットアップ
/// このスクリプトを空の GameObject にアタッチするだけで
/// Bloom・Color Grading・Vignette が有効になる
/// </summary>
public class BloomSetup : MonoBehaviour
{
    [Header("Bloom")]
    [Range(0f, 2f)] public float bloomIntensity   = 0.8f;
    [Range(0f, 1f)] public float bloomThreshold   = 0.7f;
    [Range(0f, 1f)] public float bloomScatter     = 0.7f;
    public Color bloomTint = new Color(1f, 0.85f, 1f); // 少しピンクがかった白

    [Header("Color Grading")]
    [Range(-1f, 1f)] public float saturation      = 0.15f;
    [Range(-1f, 1f)] public float contrast        = 0.1f;
    public Color colorFilter = new Color(1f, 0.97f, 0.95f); // 暖色フィルター

    [Header("Vignette（周辺減光）")]
    public bool enableVignette = true;
    [Range(0f, 1f)] public float vignetteIntensity = 0.25f;
    [Range(0f, 1f)] public float vignetteSmoothness = 0.5f;

    [Header("Ambient Occlusion")]
    public bool enableAO = true;
    [Range(0f, 2f)] public float aoIntensity = 0.5f;

    private Volume volume;
    private Bloom bloom;
    private ColorAdjustments colorAdjustments;
    private Vignette vignette;

    void Start()
    {
        SetupVolume();
        SetupCamera();
    }

    void SetupVolume()
    {
        // Global Volume を作成（すでにあれば再利用）
        var existing = FindObjectOfType<Volume>();
        if (existing != null && existing.isGlobal)
        {
            volume = existing;
        }
        else
        {
            var go = new GameObject("[PostProcessVolume]");
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            DontDestroyOnLoad(go); // シーン遷移でも維持
        }

        // VolumeProfile を新規作成
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.profile = profile;

        // ── Bloom ──────────────────────────────────
        bloom = profile.Add<Bloom>(true);
        bloom.active             = true;
        bloom.intensity.value    = bloomIntensity;
        bloom.threshold.value    = bloomThreshold;
        bloom.scatter.value      = bloomScatter;
        bloom.tint.value         = bloomTint;
        bloom.highQualityFiltering.value = true;

        // intensity / threshold のオーバーライドを有効化
        bloom.intensity.overrideState  = true;
        bloom.threshold.overrideState  = true;
        bloom.scatter.overrideState    = true;
        bloom.tint.overrideState       = true;
        bloom.highQualityFiltering.overrideState = true;

        // ── Color Adjustments ────────────────────
        colorAdjustments = profile.Add<ColorAdjustments>(true);
        colorAdjustments.active = true;
        colorAdjustments.saturation.value    = saturation * 100f;
        colorAdjustments.contrast.value      = contrast * 100f;
        colorAdjustments.colorFilter.value   = colorFilter;
        colorAdjustments.saturation.overrideState  = true;
        colorAdjustments.contrast.overrideState    = true;
        colorAdjustments.colorFilter.overrideState = true;

        // ── Vignette ────────────────────────────
        if (enableVignette)
        {
            vignette = profile.Add<Vignette>(true);
            vignette.active             = true;
            vignette.intensity.value    = vignetteIntensity;
            vignette.smoothness.value   = vignetteSmoothness;
            vignette.intensity.overrideState  = true;
            vignette.smoothness.overrideState = true;
        }

        Debug.Log("[BloomSetup] Post Processing Volume を作成しました ✨");
    }

    void SetupCamera()
    {
        // メインカメラの Post Processing を有効化
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[BloomSetup] Main Camera が見つかりません");
            return;
        }

        var urpData = cam.GetUniversalAdditionalCameraData();
        if (urpData != null)
        {
            urpData.renderPostProcessing = true;
            Debug.Log("[BloomSetup] Camera の Post Processing を有効化しました");
        }
        else
        {
            Debug.LogWarning("[BloomSetup] URP Camera Data が見つかりません。CameraにUniversal Additional Camera Dataコンポーネントがあるか確認してください。");
        }
    }

    // ── Inspector から値を変えたらリアルタイムに反映 ──────────
    void OnValidate()
    {
        if (!Application.isPlaying || bloom == null) return;
        ApplyValues();
    }

    void ApplyValues()
    {
        if (bloom != null)
        {
            bloom.intensity.value  = bloomIntensity;
            bloom.threshold.value  = bloomThreshold;
            bloom.scatter.value    = bloomScatter;
            bloom.tint.value       = bloomTint;
        }
        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.value  = saturation * 100f;
            colorAdjustments.contrast.value    = contrast * 100f;
            colorAdjustments.colorFilter.value = colorFilter;
        }
        if (vignette != null)
        {
            vignette.intensity.value   = vignetteIntensity;
            vignette.smoothness.value  = vignetteSmoothness;
        }
    }

    // ── ForestAwakening 連携: ステージが上がるほど Bloom を強調 ──
    public void SetAwakeningStage(int stage)
    {
        if (bloom == null) return;

        // ステージ 0=薄暗い → 3=満開 でBloomが強まる
        float[] intensities = { 0.4f, 0.7f, 1.0f, 1.5f };
        Color[]  tints      = {
            new Color(0.8f, 0.8f, 1.0f),   // 青白い（暗い森）
            new Color(0.9f, 0.85f, 1.0f),  // 薄紫（夜明け）
            new Color(1.0f, 0.85f, 0.8f),  // 暖色（夕焼け）
            new Color(1.0f, 0.95f, 0.85f), // 黄金色（満開）
        };

        int idx = Mathf.Clamp(stage, 0, intensities.Length - 1);
        bloom.intensity.value = intensities[idx];
        bloom.tint.value      = tints[idx];

        Debug.Log($"[BloomSetup] Stage {stage} — Bloom intensity: {intensities[idx]}");
    }
}
