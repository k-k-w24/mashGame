using UnityEngine;
using System.Collections;

/// <summary>
/// 森の覚醒システム
/// メロディクリア・石碑解読・レベルアップで森が段階的に「目覚めて」いく
///
/// Stage 0 (初期):   薄暗い森、霧が濃い、静寂
/// Stage 1 (目覚め): 少し明るくなる、霧が薄れる、蛍が出現
/// Stage 2 (開花):   明るく温かい光、花が咲く、キノコが輝く
/// Stage 3 (満開):   昼の美しい森、すべてが輝く
/// </summary>
public class ForestAwakening : MonoBehaviour
{
    public static ForestAwakening Instance { get; private set; }

    [Header("Awakening Stages")]
    [Tooltip("各ステージに必要なメロディクリア数")]
    public int[] clearsPerStage = { 0, 3, 8, 15 };

    [Header("Ambient Light per Stage")]
    public Color[] ambientColors = {
        new Color(0.02f, 0.02f, 0.06f),
        new Color(0.05f, 0.08f, 0.12f),
        new Color(0.15f, 0.18f, 0.22f),
        new Color(0.30f, 0.32f, 0.35f),
    };

    [Header("Fog Settings per Stage")]
    public float[] fogDensity  = { 0.06f, 0.04f, 0.02f, 0.005f };
    public Color[] fogColors = {
        new Color(0.02f, 0.02f, 0.05f),
        new Color(0.08f, 0.10f, 0.15f),
        new Color(0.18f, 0.22f, 0.30f),
        new Color(0.55f, 0.65f, 0.75f),
    };

    [Header("Directional Light")]
    public Light sunLight;
    public float[] sunIntensity = { 0.1f, 0.3f, 0.7f, 1.2f };
    public Color[] sunColors = {
        new Color(0.1f, 0.1f, 0.2f),
        new Color(0.4f, 0.3f, 0.5f),
        new Color(0.9f, 0.6f, 0.3f),
        new Color(1.0f, 0.95f, 0.85f),
    };

    [Header("Firefly Particle Systems")]
    public ParticleSystem[] fireflyParticles;

    [Header("Stage Objects (花・草など)")]
    public GameObject[] stageObjects;

    [Header("Mushroom Glow per Stage")]
    public float[] mushroomGlowMultiplier = { 0.5f, 0.8f, 1.2f, 2.0f };

    [Header("Transition")]
    public float transitionDuration = 5f;

    [Header("連携コンポーネント")]
    public BloomSetup bloomSetup;
    public FireflySystem fireflySystem;
    public EnvironmentSetup environmentSetup;
    public PuddleReflection puddleReflection;

    private int currentStage = 0;
    private int totalClears = 0;
    private int totalTabletsRevealed = 0;
    private bool isTransitioning = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        totalClears          = PlayerPrefs.GetInt("FA_TotalClears", 0);
        totalTabletsRevealed = PlayerPrefs.GetInt("FA_TabletsRevealed", 0);
        currentStage         = PlayerPrefs.GetInt("FA_Stage", 0);

        ApplyStageInstant(currentStage);

