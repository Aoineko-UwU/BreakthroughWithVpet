using Cinemachine;
using UnityEngine;

/// <summary>
/// 主菜单像素镜头。
/// 量化发生在 Camera.onPreCull，使用 Cinemachine 完成最终合成后的位置。
/// </summary>
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class MenuCameraPixelAB : MonoBehaviour
{
    [Tooltip("主菜单世界的像素每单位。地形使用 16 PPU。")]
    [Min(1f)]
    [SerializeField] private float pixelsPerUnit = 16f;

    [Tooltip("像素量化时保持正交镜头无旋转，防止旋转采样破坏硬像素边缘。")]
    [SerializeField] private bool lockRotation = true;

    private Camera targetCamera;
    private Quaternion originalRotation;

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        originalRotation = transform.rotation;
        if (targetCamera == null)
            enabled = false;
    }

    private void OnEnable()
    {
        Camera.onPreCull += HandlePreCull;
    }

    private void OnDisable()
    {
        Camera.onPreCull -= HandlePreCull;
    }

    private void HandlePreCull(Camera camera)
    {
        if (camera != targetCamera)
            return;

        float grid = Mathf.Max(1f, pixelsPerUnit);
        Vector3 position = transform.position;
        position.x = Mathf.Round(position.x * grid) / grid;
        position.y = Mathf.Round(position.y * grid) / grid;
        transform.position = position;
        if (lockRotation)
            transform.rotation = originalRotation;
    }

}
