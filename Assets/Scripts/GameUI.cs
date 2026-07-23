using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// ゲームUI管理 - スコア・コンボ・ステータス・フラッシュエフェクト
/// Canvas に配置する
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Text References (任意 - なくても動く)")]
    public TMPro.TextMeshProUGUI scoreText;
    public TMPro.TextMeshProUGUI comboText;
    public TMPro.TextMeshProUGUI statusText;
    public TMPro.TextMeshProUGUI melodyTitleText;

    [Header("Flash Overlay")]
    public Image flashOverlay; // 全画面に重ねる半透明パネル

    [Header("Feedback Colors")]
    public Color correctColor = new Color(0.2f, 1f, 0.4f, 0.4f);   // 緑（正解）
    public Color mistakeColor = new Color(1f, 0.15f, 0.15f, 0.5f); // 赤（ミス）
    public Color clearColor   = new Color(1f, 0.9f, 0.2f, 0.4f);   // 金（クリア）

    [Header("Audio Feedback")]
    public AudioSource uiAudio;

    private AudioClip correctSound;
    private AudioClip mistakeSound;
    private AudioClip clearSound;

    void Start()
    {
        // サイン波でUIサウンドを生成（Yuiデザイン）
        correctSound = GenerateTone(880f, 0.15f);  // チリン（高め）
        mistakeSound = GenerateTone(220f, 0.2f);   // ポコン（低め）
        clearSound   = GenerateFanfare();           // ファンファーレ

        if (uiAudio == null)
        {
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.spatialBlend = 0f; // 2D sound (UI)
            uiAudio.volume = 0.6f;
        }

        // フラッシュ初期化
        if (flashOverlay != null)
            flashOverlay.color = Color.clear;

        // MelodyChallenge のイベントを購読
        StartCoroutine(BindEvents());
    }

    IEnumerator BindEvents()
    {
        // MelodyChallenge が Start() を終えるまで待つ
        yield return new WaitForSeconds(0.1f);

        var mc = MelodyChallenge.Instance;
        if (mc != null)
        {
            mc.OnCorrectNote    += HandleCorrect;
            mc.OnMistake        += HandleMistake;
            mc.OnMelodyComplete += HandleClear;
        }
    }

    void HandleCorrect(int noteIndex)
    {
        if (uiAudio != null) uiAudio.PlayOneShot(correctSound);
        StartCoroutine(Flash(correctColor, 0.15f));
        UpdateScore();
    }

    void HandleMistake()
    {
        if (uiAudio != null) uiAudio.PlayOneShot(mistakeSound);
        StartCoroutine(Flash(mistakeColor, 0.3f));
        if (comboText != null) comboText.text = "";
    }

    void HandleClear(int finalScore)
    {
        if (uiAudio != null) uiAudio.PlayOneShot(clearSound);
        StartCoroutine(Flash(clearColor, 1.0f));
        if (statusText != null)
            StartCoroutine(ShowClearText(finalScore));
    }

    IEnumerator ShowClearText(int finalScore)
    {
        statusText.text = $"🎉 クリア！  {finalScore} 点";
        statusText.fontSize = 48;
        yield return new WaitForSeconds(3f);
        statusText.fontSize = 28;
    }

    void UpdateScore()
    {
        var mc = MelodyChallenge.Instance;
        if (mc == null) return;

        if (scoreText != null)
            scoreText.text = $"⭐ {mc.GetCurrentScore()}";

        if (comboText != null)
        {
            int combo = mc.GetCurrentCombo();
            comboText.text = combo > 1 ? $"🔥 {combo} コンボ！" : "";
        }

        if (melodyTitleText != null)
            melodyTitleText.text = $"♪ {mc.GetCurrentMelodyTitle()}";
    }

    IEnumerator Flash(Color color, float duration)
    {
        if (flashOverlay == null) yield break;

        flashOverlay.color = color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Lerp(color.a, 0f, t / duration);
            flashOverlay.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }
        flashOverlay.color = Color.clear;
    }

    // --- サウンド生成（Yui設計） ---

    AudioClip GenerateTone(float frequency, float duration)
    {
        int sr = 44100;
        int n = Mathf.RoundToInt(sr * duration);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = 1f - (t / duration);
            data[i] = Mathf.Sin(2 * Mathf.PI * frequency * t) * env * 0.4f;
        }
        var clip = AudioClip.Create("UI_Tone", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip GenerateFanfare()
    {
        // ドミソ を短く連打するファンファーレ
        int sr = 44100;
        float[] freqs = { 261.63f, 329.63f, 392f, 523.25f };
        int noteLen = Mathf.RoundToInt(sr * 0.18f);
        int total = noteLen * freqs.Length;
        float[] data = new float[total];

        for (int ni = 0; ni < freqs.Length; ni++)
        {
            float freq = freqs[ni];
            for (int i = 0; i < noteLen; i++)
            {
                float t = (float)i / sr;
                float env = 1f - (float)i / noteLen;
                data[ni * noteLen + i] = Mathf.Sin(2 * Mathf.PI * freq * t) * env * 0.5f;
            }
        }
        var clip = AudioClip.Create("Fanfare", total, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
