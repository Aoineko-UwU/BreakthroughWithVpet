using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 音频管理器
/// - 统一管理屏幕音效、世界音效、双声部音乐过渡和用户音量。
/// </summary>
public class AudioManager : Singleton<AudioManager>
{
    #region 场景配置与用户音量

    protected override bool PersistAcrossScenes => true;

    [Header("Audio Source Pools")]
    [Tooltip("播放界面、对白和主角反馈的二维音源，不能与空间音源重复。")]
    [SerializeField] private List<AudioSource> audioSourcePool;
    [Tooltip("播放场景音效的三维音源，每个音源需要独立的变换。")]
    [SerializeField] private List<AudioSource> audioSources3DPool;
    [Tooltip("三维音效保持原音量的距离，包含相机与玩法平面之间的 10 个世界单位。")]
    [SerializeField, Min(0.1f)] private float nearDistance = 10.5f;
    [Tooltip("三维音效线性衰减到静音的距离，单位为世界单位。")]
    [SerializeField, Min(1f)] private float farDistance = 24f;

    [Header("Background Music")]
    [Tooltip("跨场景音乐音源。初始化时在同一物体上补充交叉淡化所需的第二路。")]
    [SerializeField] private AudioSource bgmAudioSource;
    [Tooltip("场景或菜单切曲时两首音乐重叠的时间，单位为秒。")]
    [SerializeField, Min(.01f)] private float crossfadeSeconds = .65f;

    private SoundVoicePool screen, world;
    private MusicPlayer music;
    private bool leaving, applicationPaused;
    private float bgmVolume, sfxVolume, bgmMultiplier = 1f;

    /// <summary>读取用户音乐音量。</summary>
    /// <returns>不含过渡和临时倍率的音量。</returns>
    public float GetCurrentBgmVolume() => bgmVolume;

    /// <summary>读取用户音效音量。</summary>
    /// <returns>二维与三维音效共用的音量。</returns>
    public float GetCurrentSfxVolume() => sfxVolume;

    #endregion

    #region 初始化与场景交接

