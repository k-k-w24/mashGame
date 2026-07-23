using UnityEngine;

/// <summary>
/// 角つきヘルメットプレイヤーのセットアップスクリプト
/// 空のGameObjectにアタッチ → Inspector右クリック → "Setup Horned Helmet Player"
/// ※事前にHornedHelmetDownload.objをAssets/Modelsフォルダにインポートしておくこと
/// </summary>
public class HornedHelmetPlayerSetup : MonoBehaviour
{
    [Header("モデル設定")]
    [Tooltip("Assets/ModelsからヘルメットのMeshをここにドラッグ")]
    public Mesh helmetMesh;

    [Header("マテリアル（任意）")]
    public Material helmetMaterial;

    [Header("プレイヤー設定")]
    public float moveSpeed    = 6f;
    public float rotateSpeed  = 10f;
    public float modelScale   = 1f;

    [Header("Glow（キノコに近づいたとき光る）")]
    public Color glowColor    = new Color(0.8f, 0.6f, 1f);
    public float glowRadius   = 4f;

    [ContextMenu("Setup Horned Helmet Player")]
    public void SetupPlayer()
    {
        // ── 既存の Player を削除 ──
        var existing = GameObject.FindGameObjectWithTag("Player");
        if (existing != null && existing != gameObject)
            DestroyImmediate(existing);

        // ── このGameObjectをプレイヤーに変換 ──
        gameObject.name = "HornedHelmetPlayer";
        gameObject.tag  = "Player";
        // 足元が地面 (y=0) に来るよう、center.y=height/2 とセットで配置
        gameObject.transform.position = new Vector3(0f, 1f, 0f);

        // ── CharacterController ──
        var cc = gameObject.GetComponent<CharacterController>();
        if (cc == null) cc = gameObject.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.skinWidth = 0.08f;

        // ── ビジュアル ──
        if (helmetMesh != null)
        {
            var meshObj = new GameObject("HelmetMesh");
            meshObj.transform.SetParent(transform);
            meshObj.transform.localPosition = Vector3.zero;
            meshObj.transform.localScale    = Vector3.one * modelScale;

            var mf = meshObj.AddComponent<MeshFilter>();
            var mr = meshObj.AddComponent<MeshRenderer>();
            mf.sharedMesh = helmetMesh;

            if (helmetMaterial != null)
                mr.material = helmetMaterial;
            else
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.75f, 0.75f, 0.80f);
                mat.SetFloat("_Metallic",  0.9f);
                mat.SetFloat("_Smoothness", 0.7f);
                mr.material = mat;
            }
            Debug.Log("[HornedHelmet] ヘルメットメッシュをセットしました！");
        }
        else
        {
            // フォールバック: 顔つきキノコっ子
            PlayerFaceBuilder.BuildFace(gameObject, PlayerFaceBuilder.FaceStyle.MushroomKid);
            Debug.Log("[HornedHelmet] helmetMesh未設定のため、顔つきキノコっ子を適用しました。");
        }

        // ── PlayerController ──
        var pc = gameObject.GetComponent<PlayerController>();
        if (pc == null) pc = gameObject.AddComponent<PlayerController>();
        pc.moveSpeed   = moveSpeed;
        pc.rotateSpeed = rotateSpeed;

        // ── HelmetGlow (近接エフェクト) ──
        var glow = gameObject.GetComponent<HelmetGlowEffect>();
        if (glow == null) glow = gameObject.AddComponent<HelmetGlowEffect>();
        glow.glowColor  = glowColor;
        glow.glowRadius = glowRadius;

        Debug.Log("[HornedHelmet] プレイヤーセットアップ完了！ Main CameraにFollowCameraをアタッチするのを忘れずに。");
    }

    [ContextMenu("Destroy Player")]
    public void DestroyPlayer()
    {
        var children = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in transform) children.Add(c);
        foreach (var c in children) DestroyImmediate(c.gameObject);
        gameObject.tag = "Untagged";
        Debug.Log("[HornedHelmet] プレイヤーを削除しました");
    }
}
