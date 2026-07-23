using UnityEngine;

/// <summary>
/// 草の葉一枚の揺れアニメーション
/// </summary>
public class GrassBlade : MonoBehaviour
{
    [HideInInspector] public float swaySpeed     = 1.2f;
    [HideInInspector] public float swayAmplitude = 4.0f;
    [HideInInspector] public float phaseOffset   = 0f;

    private Quaternion _baseRotation;

    void Start()
    {
        _baseRotation = transform.rotation;
    }

    void Update()
    {
        float sway = Mathf.Sin(Time.time * swaySpeed + phaseOffset) * swayAmplitude;
        transform.rotation = _baseRotation * Quaternion.Euler(sway, 0f, sway * 0.5f);
    }
}
