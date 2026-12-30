using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

#region 文案绑定与词典

/// <summary>
/// 界面文案绑定
/// - 按文案键更新同一对象上的 TMP 标签
/// </summary>
[DisallowMultipleComponent, RequireComponent(typeof(TMP_Text))]
public sealed class UiCaption : MonoBehaviour
{
    [Tooltip("对应 Resources/UI/words.json 中的文案键")]
    [SerializeField] private string key;
    /// <summary>每次显示时刷新文案</summary>
    private void OnEnable() => Refresh();
    /// <summary>用当前键对应的文本更新标签</summary>
    public void Refresh() => GetComponent<TMP_Text>().text = GameWords.Get(key);
}

/// <summary>
/// 界面词典
/// - 按需读取文案表并抽取加载提示
/// </summary>
public static class GameWords
{
    /// <summary>
    /// 文案条目
    /// - 保存一对文案键和显示文本
    /// </summary>
    [Serializable] private class Row
    {
        /// <summary>唯一键与对应文本</summary>
        public string key = null, value = null;
    }
    /// <summary>
    /// 文案目录
    /// - 承接 JSON 根节点的条目数组
    /// </summary>
    [Serializable] private class Catalog
    {
        /// <summary>按文件顺序读取的条目</summary>
        public Row[] entries = null;
    }
    /// <summary>当前运行期的文案索引</summary>
    private static Dictionary<string,string> values;

    /// <summary>重新进入运行时清空静态索引</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => values = null;

    /// <summary>从连续编号的提示中随机抽取一条</summary>
    /// <returns>抽中的提示，未配置时为空串</returns>
    public static string RandomTip()
    {
        Get("tip0");
        int count = 0;
        while (values.ContainsKey("tip" + count)) count++;
        return count > 0 ? Get("tip" + UnityEngine.Random.Range(0, count)) : "";
    }

    /// <summary>首次访问时建立词典并查找文本</summary>
    /// <param name="key">文案键</param>
    /// <returns>匹配的文案，缺失时返回键名</returns>
    public static string Get(string key)
    {
        if (values == null)
        {
            values = new Dictionary<string, string>(StringComparer.Ordinal);
            var source = Resources.Load<TextAsset>("UI/words");
            foreach (var row in JsonUtility.FromJson<Catalog>(source.text).entries)
                values.Add(row.key, row.value);
        }
        return values.TryGetValue(key, out var value) ? value : key;
    }
}

#endregion
