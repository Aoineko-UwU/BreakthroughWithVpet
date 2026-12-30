using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(TMP_Text))]
public sealed class UiCaption : MonoBehaviour
{
    [SerializeField] private string key;
    private void OnEnable() => Refresh();
    public void Refresh() => GetComponent<TMP_Text>().text = GameWords.Get(key);
}

public static class GameWords
{
    [Serializable] private class Row { public string key = null, value = null; }
    [Serializable] private class Catalog { public Row[] entries = null; }
    private static Dictionary<string,string> values;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => values = null;

    public static string RandomTip()
    {
        Get("tip0");
        int count = 0;
        while (values.ContainsKey("tip" + count)) count++;
        return count > 0 ? Get("tip" + UnityEngine.Random.Range(0, count)) : "";
    }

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
