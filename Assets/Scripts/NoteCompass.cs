using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ノートコンパス - 次に踏むべきキノコの方向を矢印で示す
/// Emiのアクセシビリティ提案:「方向感覚が苦手な子でも遊べるように」
/// お題再生中は非表示、入力待機中のみ現在のターゲット方向を指す
/// </summary>
public class NoteCompass : MonoBehaviour
{
    [Header("Arrow UI")]
    public RectTransform arrowRect;   // 回転させる矢印の RectTransform
    public Image arrowImage;          // 矢印の色を変えるための Image

    // 現在のターゲット
    private Transform targetMushroom;
    private Transform player;

    private static readonly Color[] NoteColors = {
        new Color(1f, 0.2f, 0.2f),
        new Color(1f, 0.6f, 0.1f),
        new Color(1f, 1f, 0.1f),
        new Color(0.2f, 1f, 0.2f),
        new Color(0.1f, 0.8f, 1f),
        new Color(0.2f, 0.2f, 1f),
        new Color(0.7f, 0.1f, 1f),
        new Color(1f, 0.2f, 0.8f),
    };

    void Start()
    {
        var playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        SetVisible(false);
        Invoke(nameof(SubscribeEvents), 0.5f);
    }

    void SubscribeEvents()
    {
        var mc = MelodyChallenge.Instance;
        if (mc == null) return;

        // 入力待機開始 → コンパス表示
        mc.OnStartListening += OnStartListening;

        // 正解 → 次のキノコに更新
        mc.OnCorrectNote += _ =>
        {
            // 少し後にcurrentNotePublicを読む（インクリメント後）
            Invoke(nameof(RefreshTarget), 0.05f);
        };

        // ミス → 非表示（お題再演奏へ）
        mc.OnMistake += () => SetVisible(false);

        // クリア → 非表示
        mc.OnMelodyComplete += _ => SetVisible(false);
    }

    void OnStartListening(int firstNoteIndex)
    {
        SetTarget(firstNoteIndex);
    }

    void RefreshTarget()
    {
        var mc = MelodyChallenge.Instance;
        if (mc == null) { SetVisible(false); return; }

        var melody = mc.melodies[mc.currentMelodyIndex];
        int idx = mc.currentNotePublic;

        if (idx < melody.noteSequence.Length)
            SetTarget(melody.noteSequence[idx]);
        else
            SetVisible(false);
    }

    void SetTarget(int noteIndex)
    {
        var manager = MushroomManager.Instance;
        if (manager == null) { SetVisible(false); return; }

        targetMushroom = manager.GetMushroomTransform(noteIndex);

        if (arrowImage != null)
            arrowImage.color = NoteColors[noteIndex % NoteColors.Length];

        SetVisible(true);
    }

    void Update()
    {
        if (arrowRect == null || !arrowRect.gameObject.activeSelf) return;
        if (player == null || targetMushroom == null) return;

        Vector3 dir = targetMushroom.position - player.position;
        dir.y = 0f;

        // 到達したら非表示
        if (dir.sqrMagnitude < 2f)
        {
            SetVisible(false);
            return;
        }

        var cam = Camera.main;
        if (cam == null) return;

        Vector3 camForward = cam.transform.forward; camForward.y = 0f; camForward.Normalize();
        Vector3 camRight   = cam.transform.right;   camRight.y   = 0f; camRight.Normalize();

        float rightDot   = Vector3.Dot(dir.normalized, camRight);
        float forwardDot = Vector3.Dot(dir.normalized, camForward);
        float angle = Mathf.Atan2(rightDot, forwardDot) * Mathf.Rad2Deg;

        arrowRect.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    void SetVisible(bool visible)
    {
        if (arrowRect != null)
            arrowRect.gameObject.SetActive(visible);
    }
}
