using UnityEngine;

#region 动作关键帧

/// <summary>
/// 加载动作序列
/// - 按关键帧时刻循环采样加载精灵
/// </summary>
public sealed class LoadingPose : ScriptableObject
{
    [Tooltip("按时间排列的动作帧")]
    public Sprite[] frames;
    [Tooltip("各动作帧的起始秒数，顺序对应 frames")]
    public float[] times;
    [Tooltip("循环时长，单位为秒")]
    public float duration;

    [Tooltip("进食时与身体关键帧对应的手部和物品，其余动作留空")]
    public MealFrame[] meal;

    /// <summary>
    /// 进食前景帧
    /// - 使用主体宽度的比例记录位置与尺寸，避免加载画布依赖场景中的世界单位
    /// </summary>
    [System.Serializable]
    public struct MealFrame
    {
        [Tooltip("握持时叠在图标上的双手，空手时不显示")]
        public Sprite hand;
        [Tooltip("物品中心相对主体中心的偏移")]
        public Vector2 offset;
        [Tooltip("物品框边长占主体宽度的比例")]
        public float size;
        [Tooltip("绕屏幕法线的旋转角度")]
        public float angle;
        [Tooltip("物品不透明度，吃完后降为零")]
        public float alpha;
    }

    /// <summary>将经过时间映射到三层共用的动作帧。</summary>
    /// <param name="elapsed">动作播放秒数。</param>
    /// <returns>当前动作帧的数组下标。</returns>
    public int FrameIndex(float elapsed)
    {
        float time = elapsed % duration;
        int i = times.Length - 1;
        while (i > 0 && times[i] > time) --i;
        return i;
    }
}

#endregion
