using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 環境設定の一括セットアップ
/// HDRI スカイボックス風のグラデーション空 + Fog + アンビエントライト
/// このスクリプト1つで「Terrain Sample Pack」「Fantasy Forest Environment」がなくても
/// それなりにリアルな雰囲気を出せる
/// </summary>
[ExecuteAlways]
public class EnvironmentSetup : MonoBehaviour
{
    public enum TimeOfDay { Dawn, Dusk, Night, Noon }

    [Header("Time of Day")]
    public TimeOfDay timeOfDay = TimeOfDay.Dusk;

    [Header("Procedural Skybox Colors")]
    [ColorUsage(false, true)]
    public Color skyColorTop    = new Color(0.05f, 0.05f, 0.15f);
    [ColorUsage(false, true)]
    public Color skyColorHorizon = new Color(0.6f, 0.25f, 0.1f);
    [ColorUsage(false, true)]
    public Color skyColorBottom = new Color(0.02f, 0.04f, 0.02f);

    [Header("Fog")]
    public bool  useFog         = true;
    public Color fogColor       = new Color(0.15f, 0.1f, 0.2f);
    [Range(0f, 0.1f)]
    public float fogDensity     = 0.025f;
    public FogMode fogMode      = FogMode.ExponentialSquared;

    [Header("Ambient Light")]
    public AmbientMode ambientMode = AmbientMode.Trilight;
    [ColorUsage(false, true)]
    public Color ambientSky     = new Color(0.1f, 0.1f, 0.25f);
    [ColorUsage(false, true)]
    public Color ambientEquator = new Color(0.16f, 0.14f, 0.18f);
    [ColorUsage(false, true)]
    public Color ambientGround  = new Color(0.07f, 0.07f, 0.05f);

    [Header("Sun")]
    public Light sun;
    public Color sunColor       = new Color(1f, 0.6f, 0.3f);
    [Range(0f, 3f)]
    public float sunIntensity   = 0.8f;
    public Vector3 sunDirection = new Vector3(30f, -60f, 0f);

    [Header("Presets")]
    public bool applyPresetOnStart = true;

    [System.NonSerialized] private Material _skyboxMat;
    [System.NonSerialized] private bool _envDirty;

    void Start()
    {
        if (applyPresetOnStart) ApplyTimeOfDay(timeOfDay);
    }

    void OnValidate()
    {
        ApplySettings();
    }

    void LateUpdate()
    {
        // DynamicGI.UpdateEnvironment()はSkyboxを反射キューブマップ/アンビエントへ焼き直す重い処理なので、
        // OnValidate/ApplySettings毎(Inspectorのスライダードラッグ中など)に呼ばず、変更があった次の1フレームだけ実行する
        if (_envDirty)
        {
            DynamicGI.UpdateEnvironment();
            _envDirty = false;
        }
    }

    /// <summary>時間帯プリセットを適用</summary>
    public void ApplyTimeOfDay(TimeOfDay tod)
    {
        timeOfDay = tod;
        switch (tod)
        {
            case TimeOfDay.Dawn:
                // [明るさ調整] Duskと同様、雰囲気を保ちつつ底上げ
                skyColorTop     = new Color(0.07f, 0.07f, 0.28f);
                skyColorHorizon = new Color(0.85f, 0.48f, 0.28f);
                skyColorBottom  = new Color(0.05f, 0.07f, 0.05f);
                fogColor        = new Color(0.36f, 0.20f, 0.16f);
                // [バグ修正] 0.016だと森の外周(120m〜)の遠景の山がほぼ完全に霧に埋もれて見えなかったため半減
                fogDensity      = 0.008f;
                ambientSky      = new Color(0.20f, 0.17f, 0.30f);
                sunColor        = new Color(1f, 0.72f, 0.45f);
                sunIntensity    = 0.9f;
                sunDirection    = new Vector3(10f, 45f, 0f);
                break;

            case TimeOfDay.Dusk:
                // [明るさ調整] 全体的に暗すぎるとの指摘を受け、雰囲気を保ちつつ底上げ
                skyColorTop     = new Color(0.08f, 0.07f, 0.20f);
                skyColorHorizon = new Color(0.85f, 0.42f, 0.16f);
                skyColorBottom  = new Color(0.04f, 0.06f, 0.04f);
                fogColor        = new Color(0.30f, 0.18f, 0.22f);
                // [バグ修正] 0.016だと森の外周(120m〜)の遠景の山がほぼ完全に霧に埋もれて見えなかったため半減
                fogDensity      = 0.008f;
                ambientSky      = new Color(0.20f, 0.17f, 0.32f);
                sunColor        = new Color(1f, 0.62f, 0.32f);
                sunIntensity    = 1.15f;
                sunDirection    = new Vector3(25f, -45f, 0f);
                break;

            case TimeOfDay.Night:
                // [明るさ調整] 夜らしい暗さは残しつつ、何も見えない真っ黒は避ける
                skyColorTop     = new Color(0.03f, 0.03f, 0.10f);
                skyColorHorizon = new Color(0.08f, 0.09f, 0.18f);
                skyColorBottom  = new Color(0.02f, 0.03f, 0.02f);
                fogColor        = new Color(0.05f, 0.06f, 0.11f);
                // [バグ修正] 星空HDRIを導入したのに、濃い霧で遠景の山どころか星空自体の見通しも悪かったため半減
                fogDensity      = 0.015f;
                ambientSky      = new Color(0.09f, 0.09f, 0.18f);
                sunColor        = new Color(0.6f, 0.65f, 1.0f); // 月光
                sunIntensity    = 0.32f;
                sunDirection    = new Vector3(60f, 120f, 0f);
                break;

            case TimeOfDay.Noon:
                skyColorTop     = new Color(0.25f, 0.45f, 0.70f);
                skyColorHorizon = new Color(0.55f, 0.70f, 0.85f);
                skyColorBottom  = new Color(0.05f, 0.08f, 0.04f);
                fogColor        = new Color(0.55f, 0.65f, 0.75f);
                fogDensity      = 0.005f;
                ambientSky      = new Color(0.30f, 0.35f, 0.45f);
                sunColor        = new Color(1f, 0.98f, 0.90f);
                sunIntensity    = 1.2f;
                sunDirection    = new Vector3(70f, -30f, 0f);
                break;
        }
        ApplySettings();
    }

