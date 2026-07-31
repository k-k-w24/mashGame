using UnityEngine;
using System.Collections;
using TMPro;

/// <summary>
/// 古代の石碑 — プレイヤーが近づいてメロディをクリアすると
/// 石碑に古代文字（ルーン）が浮かび上がり、ストーリーの断片が現れる
/// </summary>
public class StoneTablet : MonoBehaviour
{
    [Header("Tablet Settings")]
    public int   tabletIndex      = 0;
    public float activationRadius = 8f;

    [Header("Rune Text (World Space TMP)")]
    public TextMeshPro runeText;

    [Header("Story Text (UI Canvas TMP — 任意)")]
    public TextMeshProUGUI storyText;

    [Header("Visuals")]
    public Renderer  tabletRenderer;
    public ParticleSystem runeParticles;
    public Light     runeLight;

    [Header("Story Content")]
    [TextArea(3, 8)]
    public string[] storyFragments = {
        "大地が歌を忘れた日、\nキノコたちは沈黙した。\nその音色を取り戻す者よ—",
        "七つのメロディが揃うとき、\n森は深い眠りから覚める。\n最初の音は、記憶の音。",
        "昔、この森に音楽師が住んでいた。\n彼の奏でる音は木々を育て、\n花を咲かせ、光を呼んだ。",
        "石碑に刻まれた文字:\n『音は命、沈黙は死、\nメロディは橋—この世とあの世を繋ぐ』",
        "森の奥に眠る大きなキノコ。\nすべてのメロディが揃う日、\n彼は目を覚ます。",
    };

    private static readonly string runeCharPool = "ᚠᚢᚦᚨᚱᚲᚷᚹᚺᚾᛁᛃᛇᛈᛉᛊᛏᛒᛖᛗᛚᛜᛞᛟ";

    private static readonly string[] fixedRunes = {
        "ᚠᚢᚦᚨᚱ\nᚲᚷᚹᚺᚾ\nᛁᛃᛇᛈᛉ",
        "ᛊᛏᛒᛖᛗ\nᛚᛜᛞᛟᚠ\nᚢᚦᚨᚱᚲ",
        "ᚷᚹᚺᚾᛁ\nᛃᛇᛈᛉᛊ\nᛏᛒᛖᛗᛚ",
        "ᛜᛞᛟᚠᚢ\nᚦᚨᚱᚲᚷ\nᚹᚺᚾᛁᛃ",
        "ᛇᛈᛉᛊᛏ\nᛒᛖᛗᛚᛜ\nᛞᛟᚠᚢᚦ",
    };

    private bool   isRevealed   = false;
    private bool   playerNearby = false;
    private float  glowPhase    = 0f;
    private float  checkTimer   = 0f;
    private const float CHECK_INTERVAL = 0.2f;

    private Color dormantGlow  = new Color(0.05f, 0.10f, 0.05f);
    private Color activeGlow   = new Color(0.20f, 0.80f, 0.40f);
    private Color revealedGlow = new Color(0.60f, 1.00f, 0.80f);

    // MelodyChallenge への参照を保持（OnDestroy でちゃんと購読解除するため）
    private MelodyChallenge melodyRef;

    void Start()
    {
        if (runeText != null)
        {
            runeText.text  = RandomRunes(20);
            runeText.color = new Color(0.3f, 0.6f, 0.3f, 0f);
        }
        if (storyText != null) { storyText.text = ""; storyText.alpha = 0f; }
        if (runeLight  != null) { runeLight.intensity = 0f; runeLight.color = new Color(0.4f, 1f, 0.5f); }
        if (runeParticles != null) runeParticles.Stop();

        // 解放済みかチェック
        if (PlayerPrefs.GetInt("Tablet_Revealed_" + tabletIndex, 0) == 1)
            RevealInstant();

        // MelodyChallenge のイベント購読（Instance 取得を待つ）
        StartCoroutine(BindMelodyEvent());
    }

