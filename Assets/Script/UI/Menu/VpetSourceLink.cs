using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 桌宠动画来源链接
/// - 只响应关于页里的原作署名，鼠标和触屏共用同一点击区域
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public sealed class VpetSourceLink : MonoBehaviour, IPointerClickHandler
{
    #region 原项目入口

    /// <summary>仅在点击原项目链接时打开固定地址，文案不能指定其他访问目标。</summary>
    /// <param name="eventData">包含点击位置与当前画布相机的指针事件。</param>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        TMP_Text caption = GetComponent<TMP_Text>();
        int index = TMP_TextUtilities.FindIntersectingLink(caption, eventData.position, eventData.pressEventCamera);
        if (index >= 0 && caption.textInfo.linkInfo[index].GetLinkID() == "vpet")
            Application.OpenURL("https://github.com/LorisYounger/VPet");
    }

    #endregion
}
