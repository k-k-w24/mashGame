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
    public Color ambientEquator = new Color(0.08f, 0.06f, 0.12f);
    [ColorUsage(false, true)]
    public Color ambientGround  = new Color(0.02f, 0.03f, 0.02f);

    [Header("Sun")]
    public Light sun;
    public Color sunColor       = new Color(1f, 0.6f, 0.3f);
    [Range(0f, 3f)]
    public float sunIntensity   = 0.8f;
    public Vector3 sunDirection = new Vector3(30f, -60f, 0f);

    [Header("Presets")]
    public bool applyPresetOnStart = true;

    void Start()
    {
        if (applyPresetOnStart) ApplyTimeOfDay(timeOfDay);
    }

    void OnValidate()
    {
        ApplySettings();
    }

    /// <summary>時間帯プリセットを適用</summary>
    public void ApplyTimeOfDay(TimeOfDay tod)
    {
        timeOfDay = tod;
        switch (tod)
        {
            case TimeOfDay.Dawn:
                skyColorTop     = new Color(0.05f, 0.05f, 0.25f);
                skyColorHorizon = new Color(0.8f, 0.4f, 0.2f);
                skyColorBottom  = new Color(0.02f, 0.04f, 0.03f);
                fogColor        = new Color(0.3f, 0.15f, 0.1f);
                fogDensity      = 0.02f;
                ambientSky      = new Color(0.12f, 0.1f, 0.22f);
                sunColor        = new Color(1f, 0.7f, 0.4f);
                sunIntensity    = 0.6f;
                sunDirection    = new Vector3(10f, 45f, 0f);
                break;

            case TimeOfDay.Dusk:
                skyColorTop     = new Color(0.05f, 0.04f, 0.15f);
                skyColorHorizon = new Color(0.7f, 0.28f, 0.08f);
                skyColorBottom  = new Color(0.02f, 0.03f, 0.02f);
                fogColor        = new Color(0.18f, 0.1f, 0.18f);
                fogDensity      = 0.025f;
                ambientSky      = new Color(0.10f, 0.08f, 0.22f);
                sunColor        = new Color(1f, 0.55f, 0.25f);
                sunIntensity    = 0.7f;
                sunDirection    = new Vector3(25f, -45f, 0f);
                break;

            case TimeOfDay.Night:
                skyColorTop     = new Color(0.01f, 0.01f, 0.06f);
                skyColorHorizon = new Color(0.03f, 0.03f, 0.10f);
                skyColorBottom  = new Color(0.01f, 0.02f, 0.01f);
                fogColor        = new Color(0.02f, 0.02f, 0.06f);
                fogDensity      = 0.04f;
                ambientSky      = new Color(0.03f, 0.03f, 0.10f);
                sunColor        = new Color(0.6f, 0.65f, 1.0f); // 月光
                sunIntensity    = 0.15f;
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
