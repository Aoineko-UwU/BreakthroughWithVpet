using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 双音源音乐播放器
/// - 新曲准备好后才交叉淡化，保留淡出曲的资源直到音源停止。
/// </summary>
internal sealed class MusicPlayer
{
    #region 播放状态

    /// <summary>
    /// 音乐声部
    /// - 将播放位置、音量包络和资源引用绑定在同一个音源上。
    /// </summary>
    private sealed class Track
    {
        public readonly AudioSource Source;
        public string Key;
        public AsyncOperationHandle Handle;
        public float Gain, StartGain;

        /// <summary>音乐始终使用无空间衰减的高优先级声部。</summary>
        /// <param name="source">专用音乐音源。</param>
        public Track(AudioSource source)
        {
            Source = source;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 0;
            Stop();
        }

        /// <summary>先断开音源，再归还该声部持有的额外引用。</summary>
        public void Stop()
        {
            if (Source)
            {
                Source.Stop();
                Source.clip = null;
                Source.volume = 0f;
            }
            if (Handle.IsValid()) Addressables.Release(Handle);
            Handle = default;
            Key = null;
            Gain = 0f;
        }
    }

    private readonly AddressableManager assets;
    private readonly System.Random random = new();
    private readonly List<string> remaining = new(SceneContent.MenuPlaylist.Count);
    private Track current, previous;
    private string lastMenuTrack, pending;
    private bool menu, pendingMenu, pendingLoop, paused, fadingOut;
    private float volume, duration, progress = 1f, pendingSeconds;
    private const float MenuOverlap = 1.25f;

    /// <summary>复用场景音乐音源，在相同宿主上一次性补齐另一个声部。</summary>
    /// <param name="source">原场景绑定的音乐音源。</param>
    /// <param name="manager">已初始化的资源管理器。</param>
    /// <param name="initialVolume">用户音乐音量。</param>
    public MusicPlayer(AudioSource source, AddressableManager manager, float initialVolume)
    {
        assets = manager;
        volume = initialVolume;
        current = new Track(source);
        var second = source.gameObject.AddComponent<AudioSource>();
        second.outputAudioMixerGroup = source.outputAudioMixerGroup;
        previous = new Track(second);
    }

    #endregion

    #region 选曲与交接

    /// <summary>独立随机抽取本轮未播放过的标题曲，跨轮避开上一首。</summary>
    /// <param name="seconds">交叉淡化秒数。</param>
    public void PlayMenu(float seconds)
    {
        if (remaining.Count == 0) remaining.AddRange(SceneContent.MenuPlaylist);
        int index = random.Next(remaining.Count);
        if (remaining.Count > 1 && remaining[index] == lastMenuTrack)
            index = (index + 1 + random.Next(remaining.Count - 1)) % remaining.Count;
        Request(remaining[index], seconds, false, true);
    }

    /// <summary>只保留最后一个目标，重复请求当前单曲时保留播放位置。</summary>
    /// <param name="key">目标资源地址。</param>
    /// <param name="seconds">过渡秒数。</param>
    /// <param name="loop">是否由音源单曲循环。</param>
    /// <param name="playlist">是否属于标题轮播。</param>
    public void Request(string key, float seconds, bool loop, bool playlist = false)
    {
        if (string.IsNullOrEmpty(key)) return;
        pending = key;
        pendingSeconds = Mathf.Max(.01f, seconds);
        pendingLoop = loop;
        pendingMenu = playlist;
        assets.RequestAudio(key);
        if (!paused) TrySwitch();
    }

    /// <summary>确认演出音乐没有被更晚的请求或结算淡出取代。</summary>
    /// <param name="key">待检查的音乐地址。</param>
    /// <returns>最近一次请求仍然指向该曲目时为真。</returns>
    public bool IsTarget(string key) => !string.IsNullOrEmpty(key) &&
        (pending != null ? pending == key : !fadingOut && current.Key == key);

