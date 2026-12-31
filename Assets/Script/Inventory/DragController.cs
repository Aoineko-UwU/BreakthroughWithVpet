using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 道具拖拽控制类
/// - 处理预览跟随、旋转、放置校验、珍珠投掷和取消拖拽。
/// </summary>
public class DragController : Singleton<DragController>
{
    #region 配置与运行状态

    /// <summary>当前创建或持有的半透明拖拽预览对象。</summary>
    private GameObject previewItem;
    /// <summary>记录实际来源，允许背包与道具栏存在同款道具</summary>
    private int sourceIndex;

    /// <summary>半透明物品精灵。</summary>
    private SpriteRenderer preItemSprite;

    /// <summary>当前拖动的物品数据。</summary>
    private ItemData currentItemData;

    /// <summary>场景中的物品栏管理器。</summary>
    private InventoryManager inv;

    /// <summary>用于交互或距离判断的桌宠对象。</summary>
    private GameObject vpet;

    /// <summary>场景中的物品栏格子缓存。</summary>
    private SlotUI[] slotUIs;

    #endregion

    #region 生命周期

    /// <summary>
    /// 注册单例；仅有效实例缓存桌宠、物品栏管理器和格子组件。
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        vpet = GameObject.FindGameObjectWithTag("Vpet");  //获取桌宠的游戏对象
        inv = FindObjectOfType<InventoryManager>(); //获取场景内的物品栏管理器
        slotUIs = FindObjectsOfType<SlotUI>(true);
    }

    /// <summary>
    /// 预览和放置仅在可操作的游戏帧中更新。
    /// </summary>
    void Update()
    {
        if (!previewItem || Time.timeScale == 0 || SceneTransit.Busy || Input.touchCount > 1) return;
        PreItemAndCheckKey();
    }

    #endregion

    #region 手势放置与中断

    /// <summary>松手时优先存放，拖入其他界面不会向场景投放</summary>
    /// <param name="index">最初按住的格子</param>
    /// <param name="eventData">松手位置和按键</param>
    public void Drop(int index, PointerEventData eventData)
    {
        if (!isSelected || index != sourceIndex || eventData.button != PointerEventData.InputButton.Left) return;
        var point = eventData.position;
        if (!GameViewport.Contains(point) || Time.timeScale == 0 || SceneTransit.Busy ||
            !GameManager.Instance.isAllowPlayerControl || Input.touchCount > 1 ||
            (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Canceled))
        {
            CancelDrag();
            return;
        }
        foreach (var slot in slotUIs)
        {
            if (!slot.isActiveAndEnabled || !RectTransformUtility.RectangleContainsScreenPoint(
                    (RectTransform)slot.transform, point, eventData.pressEventCamera)) continue;
            if (inv.At(index) == currentItemData && inv.Move(index, slot.index))
                AudioManager.Instance.PlaySound("pickItem");
            CancelDrag();
            return;
        }
        if (OverUI(point)) { CancelDrag(); return; }
        var world = Camera.main.ScreenToWorldPoint(point);
        previewItem.transform.position = new Vector3(world.x, world.y, 0);
        Physics2D.SyncTransforms();
        CheckPlaceItem();
        TryPlaceItem();
    }

    /// <summary>应用切到后台时放弃本次拖动</summary>
    /// <param name="focus">是否仍拥有焦点</param>
    private void OnApplicationFocus(bool focus)
    {
        if (!focus && isSelected) CancelDrag();
    }

    #endregion

    #region 拖拽预览与放置校验

    [Tooltip("是否有物品已被选中。")]
    public bool isSelected = false;

    /// <summary>
    /// 登记新的预览对象和物品数据，并标记为正在拖拽。
    /// </summary>
    /// <param name="preview">已创建的预览对象；为空时忽略请求。</param>
    /// <param name="data">预览对应的物品数据；为空时忽略请求。</param>
    /// <param name="index">道具来源格</param>
    public void BeginDrag(GameObject preview, ItemData data, int index)
    {
        if (preview == null || data == null)
            return;

        sourceIndex = index;
        previewItem = preview;                                      //获取预览道具GameObject
        currentItemData = data;                                     //获取预览道具的道具数据
        preItemSprite = previewItem.GetComponent<SpriteRenderer>(); //获取预览道具的精灵渲染
        isSelected = true;                                          //标志为已有物品被选中
    }

    /// <summary>
    /// 让预览跟随鼠标，并处理左键放置、右键取消与滚轮旋转。
    /// </summary>
    private void PreItemAndCheckKey()
    {
        //为空检查
        if (previewItem != null)
        {
            bool inside = GameViewport.Contains(Input.mousePosition);
            preItemSprite.enabled = inside;
            if (!inside) return;
            bool place = Input.GetMouseButtonDown(0);
            if (place && OverUI(Input.mousePosition)) return;
            // 手机上按下的位置可能与上一帧预览完全不同，按实际落点重新验碰。
            Vector3 point = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            previewItem.transform.position = new Vector3(point.x, point.y, 0f);
            if (place) Physics2D.SyncTransforms();
            CheckPlaceItem();
            if (place)
            {
                if (GameManager.Instance.isAllowPlayerControl) TryPlaceItem();
                else CancelDrag();
                return;
            }

            // 判断是否点击右键取消
            if (Input.GetMouseButtonDown(1)) // 右键点击取消
            {
                CancelDrag();
                if (GameManager.Instance.isAllowPlayerControl)
                    AudioManager.Instance.PlaySound("slot_cancel");
            }

            //检测鼠标滚轮，旋转预览物品
            float scrollInput = Input.GetAxis("Mouse ScrollWheel");  //获取鼠标滚轮输入
            if (scrollInput != 0 && previewItem != null && GameManager.Instance.isAllowPlayerControl)  // 如果滚轮有移动
            {
                float rotationAmount = scrollInput > 0 ? 15f : -15f;            // 正向滚动绕 Z 轴增加角度，反向滚动减少角度。
                previewItem.transform.Rotate(Vector3.forward, rotationAmount);  //按Z轴旋转物品
            }
        }
    }

    /// <summary>是否允许放置道具。</summary>
    private bool isAllowPlaceItem = false;
    /// <summary>重叠检测结果缓冲区</summary>
    private readonly Collider2D[] overlaps = new Collider2D[10];
    /// <summary>射线检测结果缓冲区</summary>
    private readonly List<RaycastResult> hits = new();

    /// <summary>检查屏幕位置是否命中界面</summary>
    /// <param name="position">指针屏幕坐标</param>
    /// <returns>命中界面时返回真</returns>
    private bool OverUI(Vector2 position)
    {
        var events = EventSystem.current;
        if (!events) return false;
        var pointer = new PointerEventData(events) { position = position };
        events.RaycastAll(pointer, hits);
        return hits.Exists(hit => hit.module is UnityEngine.UI.GraphicRaycaster);
    }

    /// <summary>当前选中物是否允许旋转</summary>
    public bool CanRotate => isSelected && currentItemData != null && currentItemData.placement == ItemPlacement.Place;

    /// <summary>按放置规则旋转选中物</summary>
    public void RotateSelection()
    {
        if (CanRotate && previewItem && Time.timeScale > 0)
            previewItem.transform.Rotate(Vector3.forward, 15);
    }

    /// <summary>取消当前选择及放置预览</summary>
    public void CancelSelection()
    {
        if (!isSelected) return;
        CancelDrag();
        AudioManager.Instance.PlaySound("slot_cancel");
    }

    /// <summary>
    /// 对放置类预览做非触发碰撞体重叠检测并着色，投掷类跳过放置检测。
    /// </summary>
    private void CheckPlaceItem()
    {
        isAllowPlaceItem = false;

        //为空判断
        if (previewItem != null && currentItemData != null)
        {
            //仅当物品为放置类物品时执行放置允许判断
            if (currentItemData.placement == ItemPlacement.Place)
            {
                PolygonCollider2D collider = previewItem.GetComponent<PolygonCollider2D>();     //获取previewItem碰撞箱

                //为空检查
                if (collider != null && preItemSprite != null)
                {
                    ContactFilter2D filter = new ContactFilter2D();     //准备一个 ContactFilter2D
                    filter.useTriggers = false;                         // 排除其他触发器，只检查实体碰撞体。

                    //执行重叠检测
                    int hitCount = collider.OverlapCollider(filter, overlaps);

                    //如果有碰撞体，设置为不能放置，并更改渲染颜色
                    if (hitCount > 0)
                    {
                        isAllowPlaceItem = false;
                        preItemSprite.color = new Color(1, 0, 0, 0.8f);
                    }
                    else
                    {
                        isAllowPlaceItem = true;
                        preItemSprite.color = new Color(0, 1, 0, 0.5f);
                    }
                }
            }
            //否则默认允许放置
            else
            {
                isAllowPlaceItem = true;
            }
        }
    }

    #endregion

    #region 实体放置与拖拽清理

    /// <summary>珍珠发射力度。</summary>
    private float throwForce = 6f;

    /// <summary>
    /// 验证预览和物品栏来源后，按缓存的许可放置物品或投掷珍珠，成功后移除条目并清理预览。
    /// </summary>
    private void TryPlaceItem()
    {
        if (inv == null || currentItemData == null || previewItem == null)
        {
            CancelDrag();
            return;
        }

        int itemIndex = inv.At(sourceIndex) == currentItemData ? sourceIndex : -1;
        if (itemIndex < 0)
        {
            CancelDrag();
            return;
        }

        if (isAllowPlaceItem)
        {
            if (currentItemData.placement == ItemPlacement.Place)
            {
                // 创建物品的场景实例
                Quaternion itemRotation = previewItem.transform.rotation;   //获取当前预览物品的旋转值
                var source = currentItemData.prefab;
                var prefab = source.TryGetComponent<IPoolLifecycle>(out _)
                    ? ObjectPoolManager.GetOrCreate().Spawn(source, previewItem.transform.position, itemRotation)
                    : Instantiate(source, previewItem.transform.position, itemRotation);
                if (prefab.TryGetComponent<Item_Block_bomb>(out var bomb) && GameManager.Instance)
                    bomb.BindAccessories(GameManager.Instance.Accessories);
                prefab.transform.localScale = new Vector2(currentItemData.entityScale, currentItemData.entityScale);    //更新缩放值
                                                                                                                        //执行物品栏删除并清除预览实例
                inv.RemoveAt(itemIndex);
                AudioManager.Instance.PlaySound("place_confirm");
                CancelDrag();
            }
            //若为传送珍珠
            else if (currentItemData.placement == ItemPlacement.Throw)
            {
                //处理点击投掷效果
                Vector3 mouseWorldPosition = previewItem.transform.position;   //获取鼠标坐标
                mouseWorldPosition.z = 0;  // 保证z轴为0

                Vector2 dir = (mouseWorldPosition - vpet.transform.position).normalized;    // 计算从Vpet到鼠标的方向
                GameObject thrownItem = Instantiate(currentItemData.prefab, vpet.transform.position, Quaternion.identity);  //生成
                thrownItem.transform.localScale = new Vector2(currentItemData.entityScale, currentItemData.entityScale);    //更新缩放值
                thrownItem.GetComponent<Rigidbody2D>().AddForce(dir * throwForce, ForceMode2D.Impulse);     //投掷力给予

                //其他处理
                inv.RemoveAt(itemIndex);
                AudioManager.Instance.PlaySound("throw");
                CancelDrag();
            }

        }
        else
        {
            AudioManager.Instance.PlaySound("place_forbid");
        }
    }

    /// <summary>
    /// 销毁预览，清除拖拽引用及许可标记，并隐藏所有格子的选中框。
    /// </summary>
    private void CancelDrag()
    {
        Destroy(previewItem);   //销毁预览物品
        previewItem = null;     //清除预览物体引用
        preItemSprite = null;   //清除精灵引用
        currentItemData = null; //清除当前物品数据
        isSelected = false;     //标志为无物品选中
        isAllowPlaceItem = false;

        //将Slot的选中框隐藏
        foreach (SlotUI slot in slotUIs)
        {
            slot.SetActiveOfSelectedFrame(false);
        }

    }

    #endregion
}
