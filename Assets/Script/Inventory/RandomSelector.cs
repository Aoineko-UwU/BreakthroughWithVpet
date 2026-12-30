using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 随机事件选择类
/// - 按预置权重抽取扭蛋事件编号。
/// </summary>
public class RandomSelector : Singleton<RandomSelector>
{
    #region 事件配置与权重表

    /// <summary>
    /// 随机事件配置类
    /// - 存储事件编号和相对抽取权重。
    /// </summary>
    [System.Serializable]
    private class RandomEvent
    {

        /// <summary>抽取成功时返回的事件编号。</summary>
        public int eventIndex;

        /// <summary>事件的相对抽取权重，不要求总和为一或一百。</summary>
        public float probability;
    }

    /// <summary>扭蛋随机事件组，每个条目使用相对权重。</summary>
    private List<RandomEvent> gachaEvent = new List<RandomEvent>()
    {
        //事件1： 生成数个可拾取的随机物品
        new RandomEvent() { eventIndex = 1, probability = 30f },
        //事件2： 生成数个随机怪物
        new RandomEvent() { eventIndex = 2, probability = 15f },
        //事件3： 生成数个炸弹
        new RandomEvent() { eventIndex = 3, probability = 15f },
        //事件4： 生成数个弹簧
        new RandomEvent() { eventIndex = 4, probability = 20f },
        //事件5： 生成数个石锥
        new RandomEvent() { eventIndex = 5, probability = 20f },
    };

    #endregion

    #region 按权重抽取

    /// <summary>
    /// 按事件组的相对权重抽取一个事件编号。
    /// </summary>
    /// <returns>扭蛋事件编号，配置为空时返回零</returns>
    public int DrawGacha()
    {
        var eventGroups = gachaEvent;
        if (eventGroups.Count >0)
        {
            // 累加所有事件的相对权重，无需将总和固定为一百。
            float totalProbability = 0f;
            foreach (var effect in eventGroups)
            {
                totalProbability += effect.probability;
            }

            // 生成一个随机数，范围从 0 到 totalProbability
            float randomValue = Random.Range(0f, totalProbability);

            // 根据随机数来选择效果
            foreach (var effect in eventGroups)
            {
                randomValue -= effect.probability;
                if (randomValue <= 0f)
                {
                    // 返回对应的效果参数
                    return effect.eventIndex;
                }
            }
        }

        // 如果没有触发，则返回0值
        return 0;

    }

    #endregion
}
