using UnityEngine;
using TMPro;

/// <summary>
/// キノコの真上に音名ラベルを表示（ワールド空間）
/// Sonaのフィードバック: 「どのキノコがどの音かを常にわかるようにしてほしい」
/// Emiのアクセシビリティ要件: 「色だけに頼らない情報提供」
/// </summary>
[RequireComponent(typeof(MushroomNote))]
public class FloatingLabel : MonoBehaviour
{
    [Header("Label Settings")]
    public float heightOffset    = 2.5f;   // キノコ天面からの高さ
    public float normalFontSize  = 14f;
    public float nearbyFontSize  = 20f;    // プレイヤーが近づいたときに拡大
    public float fadeDistance    = 8f;     // この距離以下で表示
    public float fullAlphaDistance = 3f;  // この距離以下で完全不透明

    private TextMeshPro tmp;
    private Transform player;
    private MushroomNote note;

    void Awake()
    {
        note = GetComponent<MushroomNote>();
    }

    void Start()
    {
        CreateLabel();
        var playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    void CreateLabel()
    {
        var labelObj = new GameObject("FloatingLabel");
        labelObj.transform.SetParent(transform);
        labelObj.transform.localPosition = new Vector3(0f, heightOffset, 0f);

        // Canvasなしでワールド空間にTMPを配置
        tmp = labelObj.AddComponent<TextMeshPro>();
        tmp.text = note.noteName;
        tmp.fontSize = normalFontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(note.glowColor.r, note.glowColor.g, note.glowColor.b, 0f);

        // ラベルを常にカメラ正面に向かせる（Billboarding）
        // Update() で対応
    }

    void Update()
    {
        if (tmp == null) return;

        // Start() 時点でPlayerがまだ存在しない生成順序だと永久に表示されなかったためポーリング化
        if (player == null)
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        // カメラの方向に向かせる（ビルボード）
        var cam = Camera.main;
        if (cam != null)
            tmp.transform.rotation = Quaternion.LookRotation(
                tmp.transform.position - cam.transform.position
            );

        // プレイヤーとの距離によってフェード
        if (player != null)
        {
            float dist = Vector3.Distance(player.position, transform.position);
            float alpha = 0f;

            if (dist < fadeDistance)
            {
                // fadeDistance〜fullAlphaDistance の間でアルファを補間
                alpha = 1f - Mathf.Clamp01((dist - fullAlphaDistance) / (fadeDistance - fullAlphaDistance));
            }

            // ヒント表示中（isActive）はより目立つ大きさに
            float targetSize = note.isActive ? nearbyFontSize : normalFontSize;
            tmp.fontSize = Mathf.Lerp(tmp.fontSize, targetSize, Time.deltaTime * 5f);

            var c = tmp.color;
            c.a = alpha;
            tmp.color = c;
        }
    }
}
