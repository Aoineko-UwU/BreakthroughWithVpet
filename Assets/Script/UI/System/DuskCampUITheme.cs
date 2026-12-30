using UnityEngine;

#region 共用配色

/// <summary>
/// 营地配色
/// - 为界面提供共用的文字和控件色值
/// </summary>
public static class CampColors
{
    /// <summary>浅底上的深色文字</summary>
    public static readonly Color32 Ink = new(54, 37, 55, 255);
    /// <summary>深底上的暖白文字</summary>
    public static readonly Color32 Cream = new(255, 241, 224, 255);
    /// <summary>主操作和强调色</summary>
    public static readonly Color32 Rose = new(255, 162, 177, 255);
    /// <summary>次级操作的底色</summary>
    public static readonly Color32 Raised = new(86, 70, 100, 255);
}

#endregion
