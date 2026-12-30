using Cinemachine;
using UnityEngine;

#region 镜头对齐

/// <summary>
/// 主菜单像素镜头
/// - 在剔除前将相机对齐到像素网格，沿用场景中已有组件名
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

    /// <summary>执行对齐的相机</summary>
    private Camera targetCamera;
    /// <summary>锁定旋转时使用的初始朝向</summary>
    private Quaternion originalRotation;

    /// <summary>缓存相机和初始旋转，缺少相机时停用</summary>
    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        originalRotation = transform.rotation;
        if (targetCamera == null)
            enabled = false;
    }

    /// <summary>订阅相机剔除前的通知</summary>
    private void OnEnable()
    {
        Camera.onPreCull += HandlePreCull;
    }

    /// <summary>注销相机剔除前的通知</summary>
    private void OnDisable()
    {
        Camera.onPreCull -= HandlePreCull;
    }

    /// <summary>仅量化目标镜头的平面坐标，按配置锁定旋转</summary>
    /// <param name="camera">目标相机</param>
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

#endregion
