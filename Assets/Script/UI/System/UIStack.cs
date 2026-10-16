using System.Collections.Generic;

/// <summary>
/// UI窗口栈
/// - 按打开顺序保存同一层级的窗口，支持稳定地关闭当前栈顶。
/// </summary>
internal sealed class UIStack
{
    #region 栈数据

    /// <summary>按底部到顶部顺序保存窗口。</summary>
    private readonly List<UIWindow> windows = new();

    /// <summary>当前栈内窗口数量。</summary>
    public int Count => windows.Count;

    #endregion

    #region 栈操作

    /// <summary>将窗口置于当前层级栈顶。</summary>
    /// <param name="window">需要入栈的窗口。</param>
    public void Push(UIWindow window)
    {
        if (window == null)
            return;

        Remove(window);
        windows.Add(window);
    }

    /// <summary>从当前栈移除指定窗口。</summary>
    /// <param name="window">需要移除的窗口。</param>
    /// <returns>窗口存在并成功移除时为true。</returns>
    public bool Remove(UIWindow window)
    {
        return window != null && windows.Remove(window);
    }

    /// <summary>从栈顶开始查找可关闭的窗口。</summary>
    /// <returns>最靠近栈顶且处于打开状态的窗口；不存在时返回null。</returns>
    public UIWindow PeekOpen()
    {
        for (int index = windows.Count - 1; index >= 0; index--)
        {
            UIWindow window = windows[index];
            if (window != null && window.State == UIWindowState.Open)
                return window;
        }

        return null;
    }

    /// <summary>清理已经销毁或已关闭的窗口引用。</summary>
    public void RemoveInvalid()
    {
        windows.RemoveAll(window => window == null || window.State == UIWindowState.Closed);
    }

    #endregion
}