        // インスタンスが用意されるのを待ってからイベント購読
        StartCoroutine(BindEvents());
    }

    IEnumerator BindEvents()
    {
        // MelodyChallenge.Instance が用意されるまで待つ
        float waited = 0f;
        while (MelodyChallenge.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        if (MelodyChallenge.Instance != null)
            MelodyChallenge.Instance.OnMelodyComplete += OnMelodyComplete;

        // PointSystem.Instance も同様に待つ
        waited = 0f;
        while (PointSystem.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        if (PointSystem.Instance != null)
            PointSystem.Instance.OnLevelUp += OnLevelUp;
    }

    void OnDestroy()
    {
        if (MelodyChallenge.Instance != null)
            MelodyChallenge.Instance.OnMelodyComplete -= OnMelodyComplete;
        if (PointSystem.Instance != null)
            PointSystem.Instance.OnLevelUp -= OnLevelUp;
    }

    // ── イベントハンドラ（シグネチャを MelodyChallenge / PointSystem に合わせる）──

    void OnMelodyComplete(int score)   // Action<int>
    {
        totalClears++;
        PlayerPrefs.SetInt("FA_TotalClears", totalClears);
        CheckStageAdvance();
    }

    void OnLevelUp(int newLevel)       // Action<int>
    {
        if (newLevel % 5 == 0)
            CheckStageAdvance(bonus: true);
    }

    public void OnTabletRevealed(int tabletIndex)
    {
        totalTabletsRevealed++;
        PlayerPrefs.SetInt("FA_TabletsRevealed", totalTabletsRevealed);
        PlayerPrefs.Save();
        StartCoroutine(TabletRevealEffect());
        CheckStageAdvance();
    }

    // ── ステージ進行 ──────────────────────────────────────────

    void CheckStageAdvance(bool bonus = false)
    {
        int targetStage = 0;
        for (int i = clearsPerStage.Length - 1; i >= 0; i--)
        {
            if (totalClears >= clearsPerStage[i])
            {
                targetStage = i;
                break;
            }
        }

        targetStage = Mathf.Min(targetStage + (totalTabletsRevealed / 2), clearsPerStage.Length - 1);
        if (bonus) targetStage = Mathf.Min(targetStage + 1, clearsPerStage.Length - 1);

        if (targetStage > currentStage)
        {
            int prevStage = currentStage;
            currentStage  = targetStage;
            PlayerPrefs.SetInt("FA_Stage", currentStage);
            PlayerPrefs.Save();
            StartCoroutine(TransitionToStage(currentStage, prevStage));
        }
    }

    // ── 演出 ──────────────────────────────────────────────────

    IEnumerator TransitionToStage(int newStage, int prevStage)
    {
        if (isTransitioning) yield break;
        isTransitioning = true;

        string[] msgs = { "", "🌙 森が息吹き始めた...", "🌸 光が森を包む。花が咲いている。", "☀️ 森が完全に目覚めた！" };
        if (newStage < msgs.Length)
            Debug.Log($"[ForestAwakening] {msgs[newStage]}");

        ActivateStageObjects(newStage);
        ActivateFireflies(newStage);
        bloomSetup?.SetAwakeningStage(newStage);
        fireflySystem?.SetStage(newStage);
        puddleReflection?.SetClarity((float)newStage / (clearsPerStage.Length - 1));

        // Stage 3（満開）になったら昼の環境に
        if (newStage >= 3 && environmentSetup != null)
            environmentSetup.ApplyTimeOfDay(EnvironmentSetup.TimeOfDay.Noon);

        Color fromAmbient  = RenderSettings.ambientLight;
        float fromFogDens  = RenderSettings.fogDensity;
        Color fromFogColor = RenderSettings.fogColor;
        float fromSunInt   = sunLight != null ? sunLight.intensity : 0f;
        Color fromSunColor = sunLight != null ? sunLight.color : Color.white;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float smooth = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);

            RenderSettings.ambientLight = Color.Lerp(fromAmbient,  ambientColors[newStage], smooth);
            RenderSettings.fogDensity   = Mathf.Lerp(fromFogDens,  fogDensity[newStage],    smooth);
            RenderSettings.fogColor     = Color.Lerp(fromFogColor,  fogColors[newStage],     smooth);

            if (sunLight != null)
            {
                sunLight.intensity = Mathf.Lerp(fromSunInt,   sunIntensity[newStage], smooth);
                sunLight.color     = Color.Lerp(fromSunColor, sunColors[newStage],    smooth);
            }

            UpdateMushroomGlow(Mathf.Lerp(mushroomGlowMultiplier[prevStage],
                                          mushroomGlowMultiplier[newStage], smooth));
            yield return null;
        }

        isTransitioning = false;
    }

    void ApplyStageInstant(int stage)
    {
        stage = Mathf.Clamp(stage, 0, ambientColors.Length - 1);

        RenderSettings.ambientLight = ambientColors[stage];
        RenderSettings.fog          = true;
        RenderSettings.fogDensity   = fogDensity[stage];
        RenderSettings.fogColor     = fogColors[stage];
        RenderSettings.fogMode      = FogMode.ExponentialSquared;

        if (sunLight != null)
        {
            sunLight.intensity = sunIntensity[stage];
            sunLight.color     = sunColors[stage];
        }

        bool stageObjectsApplied = ActivateStageObjects(stage);
        bool firefliesApplied = ActivateFireflies(stage);
        Debug.Log($"[ForestAwakening] Stage {stage} applied (stageObjects={stageObjectsApplied}, fireflies={firefliesApplied})");
        UpdateMushroomGlow(mushroomGlowMultiplier[stage]);
        puddleReflection?.SetClarity((float)stage / (clearsPerStage.Length - 1));
    }

    /// <summary>ステージ装飾を更新できたかを返す。未配線は異常終了ではなく任意機能として扱う。</summary>
    bool ActivateStageObjects(int stage)
    {
        // 自動生成された ForestAwakening には Inspector 経由の配列参照がない。
        // 未設定でも覚醒の環境変化を止めないよう、装飾配列は任意扱いにする。
        if (stageObjects == null)
        {
            Debug.LogWarning("[ForestAwakening] stageObjects is not assigned; skipped stage-object update.");
            return false;
        }
        for (int i = 0; i < stageObjects.Length; i++)
            if (stageObjects[i] != null)
                stageObjects[i].SetActive(i < stage);
        return true;
    }

    /// <summary>蛍パーティクルを更新できたかを返す。未配線時は呼び出し側で診断できる。</summary>
    bool ActivateFireflies(int stage)
    {
        if (fireflyParticles == null)
        {
            Debug.LogWarning("[ForestAwakening] fireflyParticles is not assigned; skipped particle update.");
            return false;
        }
        for (int i = 0; i < fireflyParticles.Length; i++)
        {
            if (fireflyParticles[i] == null) continue;
            if (i < stage) fireflyParticles[i].Play();
            else           fireflyParticles[i].Stop();
        }
        return true;
    }

    void UpdateMushroomGlow(float multiplier)
    {
        foreach (var m in FindObjectsOfType<MushroomNote>())
        {
            var rend = m.GetComponentInChildren<Renderer>();
            if (rend != null && rend.material.HasProperty("_EmissionColor"))
            {
                rend.material.SetColor("_EmissionColor", rend.material.color * multiplier);
                rend.material.EnableKeyword("_EMISSION");
            }
        }
    }

    IEnumerator TabletRevealEffect()
    {
        Color original = RenderSettings.ambientLight;
        Color bright   = original + new Color(0.15f, 0.2f, 0.15f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            RenderSettings.ambientLight = Color.Lerp(original, bright, Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        RenderSettings.ambientLight = original;
    }

    // ── Public API ────────────────────────────────────────────
    public int   CurrentStage => currentStage;
    public int   TotalClears  => totalClears;
    public float StageProgress
    {
        get
        {
            if (currentStage >= clearsPerStage.Length - 1) return 1f;
            int cur  = clearsPerStage[currentStage];
            int next = clearsPerStage[currentStage + 1];
            return Mathf.Clamp01((float)(totalClears - cur) / (next - cur));
        }
    }

    [ContextMenu("Debug: Force Stage 1")]
    public void DebugStage1() { totalClears = 3;  currentStage = 0; CheckStageAdvance(); }
    [ContextMenu("Debug: Force Stage 2")]
    public void DebugStage2() { totalClears = 8;  currentStage = 1; CheckStageAdvance(); }
    [ContextMenu("Debug: Force Stage 3")]
    public void DebugStage3() { totalClears = 15; currentStage = 2; CheckStageAdvance(); }
    [ContextMenu("Debug: Reset Awakening")]
    public void DebugReset()
    {
        totalClears = 0; totalTabletsRevealed = 0; currentStage = 0;
        PlayerPrefs.DeleteKey("FA_TotalClears");
        PlayerPrefs.DeleteKey("FA_TabletsRevealed");
        PlayerPrefs.DeleteKey("FA_Stage");
        ApplyStageInstant(0);
    }
}