    /// <summary>反向切换时接着旧曲播放，连点第三首时先快速收完上一段过渡。</summary>
    private void TrySwitch()
    {
        if (!assets.ResolveAudio(pending, out var clip)) return;
        if (!clip)
        {
            pending = null;
            return;
        }

        bool continuing = current.Key == pending && current.Source.isPlaying && !fadingOut;
        if (current.Key != pending && previous.Key != pending && previous.Key != null)
        {
            duration = Mathf.Min(duration, .1f);
            return;
        }

        if (current.Key != pending)
            (current, previous) = (previous, current);
        if (current.Key != pending || !current.Source.isPlaying)
        {
            current.Stop();
            current.Key = pending;
            current.Handle = assets.RetainMusic(pending);
            current.Source.clip = clip;
            current.Source.loop = pendingLoop;
            current.Source.Play();
        }
        else current.Source.loop = pendingLoop;
        menu = pendingMenu;
        if (menu)
        {
            lastMenuTrack = pending;
            remaining.Remove(pending);
        }
        pending = null;
        if (!continuing) BeginFade(pendingSeconds, false);
    }

    /// <summary>撤销尚未开始的请求，加载画面期间让原曲继续响到下一场接管。</summary>
    public void LeaveScene()
    {
        pending = null;
        menu = false;
        Pause(false);
    }

    #endregion

    #region 混合、暂停与释放

    /// <summary>从当前两路的实际增益开始过渡，避免中途反向时音量跳变。</summary>
    /// <param name="seconds">过渡秒数。</param>
    /// <param name="stop">为真时两路一起淡出。</param>
    private void BeginFade(float seconds, bool stop)
    {
        current.StartGain = current.Gain;
        previous.StartGain = previous.Gain;
        duration = Mathf.Max(.01f, seconds);
        progress = 0f;
        fadingOut = stop;
    }

    /// <summary>结算演出前淡出关卡音乐，取消尚未开始的切曲。</summary>
    /// <param name="seconds">淡出秒数。</param>
    public void FadeOut(float seconds)
    {
        pending = null;
        menu = false;
        BeginFade(seconds, true);
    }

    /// <summary>用独立于玩法暂停的时间更新两路等功率淡化和菜单轮播。</summary>
    public void Tick()
    {
        if (paused) return;
        if (pending != null) TrySwitch();
        if (progress < 1f)
        {
            // 限制激活场景时单帧推进量，避免长帧把整个淡化跳过。
            progress = Mathf.Min(1f, progress + Mathf.Min(Time.unscaledDeltaTime, .05f) / duration);
            float fade = Mathf.Cos(progress * Mathf.PI * .5f);
            previous.Gain = previous.StartGain * fade;
            current.Gain = fadingOut ? current.StartGain * fade :
                Mathf.Sqrt(1f - (1f - current.StartGain * current.StartGain) * fade * fade);
            if (progress >= 1f)
            {
                previous.Stop();
                if (fadingOut) current.Stop();
                fadingOut = false;
            }
            SetVolume(volume);
        }
        if (progress < 1f || pending != null || current.Key == null) return;
        if (menu)
        {
            if (!current.Source.isPlaying || current.Source.clip.length - current.Source.time <= MenuOverlap)
                PlayMenu(MenuOverlap);
        }
        else if (!current.Source.loop && !current.Source.isPlaying)
        {
            // 结算面板可能停留很久，单次音乐播完即可归还声部引用。
            current.Stop();
        }
    }

    /// <summary>调节总音量时保留两路相对增益。</summary>
    /// <param name="value">用户音量与临时音量倍率的乘积。</param>
    public void SetVolume(float value)
    {
        volume = value;
        current.Source.volume = volume * current.Gain;
        previous.Source.volume = volume * previous.Gain;
    }

    /// <summary>同时暂停或恢复两路播放位置与过渡。</summary>
    /// <param name="value">是否暂停音乐。</param>
    public void Pause(bool value)
    {
        if (paused == value) return;
        paused = value;
        if (paused)
        {
            current.Source.Pause();
            previous.Source.Pause();
        }
        else
        {
            current.Source.UnPause();
            previous.Source.UnPause();
        }
    }

    /// <summary>立即停止并释放两路，清除暂停和待播状态。</summary>
    public void Clear()
    {
        pending = null;
        menu = fadingOut = paused = false;
        progress = 1f;
        current.Stop();
        previous.Stop();
    }

    #endregion
}