    IEnumerator BindMelodyEvent()
    {
        float waited = 0f;
        while (MelodyChallenge.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        if (MelodyChallenge.Instance != null)
        {
            melodyRef = MelodyChallenge.Instance;
            melodyRef.OnMelodyComplete += OnMelodyComplete;  // Action<int>
        }
    }

    void OnDestroy()
    {
        if (melodyRef != null)
            melodyRef.OnMelodyComplete -= OnMelodyComplete;
    }

    void Update()
    {
        // プレイヤー距離チェック（間引き）
        checkTimer += Time.deltaTime;
        if (checkTimer >= CHECK_INTERVAL)
        {
            checkTimer = 0f;
            var player = GameObject.FindWithTag("Player");
            if (player != null)
                playerNearby = Vector3.Distance(transform.position, player.transform.position) < activationRadius;
        }

        // 発光アニメーション
        UpdateGlow();
    }

    void UpdateGlow()
    {
        if (tabletRenderer == null) return;

        glowPhase += Time.deltaTime * (isRevealed ? 1.2f : 0.5f);
        float pulse = (Mathf.Sin(glowPhase) + 1f) * 0.5f;

        Color target = isRevealed ? revealedGlow : (playerNearby ? activeGlow : dormantGlow);
        Color glow   = Color.Lerp(target * 0.5f, target, pulse);

        tabletRenderer.material.SetColor("_EmissionColor", glow);
        tabletRenderer.material.EnableKeyword("_EMISSION");

        if (runeLight != null)
            runeLight.intensity = isRevealed ? (0.8f + pulse * 0.4f) : (playerNearby ? 0.3f * pulse : 0f);
    }

    // Action<int> — スコアを引数に取る MelodyChallenge.OnMelodyComplete に合わせる
    void OnMelodyComplete(int score)
    {
        if (isRevealed || !playerNearby) return;
        StartCoroutine(RevealTablet());
    }

    IEnumerator RevealTablet()
    {
        if (isRevealed) yield break;
        isRevealed = true;

        if (runeParticles != null) runeParticles.Play();

        // ルーン文字フェードイン + 解読アニメーション
        if (runeText != null)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 0.8f;
                Color c = runeText.color;
                c.a = Mathf.Clamp01(t);
                runeText.color = c;
                runeText.text  = t < 0.7f ? RandomRunes(20) : GetFixedRunes();
                yield return null;
            }
        }

        yield return new WaitForSeconds(0.5f);

        // ストーリーテキストをフェードイン
        if (storyText != null && tabletIndex < storyFragments.Length)
        {
            storyText.text  = storyFragments[tabletIndex];
            storyText.alpha = 0f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 0.5f;
                storyText.alpha = Mathf.Clamp01(t);
                yield return null;
            }
        }

        PlayerPrefs.SetInt("Tablet_Revealed_" + tabletIndex, 1);
        PlayerPrefs.Save();

        ForestAwakening.Instance?.OnTabletRevealed(tabletIndex);
        Debug.Log($"[StoneTablet] 石碑 #{tabletIndex} 解読完了！");
    }

    void RevealInstant()
    {
        isRevealed = true;
        if (runeText != null)  { runeText.text  = GetFixedRunes(); runeText.color = new Color(0.5f, 1f, 0.6f, 1f); }
        if (storyText != null && tabletIndex < storyFragments.Length)
        { storyText.text = storyFragments[tabletIndex]; storyText.alpha = 1f; }
        if (runeLight != null)    runeLight.intensity = 1f;
        if (runeParticles != null) runeParticles.Play();
    }

    string RandomRunes(int length)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < length; i++)
        {
            if (i > 0 && i % 5 == 0) sb.Append('\n');
            sb.Append(runeCharPool[Random.Range(0, runeCharPool.Length)]);
        }
        return sb.ToString();
    }

    string GetFixedRunes() =>
        fixedRunes[Mathf.Clamp(tabletIndex, 0, fixedRunes.Length - 1)];

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, activationRadius);
    }
}
