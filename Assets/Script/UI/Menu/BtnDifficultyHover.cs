using UnityEngine.EventSystems;
using TMPro;
using UnityEngine;

/// <summary>
/// 难度按钮悬停类
/// - 响应指针进出，更新难度说明文本、颜色及悬停音效。
/// </summary>
public class BtnDifficultyHover : MonoBehaviour , IPointerEnterHandler, IPointerExitHandler
{
    #region 配置与运行状态

    [Tooltip("响应悬停状态变化的文本组件。")]
    [SerializeField] private TextMeshProUGUI text;

    [Tooltip("难度说明编号：1 简单、2 普通、3 困难。")]
    [SerializeField] private int level = 0;

    #endregion

    #region 难度说明反馈

    /// <summary>
    /// 播放悬停音效，并按配置的等级显示难度说明及对应颜色。
    /// </summary>
    /// <param name="eventData">事件系统提供的指针信息，本方法不读取其中的字段。</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        AudioManager.Instance.PlaySound("button_hover");
        switch (level)
        {
            //简单按钮文本设置
            case 1:
                text.SetText(MenuDifficultyWindow.GetDescription((GameDifficultyLevel)(level - 1)));
                text.color = new Color(0.1f, 0.92f, 0.25f, 1);
                break;

            //普通按钮文本设置
            case 2:
                text.SetText(MenuDifficultyWindow.GetDescription((GameDifficultyLevel)(level - 1)));
                text.color = new Color(0.25f, 0.72f, 0.72f, 1);
                break;

            //困难按钮文本设置
            case 3:
                text.SetText(MenuDifficultyWindow.GetDescription((GameDifficultyLevel)(level - 1)));
                text.color = new Color(0.54f, 0, 0, 1);
                break;

            default:
                Debug.Log("难度等级序列号未知");
                break;
        }
    }

    /// <summary>
    /// 指针离开时清空难度说明文本。
    /// </summary>
    /// <param name="eventData">事件系统提供的指针信息，本方法不读取其中的字段。</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (text != null)
            text.SetText(MenuDifficultyWindow.GetDescription((GameDifficultyLevel)(level - 1)));
    }

    #endregion
}
