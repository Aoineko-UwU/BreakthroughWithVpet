using System;
using UnityEngine;

/// <summary>
/// 分镜导出的剧本
/// - 通过固定编号定位台词，触屏与键鼠分别读取操作说明
/// </summary>
[Serializable]
public sealed class TutorialScript
{
    #region 数据

    /// <summary>
    /// 对白行
    /// - 停留时间为零时由玩家点击推进
    /// </summary>
    [Serializable]
    public sealed class Row
    {
        /// <summary>演出标记、台词、聚焦区域与神秘猫表情</summary>
        public string id, text, focus, expression;
        /// <summary>打字结束后额外停留的秒数</summary>
        public float holdSeconds;
    }

    /// <summary>
    /// 输入提示
    /// - 按平台提供相同操作的两种说明
    /// </summary>
    [Serializable]
    public sealed class GuideHintData
    {
        /// <summary>提示编号及对应平台的文案</summary>
        public string id, desktop, mobile;
    }

    [Tooltip("说话人")] public string speaker;
    [Tooltip("每秒显示字数")] public float charactersPerSecond;
    [Tooltip("对白")] public Row[] lines;
    [Tooltip("双端操作提示")] public GuideHintData[] hints;

    /// <summary>查找对应平台的操作提示</summary>
    /// <param name="key">提示编号</param>
    /// <returns>键鼠或触屏文案</returns>
    public string Hint(string key)
    {
        var row = Array.Find(hints, h => h.id == key);
        return row == null ? key : DisplayOptions.Mobile ? row.mobile : row.desktop;
    }

    #endregion
}
