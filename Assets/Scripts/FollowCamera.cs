using UnityEngine;

/// <summary>
/// プレイヤーを追跡するスムーズなカメラ
/// </summary>
public class FollowCamera : MonoBehaviour
{
    public Vector3 offset = new Vector3(0, 10f, -8f);
    public float smoothSpeed = 6f;

    private Transform target;

    void LateUpdate()
    {
        if (target == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                target = p.transform;
                // 取得した最初のフレームで即座にスナップ（Lerpだと開始位置からスイングして見える）
                transform.position = target.position + offset;
                transform.LookAt(target.position + Vector3.up * 0.5f);
            }
            return;
        }

        Vector3 desired = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
        transform.LookAt(target.position + Vector3.up * 0.5f);
    }
}
