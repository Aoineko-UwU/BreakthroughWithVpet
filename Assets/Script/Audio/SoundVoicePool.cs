using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 短音效声部池
/// - 在固定预算内复用场景音源，合并密集的同类事件，按优先级保留重要反馈。
/// </summary>
internal sealed class SoundVoicePool
{
    #region 音源与声部

    /// <summary>
    /// 单个音效声部
    /// - 加载期间也占用一个名额，停止时一并取消等待。
    /// </summary>
    private sealed class Voice
    {
        public AudioSource Source;
        public string Key;
        public Transform Follow;
        public Vector3 Position;
        public float RequestedAt;
        public int Priority;
        public bool Pending;

        /// <summary>解绑播放片段与跟随目标，允许下一次请求复用。</summary>
        public void Reset()
        {
            Source.Stop();
            Source.clip = null;
            Key = null;
            Follow = null;
            Pending = false;
        }
    }

    /// <summary>打字声在繁忙时优先让出声部，等待时间也短于一般音效。</summary>
    private const int TypePriority = 208;
    private readonly Voice[] voices;
    private readonly AddressableManager assets;
    private readonly bool spatial;
    private readonly float maxDistanceSquared;
    private Transform listener;

    /// <summary>统一配置不同启动场景提供的音源，只在初始化时分配声部。</summary>
    /// <param name="sources">已在场景中绑定的音源。</param>
    /// <param name="budget">该池允许同时使用的最大声部数。</param>
    /// <param name="used">音乐和其他池已占用的音源，防止重复绑定。</param>
    /// <param name="manager">负责缓存和释放片段的资源管理器。</param>
    /// <param name="volume">设置中的音效音量。</param>
    /// <param name="spatial">是否使用世界坐标与空间衰减。</param>
    /// <param name="near">开始衰减的距离，单位为世界单位。</param>
    /// <param name="far">静音距离，单位为世界单位。</param>
    public SoundVoicePool(List<AudioSource> sources, int budget, HashSet<AudioSource> used,
        AddressableManager manager, float volume, bool spatial, float near, float far)
    {
        assets = manager;
        this.spatial = spatial;
        maxDistanceSquared = far * far;
        var slots = new List<Voice>(budget);
        foreach (var source in sources)
        {
            if (!source || !used.Add(source)) continue;
            source.Stop();
            source.clip = null;
            source.playOnAwake = source.loop = false;
            source.dopplerLevel = 0f;
            source.spatialBlend = spatial ? 1f : 0f;
            source.panStereo = 0f;
            source.volume = volume;
            if (spatial)
            {
                // 主相机与玩法平面相距 10，中心区域应保持原音量。
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = near;
                source.maxDistance = far;
                source.spread = 0f;
            }
            if (slots.Count < budget) slots.Add(new Voice { Source = source });
        }
        voices = slots.ToArray();
    }

    #endregion

    #region 请求与抢占

    /// <summary>确定饱和时的保留顺序。数值越小越重要，与 Unity 音源优先级一致。</summary>
    /// <param name="key">短音效地址。</param>
    /// <returns>用于池内抢占和实际混音的优先级。</returns>
    private static int PriorityOf(string key) => key switch
    {
        "button_click" or "cat01" or "cat02" or "die" or "win" or "getHurt" or "setRespawnPoint" => 32,
        "bomb_explode" or "spring_active" or "place_confirm" or "place_forbid" or "pickItem" => 64,
        "ui_card" or "ui_back" => 64,
        "walk" or "swim" or "button_hover" or "Enemy_bear_walk" or "Enemy_frog_idle" or "Enemy_bat_wingbeat" => 192,
        "ui_type_01" or "ui_type_02" or "ui_type_03" => TypePriority,
        _ => 112
    };

