using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("AudioSource")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource seSource;

    [Header("デフォルトBGM")]
    [SerializeField] private AudioClip defaultBGM;

    [Header("ページ送りSE")]
    [SerializeField] private AudioClip pageTurnSE;

    [Header("文字クリックSE")]
    [SerializeField] private AudioClip wordFlipSE;

    [Header("文字バウンスSE")]
    [SerializeField] private AudioClip charBounceSE;

    private AudioClip currentBGM;

    private const string BGM_VOLUME_KEY = "BGMVolume";
    private const string SE_VOLUME_KEY = "SEVolume";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ApplySavedVolumes();
        }
        else
        {
            // 新しいシーン側の設定を既存Instanceに引き継ぐ（BGM再生はシーン側のApplyPageAudioに任せる）
            if (defaultBGM != null)
            {
                Instance.defaultBGM = defaultBGM;
            }
            else
            {
                Instance.defaultBGM = null;
            }

            if (pageTurnSE != null) Instance.pageTurnSE = pageTurnSE;
            if (wordFlipSE != null) Instance.wordFlipSE = wordFlipSE;
            if (charBounceSE != null) Instance.charBounceSE = charBounceSE;

            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (Instance == this && defaultBGM != null)
        {
            PlayBGM(defaultBGM);
        }
    }

    private void ApplySavedVolumes()
    {
        float bgmVolume = PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 0.8f);
        float seVolume = PlayerPrefs.GetFloat(SE_VOLUME_KEY, 0.8f);

        if (bgmSource != null) bgmSource.volume = bgmVolume;
        if (seSource != null) seSource.volume = seVolume;
    }

    public void SetBGMVolume(float value)
    {
        value = Mathf.Clamp01(value);

        if (bgmSource != null)
        {
            bgmSource.volume = value;
        }

        PlayerPrefs.SetFloat(BGM_VOLUME_KEY, value);
        PlayerPrefs.Save();
    }

    public float GetBGMVolume()
    {
        return PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 0.8f);
    }

    public void SetSEVolume(float value)
    {
        value = Mathf.Clamp01(value);

        if (seSource != null)
        {
            seSource.volume = value;
        }

        PlayerPrefs.SetFloat(SE_VOLUME_KEY, value);
        PlayerPrefs.Save();
    }

    public float GetSEVolume()
    {
        return PlayerPrefs.GetFloat(SE_VOLUME_KEY, 0.8f);
    }

    public void PlayBGM(AudioClip clip)
    {
        if (bgmSource == null) return;

        if (clip == null)
        {
            StopBGM();
            return;
        }

        if (currentBGM == clip && bgmSource.isPlaying)
            return;

        currentBGM = clip;
        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    public void PlayDefaultBGM()
    {
        PlayBGM(defaultBGM);
    }

    public void StopBGM()
    {
        if (bgmSource == null) return;

        bgmSource.Stop();
        bgmSource.clip = null;
        currentBGM = null;
    }

    public void PlaySE(AudioClip clip)
    {
        if (seSource == null || clip == null) return;
        seSource.PlayOneShot(clip);
    }

    public void PlayPageTurnSE()
    {
        PlaySE(pageTurnSE);
    }

    public void PlayWordFlipSE()
    {
        PlaySE(wordFlipSE);
    }

    public void PlayCharBounceSE()
    {
        PlaySE(charBounceSE);
    }
}