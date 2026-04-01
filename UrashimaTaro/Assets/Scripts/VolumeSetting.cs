using UnityEngine;
using UnityEngine.UI;

public class VolumeSlider : MonoBehaviour
{
    [Header("スライダー")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider seSlider;

    [Header("SEプレビュー間隔（秒）")]
    [SerializeField] private float sePreviewInterval = 0.15f;

    private float lastSEPreviewTime = -1f;
    private bool initialized = false;

    private void Start()
    {
        // BGMスライダー設定
        if (bgmSlider != null)
        {
            bgmSlider.minValue = 0f;
            bgmSlider.maxValue = 1f;
            bgmSlider.wholeNumbers = false;

            if (AudioManager.Instance != null)
            {
                bgmSlider.value = AudioManager.Instance.GetBGMVolume();
            }

            bgmSlider.onValueChanged.RemoveAllListeners();
            bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        }

        // SEスライダー設定
        if (seSlider != null)
        {
            seSlider.minValue = 0f;
            seSlider.maxValue = 1f;
            seSlider.wholeNumbers = false;

            if (AudioManager.Instance != null)
            {
                seSlider.value = AudioManager.Instance.GetSEVolume();
            }

            seSlider.onValueChanged.RemoveAllListeners();
            seSlider.onValueChanged.AddListener(SetSEVolume);
        }

        initialized = true;
    }

    public void SetBGMVolume(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetBGMVolume(value);
        }
    }

    public void SetSEVolume(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSEVolume(value);

            if (initialized && Time.unscaledTime - lastSEPreviewTime >= sePreviewInterval)
            {
                lastSEPreviewTime = Time.unscaledTime;
                AudioManager.Instance.PlayPageTurnSE();
            }
        }
    }
}