    /// <summary>优先取空位，满池时只替换更低优先级或同级最早的声音。</summary>
    /// <param name="key">音效地址。</param>
    /// <param name="position">触发时的位置，二维池忽略此值。</param>
    /// <param name="follow">需要随物体移动的目标，定点音效为空。</param>
    public void Play(string key, Vector3 position, Transform follow = null)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (spatial)
        {
            if (!listener && Camera.main is Camera camera) listener = camera.transform;
            if (listener && (listener.position - position).sqrMagnitude >= maxDistanceSquared) return;
        }

        float now = Time.unscaledTime;
        int priority = PriorityOf(key);
        int copies = 0;
        Voice free = null, victim = null;
        foreach (var voice in voices)
        {
            if (voice.Key == null)
            {
                free ??= voice;
                continue;
            }
            if (voice.Key == key)
            {
                // 跟随声按实例去重。相邻炸弹要能分开熄灭引信，不能按距离合并。
                if (follow)
                {
                    if (voice.Follow == follow) return;
                }
                else if (ReferenceEquals(voice.Follow, null) && now - voice.RequestedAt < .035f &&
                    (!spatial || (voice.Position - position).sqrMagnitude < 1f)) return;
                if (++copies >= (spatial ? 4 : 2)) return;
            }
            if (voice.Priority < priority) continue;
            if (victim == null || voice.Priority > victim.Priority ||
                (voice.Priority == victim.Priority && voice.RequestedAt < victim.RequestedAt))
                victim = voice;
        }

        var slot = free ?? victim;
        if (slot == null) return;
        if (slot.Key != null) slot.Reset();
        slot.Key = key;
        slot.Priority = priority;
        slot.RequestedAt = now;
        slot.Follow = follow;
        slot.Position = position;
        slot.Pending = true;
        assets.RequestAudio(key);
        TryStart(slot);
    }

    /// <summary>片段准备好后才提交给音频线程，丢弃过晚的短音效。</summary>
    /// <param name="voice">仍在等待的声部。</param>
    private void TryStart(Voice voice)
    {
        // 错过字出现的时机就略过该音节，避免翻页后补响。
        float timeout = voice.Priority == TypePriority ? .06f : .3f;
        if (Time.unscaledTime - voice.RequestedAt > timeout)
        {
            voice.Reset();
            return;
        }
        if (!assets.ResolveAudio(voice.Key, out var clip)) return;
        if (!clip)
        {
            voice.Reset();
            return;
        }
        voice.Pending = false;
        var source = voice.Source;
        if (spatial) source.transform.position = voice.Position;
        source.priority = voice.Priority;
        source.clip = clip;
        source.Play();
    }

    #endregion

    #region 更新与回收

    /// <summary>每帧统一更新等待中的片段和移动音源，回收已播完的声部。</summary>
    public void Tick()
    {
        foreach (var voice in voices)
        {
            if (voice.Key == null) continue;
            if (!ReferenceEquals(voice.Follow, null))
            {
                if (!voice.Follow || !voice.Follow.gameObject.activeInHierarchy)
                {
                    voice.Reset();
                    continue;
                }
                voice.Position = voice.Follow.position;
                if (!voice.Pending) voice.Source.transform.position = voice.Position;
            }
            if (voice.Pending) TryStart(voice);
            else if (!voice.Source.isPlaying) voice.Reset();
        }
    }

    /// <summary>取消指定音效，包括尚未开始播放的请求。</summary>
    /// <param name="key">要停止的地址，空引用表示切场清空。</param>
    /// <param name="follow">只停止指定实例的跟随音源，空引用表示不限。</param>
    public void Stop(string key = null, Transform follow = null)
    {
        if (key == null) listener = null;
        foreach (var voice in voices)
            if (voice.Key != null && (key == null || voice.Key == key) && (ReferenceEquals(follow, null) || voice.Follow == follow))
                voice.Reset();
    }

    /// <summary>同步正在播放和空闲声部的音量。</summary>
    /// <param name="volume">零到一之间的音量。</param>
    public void SetVolume(float volume)
    {
        foreach (var voice in voices) voice.Source.volume = volume;
    }

    #endregion
}