    /// <summary>预先配置固定声部。默认 32 路混音中保留两路音乐，其余分给屏幕与世界音效。</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Volume.Music", .5f));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Volume.Effects", .5f));
        var assets = AddressableManager.GetOrCreate(gameObject);
        int budget = Mathf.Max(0, AudioSettings.GetConfiguration().numRealVoices - 2);
        int screenCount = Mathf.Min(audioSourcePool.Count, Mathf.RoundToInt(budget * .4f));
        var used = new HashSet<AudioSource> { bgmAudioSource };
        float far = Mathf.Max(nearDistance + .1f, farDistance);
        screen = new SoundVoicePool(audioSourcePool, screenCount, used, assets, sfxVolume, false, nearDistance, far);
        world = new SoundVoicePool(audioSources3DPool, budget - screenCount, used, assets, sfxVolume, true, nearDistance, far);
        music = new MusicPlayer(bgmAudioSource, assets, bgmVolume);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>在下一场景的 Start 之前重新接受播放请求。</summary>
    /// <param name="scene">已激活的场景。</param>
    /// <param name="mode">场景加载方式。</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) leaving = false;
    }

    /// <summary>停止旧场景音效并取消等待中的请求，音乐保留到新场景切曲。</summary>
    public void EndScene()
    {
        leaving = true;
        screen.Stop();
        world.Stop();
        music.LeaveScene();
    }

    /// <summary>系统暂停时不回收声部，也不推进音乐。</summary>
    /// <param name="paused">应用是否处于暂停状态。</param>
    private void OnApplicationPause(bool paused) => applicationPaused = paused;

    /// <summary>集中更新声部和音乐，避免每次播放分配临时列表或启动协程。</summary>
    private void Update()
    {
        if (applicationPaused || AudioListener.pause || music == null) return;
        music.Tick();
        if (leaving) return;
        screen.Tick();
        world.Tick();
    }

    /// <summary>解除场景回调，归还仍在播放或淡出的曲目。</summary>
    protected override void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        music?.Clear();
        base.OnDestroy();
    }

    #endregion

    #region 音效

    /// <summary>播放不受相机移动和距离影响的音效。</summary>
    /// <param name="address">音效地址。</param>
    public void PlaySound(string address)
    {
        if (!leaving) screen.Play(address, default);
    }

    /// <summary>停止二维音效并取消同地址待播请求。</summary>
    /// <param name="address">音效地址。</param>
    public void StopSound(string address)
    {
        if (!string.IsNullOrEmpty(address)) screen.Stop(address);
    }

    /// <summary>在事件发生的位置播放空间音效。</summary>
    /// <param name="address">音效地址。</param>
    /// <param name="position">世界坐标。</param>
    public void PlaySound3D(string address, Vector3 position)
    {
        if (!leaving) world.Play(address, position);
    }

    /// <summary>播放跟随物体移动的空间音效，目标失活时自动停止。</summary>
    /// <param name="address">音效地址。</param>
    /// <param name="owner">发声物体。</param>
    public void PlaySound3D(string address, Transform owner)
    {
        if (!leaving && owner) world.Play(address, owner.position, owner);
    }

    /// <summary>停止指定地址的空间音效和待播请求。</summary>
    /// <param name="address">音效地址。</param>
    public void StopSound3D(string address) => StopSound3D(address, null);

    /// <summary>只停止指定物体的跟随音效，其他同名音源继续播放。</summary>
    /// <param name="address">音效地址。</param>
    /// <param name="owner">需要停止的发声物体，传空时停止所有同名音源。</param>
    public void StopSound3D(string address, Transform owner)
    {
        if (!string.IsNullOrEmpty(address)) world.Stop(address, owner);
    }

    #endregion

    #region 音乐与设置

    /// <summary>交叉淡入标题歌单的下一首。</summary>
    public void PlayMenuMusic()
    {
        if (!leaving) music.PlayMenu(crossfadeSeconds);
    }

    /// <summary>交叉淡入指定单曲并循环播放。</summary>
    /// <param name="address">曲目地址。</param>
    public void PlayBGM(string address) => PlayBGM(address, crossfadeSeconds);

    /// <summary>按演出时长交叉淡入指定单曲并循环播放。</summary>
    /// <param name="address">曲目地址。</param>
    /// <param name="seconds">过渡秒数。</param>
    public void PlayBGM(string address, float seconds)
    {
        if (!leaving) music.Request(address, seconds, true);
    }

    /// <summary>判断指定曲目是否仍为最近的播放目标，供延迟结束的演出检查。</summary>
    /// <param name="address">目标音乐地址。</param>
    /// <returns>该曲目正在等待或播放且未开始退场时为真。</returns>
    public bool IsMusicTarget(string address) => !leaving && music.IsTarget(address);

    /// <summary>播放一次结算音乐，音量跟随音乐设置。</summary>
    /// <param name="address">结算曲地址。</param>
    public void PlayMusicOnce(string address)
    {
        if (!leaving) music.Request(address, .1f, false);
    }

    /// <summary>结算特写期间柔和地停止音乐。</summary>
    public void FadeOutBGM()
    {
        if (!leaving) music.FadeOut(crossfadeSeconds);
    }

    /// <summary>立即清空两路音乐，普通切曲无需提前调用。</summary>
    public void ClearBGM()
    {
        music.Clear();
        AdjustBGMVolume(1f);
    }

    /// <summary>调整临时增益，不覆盖用户设置。</summary>
    /// <param name="volumeMultiplier">零到一之间的倍率。</param>
    public void AdjustBGMVolume(float volumeMultiplier)
    {
        bgmMultiplier = Mathf.Clamp01(volumeMultiplier);
        music.SetVolume(bgmVolume * bgmMultiplier);
    }

    /// <summary>同时暂停或继续两路音乐和交叉淡化。</summary>
    /// <param name="isPause">是否暂停。</param>
    public void PauseOrContinueBGM(bool isPause) => music.Pause(isPause);

    /// <summary>保存音乐音量并立即同步两路音乐。</summary>
    /// <param name="volume">零到一之间的音量。</param>
    public void SetBgmVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        music.SetVolume(bgmVolume * bgmMultiplier);
        PlayerPrefs.SetFloat("Volume.Music", bgmVolume);
    }

    /// <summary>保存音效音量并同步二维、三维声部。</summary>
    /// <param name="volume">零到一之间的音量。</param>
    public void SetSfxVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        screen.SetVolume(sfxVolume);
        world.SetVolume(sfxVolume);
        PlayerPrefs.SetFloat("Volume.Effects", sfxVolume);
    }

    #endregion
}