    void ApplySettings()
    {
        // Fog
        RenderSettings.fog          = useFog;
        RenderSettings.fogColor     = fogColor;
        RenderSettings.fogDensity   = fogDensity;
        RenderSettings.fogMode      = fogMode;

        // Ambient
        RenderSettings.ambientMode    = ambientMode;
        RenderSettings.ambientSkyColor     = ambientSky;
        RenderSettings.ambientEquatorColor = ambientEquator;
        RenderSettings.ambientGroundColor  = ambientGround;

        // Sun (Directional Light)
        if (sun != null)
        {
            sun.color          = sunColor;
            sun.intensity      = sunIntensity;
            sun.transform.eulerAngles = sunDirection;
        }
        else
        {
            // シーンのDirectional Lightを自動検索
            var lights = FindObjectsOfType<Light>();
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    sun = l;
                    sun.color     = sunColor;
                    sun.intensity = sunIntensity;
                    sun.transform.eulerAngles = sunDirection;
                    break;
                }
            }
        }

        // [Round3: Skybox実装] これまでskyColorTop/Bottomはどこにも適用されず、Horizon色だけが
        // Cameraの単色背景として使われていた（間に合わせの応急処置。当初は「背景が真っ暗」バグの修正だった）。
        // 組み込みのSkybox/Proceduralシェーダー(カスタムHLSLを書かず確実にコンパイルが通るもの)で
        // 実際にグラデーションの空として反映する。
        if (_skyboxMat == null)
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
                _skyboxMat = new Material(skyShader) { hideFlags = HideFlags.DontSave };
        }

        var cam = Camera.main;
        // [美しい夜空] Nightだけは、プロシージャルな空ではなくPoly Haven(CC0)の実写星空HDRIを使う。
        // 太陽の代わりに星や天の川が写り込むため、プロシージャル空より夜らしい説得力が出る。
        Material skyboxToUse = timeOfDay == TimeOfDay.Night ? GetOrBuildNightSkybox() : _skyboxMat;

        if (skyboxToUse != null)
        {
            RenderSettings.skybox = skyboxToUse;
            if (skyboxToUse == _skyboxMat)
            {
                _skyboxMat.SetColor("_SkyTint", Color.Lerp(skyColorTop, skyColorHorizon, 0.5f));
                _skyboxMat.SetColor("_GroundColor", skyColorBottom);
                _skyboxMat.SetFloat("_AtmosphereThickness", 1f);
                _skyboxMat.SetFloat("_Exposure", 1.3f);
            }
            if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
            _envDirty = true; // 次のLateUpdateで反射/アンビエントプローブを1回だけ焼き直す
        }
        else if (cam != null)
        {
            // シェーダー/テクスチャが見つからない場合（ストリッピング等）は、真っ暗にならないよう単色背景にフォールバック
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyColorHorizon;
        }
    }

    [System.NonSerialized] private Material _nightSkyboxMat;

    Material GetOrBuildNightSkybox()
    {
        if (_nightSkyboxMat != null) return _nightSkyboxMat;

        var tex = Resources.Load<Texture2D>("PolyHaven/qwantani_night_puresky/qwantani_night_puresky_1k");
        var shader = Shader.Find("Skybox/Panoramic");
        if (tex == null || shader == null)
        {
            Debug.LogWarning("[EnvironmentSetup] 夜空HDRIまたはSkybox/Panoramicシェーダーが見つからず、プロシージャル空にフォールバックします");
            return _skyboxMat; // 見つからない場合は昼夜共通のプロシージャル空を使う
        }

        _nightSkyboxMat = new Material(shader) { hideFlags = HideFlags.DontSave };
        _nightSkyboxMat.SetTexture("_MainTex", tex);
        _nightSkyboxMat.SetFloat("_Mapping", 1f);   // Latitude Longitude Layout（正距円筒図法のHDRI用）
        _nightSkyboxMat.SetFloat("_ImageType", 0f); // 360 Degree
        _nightSkyboxMat.SetFloat("_Exposure", 1.1f);
        return _nightSkyboxMat;
    }

    // ── Inspector ボタン（ContextMenu） ──
    [ContextMenu("Apply: 夜明け (Dawn)")]
    public void ApplyDawn()  => ApplyTimeOfDay(TimeOfDay.Dawn);

    [ContextMenu("Apply: 夕焼け (Dusk)")]
    public void ApplyDusk()  => ApplyTimeOfDay(TimeOfDay.Dusk);

    [ContextMenu("Apply: 深夜 (Night)")]
    public void ApplyNight() => ApplyTimeOfDay(TimeOfDay.Night);

    [ContextMenu("Apply: 昼 (Noon)")]
    public void ApplyNoon()  => ApplyTimeOfDay(TimeOfDay.Noon);
}
