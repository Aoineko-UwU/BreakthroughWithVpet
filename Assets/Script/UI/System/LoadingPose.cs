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

    /// <summary>将经过时间映射到当前动作帧</summary>
    /// <param name="elapsed">动作播放秒数</param>
    /// <returns>对应的桌宠精灵</returns>
    public Sprite Sample(float elapsed)
    {
        float time = elapsed % duration;
        int i = times.Length - 1;
        while (i > 0 && times[i] > time) --i;
        return frames[i];
    }
}

#endregion
