using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class TitleController : MonoBehaviour
{
    [Header("ページデータ一覧")]
    [SerializeField] private List<PageData> pages = new List<PageData>();

    [Header("UI参照")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private TMP_Text storyText;

    [Header("キャラ表示")]
    [SerializeField] private Transform characterParent;
    [SerializeField] private GameObject characterPrefab;
    [SerializeField] private Vector2 characterSize = new Vector2(500, 500);
    [SerializeField] private float characterSpacing = 250f;

    [Header("ボタン")]
    [SerializeField] private GameObject backButton;
    [SerializeField] private GameObject nextButton;

    [Header("タイトルに戻るボタン")]
    [SerializeField] private GameObject returnToTitleButton;

    [Header("サウンドウィンドウ")]
    [SerializeField] private GameObject soundWindow;

    [Header("文字反転アニメーション")]
    [SerializeField] private RectTransform overlayParent;
    [SerializeField] private TMP_Text flipTextPrefab;
    [SerializeField] private float flipDuration = 0.2f;

    [Header("非リンク文字タップ演出")]
    [SerializeField] private float bounceDuration = 0.15f;
    [SerializeField] private float bounceHeight = 15f;
    [SerializeField] private Color32 nonLinkTapColor = new Color32(190, 190, 190, 255);
    [SerializeField] private List<string> inactiveTexts = new List<string>();
    [SerializeField] private List<string> groupTexts = new List<string>();

    [Header("開始ページ番号")]
    [SerializeField] private int startPageIndex = 1;

    [Header("ゴールページ設定")]
    [SerializeField] private int goalPageIndex = 999;

    [Header("ゴール演出（白フェード）")]
    [SerializeField] private Image whiteFadeImage;
    [SerializeField] private float goalFadeDuration = 1.0f;

    [Header("ページごとの表示ボタン")]
    [SerializeField] private List<PageVisibleButtonData> pageVisibleButtons = new List<PageVisibleButtonData>();

    [System.Serializable]
    public class JumpPageBranchData
    {
        [Header("元のジャンプ先ページ番号")]
        public int originalPageIndex;

        [Header("分岐条件")]
        public List<FlagCondition> conditions = new List<FlagCondition>();

        [Header("条件一致時のジャンプ先ページ番号")]
        public int branchPageIndex;
    }

    [Header("ジャンプページのフラグ分岐")]
    [SerializeField] private List<JumpPageBranchData> jumpPageBranches = new List<JumpPageBranchData>();

    [System.Serializable]
    public class PageVisibleButtonData
    {
        [Header("表示を切り替えるボタン")]
        public GameObject buttonObject;

        [Header("このページ番号のとき表示する")]
        public List<int> visiblePageIndexes = new List<int>();

        [Header("フラグ条件を使うか")]
        public bool useFlagCondition = false;

        [Header("条件に使うフラグキー")]
        public string flagKey;

        [Header("一致させたいフラグ値")]
        public bool requiredFlagValue = true;
    }

    [System.Serializable]
    public class SceneConditionalButtonData
    {
        [Header("対応するフラグキー")]
        public string key;

        [Header("フラグOFFのとき表示するボタン")]
        public GameObject normalButton;

        [Header("フラグONのとき表示するボタン")]
        public GameObject changedButton;
    }

    [Header("キャンバス上の連動ボタン")]
    [SerializeField] private List<SceneConditionalButtonData> sceneLinkedButtons = new List<SceneConditionalButtonData>();

    private PageData currentPage;
    private Stack<int> pageHistory = new Stack<int>();

    public static int RequestedPageIndex = -1;
    public static bool HasReturnedToTitle = false;

    private static Dictionary<string, bool> toggleStates = new Dictionary<string, bool>();
    private static Dictionary<string, bool> touchedStates = new Dictionary<string, bool>();

    public static void SetFlag(string key, bool value)
    {
        if (!string.IsNullOrEmpty(key))
        {
            toggleStates[key] = value;
        }
    }

    private HashSet<int> playedPageSEPages = new HashSet<int>();
    private Dictionary<int, HashSet<int>> grayedCharsByPage = new Dictionary<int, HashSet<int>>();
    private HashSet<int> bouncingChars = new HashSet<int>();

    private bool isAnimating = false;
    private Coroutine goalFadeCoroutine;

    void Start()
    {
        if (returnToTitleButton != null)
        {
            returnToTitleButton.SetActive(false);
        }

        if (whiteFadeImage != null)
        {
            Color c = whiteFadeImage.color;
            c.a = 0f;
            whiteFadeImage.color = c;
            whiteFadeImage.gameObject.SetActive(false);
        }

        int page = startPageIndex;
        if (RequestedPageIndex >= 0)
        {
            page = RequestedPageIndex;
            RequestedPageIndex = -1;
        }

        ShowPage(page, false);
    }

    public void ShowPage(int pageIndex, bool addToHistory = true)
    {
        if (currentPage != null && addToHistory)
        {
            pageHistory.Push(currentPage.pageIndex);
        }

        currentPage = pages.Find(p => p.pageIndex == pageIndex);

        if (currentPage == null)
        {
            Debug.LogWarning("PageIndex " + pageIndex + " のPageDataが見つかりません");
            return;
        }

        UpdatePageView();

        if (backButton != null)
        {
            backButton.SetActive(pageHistory.Count > 0 && !IsGoalPage());
        }

        ApplyPageAudio();

        if (IsGoalPage())
        {
            StartGoalSequence();
        }
        else
        {
            ResetGoalUIState();
        }
    }

    private void UpdatePageView()
    {
        if (currentPage == null) return;

        if (backgroundImage != null)
        {
            backgroundImage.sprite = GetCurrentBackground();
        }

        if (storyText != null)
        {
            storyText.text = BuildStoryText();
            ApplyGrayedCharacters();
        }

        RefreshConditionalCharacters();
        RefreshConditionalButtons();
        RefreshPageVisibleButtons();

        if (nextButton != null)
        {
            int nextIndex = GetCurrentNextPageIndex();
            nextButton.SetActive(nextIndex != 0 && !IsGoalPage());
        }

        if (returnToTitleButton != null)
        {
            returnToTitleButton.SetActive(IsGoalPage());
        }
    }

    private bool IsGoalPage()
    {
        return currentPage != null && currentPage.pageIndex == goalPageIndex;
    }

    private void StartGoalSequence()
    {
        if (backButton != null) backButton.SetActive(false);
        if (nextButton != null) nextButton.SetActive(false);
        if (returnToTitleButton != null) returnToTitleButton.SetActive(true);

        if (goalFadeCoroutine != null)
        {
            StopCoroutine(goalFadeCoroutine);
        }

        goalFadeCoroutine = StartCoroutine(PlayGoalFade());
    }

    private void ResetGoalUIState()
    {
        if (goalFadeCoroutine != null)
        {
            StopCoroutine(goalFadeCoroutine);
            goalFadeCoroutine = null;
        }

        if (whiteFadeImage != null)
        {
            whiteFadeImage.gameObject.SetActive(false);
            Color c = whiteFadeImage.color;
            c.a = 0f;
            whiteFadeImage.color = c;
        }

        if (returnToTitleButton != null)
        {
            returnToTitleButton.SetActive(false);
        }
    }

    private IEnumerator PlayGoalFade()
    {
        if (whiteFadeImage == null)
            yield break;

        whiteFadeImage.gameObject.SetActive(true);

        Color c = whiteFadeImage.color;
        c.a = 1f;
        whiteFadeImage.color = c;

        float t = 0f;

        while (t < goalFadeDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / goalFadeDuration);

            c.a = Mathf.Lerp(1f, 0f, p);
            whiteFadeImage.color = c;

            yield return null;
        }

        c.a = 0f;
        whiteFadeImage.color = c;
        whiteFadeImage.gameObject.SetActive(false);

        goalFadeCoroutine = null;
    }

    public void ReturnToTitle()
    {
        StopAllCoroutines();

        isAnimating = false;
        currentPage = null;

        pageHistory.Clear();
        playedPageSEPages.Clear();
        grayedCharsByPage.Clear();

        if (whiteFadeImage != null)
        {
            Color c = whiteFadeImage.color;
            c.a = 0f;
            whiteFadeImage.color = c;
            whiteFadeImage.gameObject.SetActive(false);
        }

        if (returnToTitleButton != null)
        {
            returnToTitleButton.SetActive(false);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPageTurnSE();
        }

        ShowPage(startPageIndex, false);
    }

    public void StartGame()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPageTurnSE();
        }

        SceneManager.LoadScene("Story");
    }

    private string BuildStoryText()
    {
        if (currentPage == null) return "";

        string result = currentPage.textTemplate;

        foreach (var word in currentPage.toggleWords)
        {
            if (word == null) continue;
            if (string.IsNullOrEmpty(word.key)) continue;

            bool isOn = GetFlag(word.key);
            bool touched = HasTouched(word.key);

            string displayText = isOn ? word.changedText : word.normalText;
            string colorCode = touched ? "#FFD700" : "#FFFFFF";

            string richText = $"<link=\"{word.key}\"><color={colorCode}>{displayText}</color></link>";
            result = result.Replace("{" + word.key + "}", richText);
        }

        return result;
    }

    private Sprite GetCurrentBackground()
    {
        if (currentPage == null) return null;

        Sprite result = currentPage.background;

        foreach (var bgData in currentPage.backgrounds)
        {
            if (bgData == null) continue;
            if (string.IsNullOrEmpty(bgData.key)) continue;

            bool isOn = GetFlag(bgData.key);
            Sprite target = isOn ? bgData.changedBackground : bgData.normalBackground;

            if (target != null)
            {
                result = target;
            }
        }

        return result;
    }

    private class CharacterDisplayInfo
    {
        public Sprite sprite;
        public int sortOrder;
    }

    private bool IsConditionMatch(List<FlagCondition> conditions)
    {
        if (conditions == null || conditions.Count == 0)
            return true;

        foreach (var condition in conditions)
        {
            if (condition == null) continue;
            if (string.IsNullOrEmpty(condition.key)) continue;

            if (GetFlag(condition.key) != condition.requiredValue)
            {
                return false;
            }
        }

        return true;
    }

    private Sprite GetCharacterSprite(ConditionalCharacterData charData)
    {
        if (charData == null) return null;

        foreach (var variant in charData.variants)
        {
            if (variant == null) continue;

            if (IsConditionMatch(variant.conditions))
            {
                if (variant.sprite != null)
                    return variant.sprite;
            }
        }

        return charData.defaultSprite;
    }

    private void RefreshConditionalCharacters()
    {
        if (characterParent == null || characterPrefab == null || currentPage == null) return;

        foreach (Transform child in characterParent)
        {
            Destroy(child.gameObject);
        }

        List<CharacterDisplayInfo> charactersToShow = new List<CharacterDisplayInfo>();

        foreach (var staticChar in currentPage.staticCharacters)
        {
            if (staticChar == null) continue;
            if (staticChar.sprite != null)
            {
                charactersToShow.Add(new CharacterDisplayInfo
                {
                    sprite = staticChar.sprite,
                    sortOrder = staticChar.sortOrder
                });
            }
        }

        foreach (var charData in currentPage.characters)
        {
            if (charData == null) continue;

            Sprite spriteToUse = GetCharacterSprite(charData);

            if (spriteToUse != null)
            {
                charactersToShow.Add(new CharacterDisplayInfo
                {
                    sprite = spriteToUse,
                    sortOrder = charData.sortOrder
                });
            }
        }

        charactersToShow.Sort((a, b) => a.sortOrder.CompareTo(b.sortOrder));

        int count = charactersToShow.Count;
        float startX = -(count - 1) * characterSpacing * 0.5f;

        for (int i = 0; i < count; i++)
        {
            GameObject obj = Instantiate(characterPrefab, characterParent);
            obj.transform.SetSiblingIndex(i);

            Image img = obj.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = charactersToShow[i].sprite;
                img.preserveAspect = true;
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = characterSize;
                rt.anchoredPosition = new Vector2(startX + i * characterSpacing, 0f);
            }
        }
    }

    private int GetCurrentNextPageIndex()
    {
        if (currentPage == null) return 0;

        if (currentPage.useBranchByFlags)
        {
            foreach (var branch in currentPage.flagBranches)
            {
                if (branch == null) continue;

                bool match = true;

                foreach (var condition in branch.conditions)
                {
                    if (condition == null) continue;
                    if (string.IsNullOrEmpty(condition.key)) continue;

                    if (GetFlag(condition.key) != condition.requiredValue)
                    {
                        match = false;
                        break;
                    }
                }

                if (match && branch.nextPageIndex != 0)
                {
                    return branch.nextPageIndex;
                }
            }
        }

        return currentPage.defaultNextPageIndex;
    }

    private bool GetFlag(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;

        if (!toggleStates.ContainsKey(key))
        {
            toggleStates[key] = false;
        }

        return toggleStates[key];
    }

    private void ToggleFlag(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        if (!toggleStates.ContainsKey(key))
        {
            toggleStates[key] = false;
        }

        toggleStates[key] = !toggleStates[key];
    }

    public void OnNonLinkCharClicked(int charIndex)
    {
        if (currentPage == null) return;
        if (isAnimating) return;
        if (IsGoalPage()) return;
        if (!currentPage.enableNonLinkTapEffect) return;
        if (IsCharacterInLink(charIndex)) return;

        List<int> group = GetNonLinkGroup(charIndex);
        if (group == null || group.Count == 0)
        {
            ApplyGrayedCharacters();
            return;
        }

        int pageIdx = currentPage.pageIndex;
        if (!grayedCharsByPage.ContainsKey(pageIdx))
            grayedCharsByPage[pageIdx] = new HashSet<int>();

        foreach (int ci in group)
            grayedCharsByPage[pageIdx].Add(ci);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayCharBounceSE();
        }

        StartCoroutine(PlayCharBounce(group));
    }

    private List<int> GetNonLinkGroup(int charIndex)
    {
        if (storyText == null || currentPage == null) return null;

        storyText.ForceMeshUpdate();

        var nonLinkChars = new List<int>();
        for (int i = 0; i < storyText.textInfo.characterCount; i++)
        {
            TMP_CharacterInfo ci = storyText.textInfo.characterInfo[i];
            if (!ci.isVisible) continue;
            if (IsCharacterInLink(i)) continue;
            nonLinkChars.Add(i);
        }

        if (IsCharInInactiveText(charIndex, nonLinkChars))
            return null;

        List<int> multiGroup = GetMultiCharGroup(charIndex, nonLinkChars);
        if (multiGroup != null)
            return multiGroup;

        if (nonLinkChars.Contains(charIndex))
            return new List<int> { charIndex };

        return null;
    }

    private bool IsCharInInactiveText(int charIndex, List<int> nonLinkChars)
    {
        if (inactiveTexts == null) return false;

        foreach (string inactiveStr in inactiveTexts)
        {
            if (string.IsNullOrEmpty(inactiveStr)) continue;

            List<List<int>> allMatches = FindAllTextInNonLinkChars(inactiveStr, nonLinkChars);
            foreach (var matchIndices in allMatches)
            {
                if (matchIndices.Contains(charIndex))
                    return true;
            }
        }

        return false;
    }

    private List<int> GetMultiCharGroup(int charIndex, List<int> nonLinkChars)
    {
        if (groupTexts == null) return null;

        foreach (string groupStr in groupTexts)
        {
            if (string.IsNullOrEmpty(groupStr) || groupStr.Length < 2) continue;

            List<List<int>> allMatches = FindAllTextInNonLinkChars(groupStr, nonLinkChars);
            foreach (var matchIndices in allMatches)
            {
                if (matchIndices.Contains(charIndex))
                    return matchIndices;
            }
        }

        return null;
    }

    private List<List<int>> FindAllTextInNonLinkChars(string text, List<int> nonLinkChars)
    {
        var results = new List<List<int>>();
        if (storyText == null || text == null || text.Length == 0) return results;

        for (int i = 0; i <= nonLinkChars.Count - text.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < text.Length; j++)
            {
                int ci = nonLinkChars[i + j];
                if (ci >= storyText.textInfo.characterCount)
                {
                    match = false;
                    break;
                }
                if (storyText.textInfo.characterInfo[ci].character != text[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                var result = new List<int>();
                for (int j = 0; j < text.Length; j++)
                    result.Add(nonLinkChars[i + j]);
                results.Add(result);
            }
        }

        return results;
    }

    public void OnTextLinkClicked(string linkId, TMP_LinkInfo linkInfo)
    {
        if (currentPage == null) return;
        if (isAnimating) return;
        if (IsGoalPage()) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWordFlipSE();
        }

        StartCoroutine(PlayLinkFlipAndToggle(linkId, linkInfo));
    }

    private IEnumerator PlayLinkFlipAndToggle(string linkId, TMP_LinkInfo linkInfo)
    {
        isAnimating = true;

        if (storyText == null || flipTextPrefab == null || overlayParent == null)
        {
            MarkTouched(linkId);
            ToggleFlag(linkId);
            UpdatePageView();
            isAnimating = false;
            yield break;
        }

        storyText.ForceMeshUpdate();

        string beforeText = linkInfo.GetLinkText();
        int linkStartCharIndex = linkInfo.linkTextfirstCharacterIndex;
        int oldLinkLength = linkInfo.linkTextLength;

        ToggleWordData targetWord = currentPage.toggleWords.Find(w => w.key == linkId);
        if (targetWord == null)
        {
            isAnimating = false;
            yield break;
        }

        bool isCurrentlyOn = GetFlag(linkId);
        bool hasTouchedBefore = HasTouched(linkId);

        string afterText = isCurrentlyOn ? targetWord.normalText : targetWord.changedText;

        Vector3 center = GetLinkCenterPosition(linkInfo);
        if (center == Vector3.zero)
        {
            MarkTouched(linkId);
            ToggleFlag(linkId);
            ShiftGrayedIndices(linkStartCharIndex, oldLinkLength, afterText.Length - oldLinkLength);
            UpdatePageView();
            isAnimating = false;
            yield break;
        }

        TMP_Text flipText = Instantiate(flipTextPrefab, overlayParent);
        RectTransform rt = flipText.rectTransform;

        flipText.text = beforeText;
        flipText.font = storyText.font;
        flipText.fontSize = storyText.fontSize;
        flipText.alignment = TextAlignmentOptions.Center;
        flipText.raycastTarget = false;

        flipText.color = hasTouchedBefore
            ? new Color32(255, 215, 0, 255)
            : Color.white;

        Vector2 localPoint;
        RectTransform overlayRect = overlayParent as RectTransform;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            overlayRect,
            RectTransformUtility.WorldToScreenPoint(null, center),
            null,
            out localPoint
        );

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = localPoint;
        rt.localScale = Vector3.one;

        float width = GetLinkWidth(linkInfo);
        float height = storyText.fontSize * 1.5f;
        rt.sizeDelta = new Vector2(Mathf.Max(width, 50f), height);

        SetLinkCharactersAlpha(linkInfo, 0);

        float half = flipDuration * 0.5f;
        float t = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);
            rt.localScale = new Vector3(Mathf.Lerp(1f, 0f, p), 1f, 1f);
            yield return null;
        }

        rt.localScale = new Vector3(0f, 1f, 1f);
        flipText.text = afterText;

        if (!hasTouchedBefore)
        {
            flipText.color = new Color32(255, 215, 0, 255);
        }

        t = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);
            rt.localScale = new Vector3(Mathf.Lerp(0f, 1f, p), 1f, 1f);
            yield return null;
        }

        MarkTouched(linkId);
        ToggleFlag(linkId);
        ShiftGrayedIndices(linkStartCharIndex, oldLinkLength, afterText.Length - oldLinkLength);
        UpdatePageView();
        RestoreStoryTextAlpha();
        ApplyGrayedCharacters();

        Destroy(flipText.gameObject);

        isAnimating = false;
    }

    private IEnumerator PlayCharBounce(List<int> charIndices)
    {
        isAnimating = true;

        if (storyText == null || flipTextPrefab == null || overlayParent == null)
        {
            ApplyGrayedCharacters();
            isAnimating = false;
            yield break;
        }

        storyText.ForceMeshUpdate();

        var validIndices = new List<int>();
        string groupStr = "";
        Vector3 boundsMin = Vector3.positiveInfinity;
        Vector3 boundsMax = Vector3.negativeInfinity;

        foreach (int charIndex in charIndices)
        {
            if (charIndex < 0 || charIndex >= storyText.textInfo.characterCount) continue;

            TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[charIndex];
            if (!charInfo.isVisible) continue;

            validIndices.Add(charIndex);
            groupStr += charInfo.character;

            Vector3 bl = storyText.transform.TransformPoint(charInfo.bottomLeft);
            Vector3 tr = storyText.transform.TransformPoint(charInfo.topRight);
            boundsMin = Vector3.Min(boundsMin, bl);
            boundsMax = Vector3.Max(boundsMax, tr);
        }

        if (validIndices.Count == 0)
        {
            isAnimating = false;
            yield break;
        }

        Vector3 center = (boundsMin + boundsMax) * 0.5f;

        TMP_Text bounceText = Instantiate(flipTextPrefab, overlayParent);
        RectTransform rt = bounceText.rectTransform;

        bounceText.text = groupStr;
        bounceText.font = storyText.font;
        bounceText.fontSize = storyText.fontSize;
        bounceText.alignment = TextAlignmentOptions.Center;
        bounceText.raycastTarget = false;
        bounceText.color = nonLinkTapColor;

        Vector2 localPoint;
        RectTransform overlayRect = overlayParent as RectTransform;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            overlayRect,
            RectTransformUtility.WorldToScreenPoint(null, center),
            null,
            out localPoint
        );

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = localPoint;
        rt.localScale = Vector3.one;

        float width = boundsMax.x - boundsMin.x;
        float height = storyText.fontSize * 1.5f;
        rt.sizeDelta = new Vector2(Mathf.Max(width, 30f), height);

        foreach (int ci in validIndices)
        {
            SetSingleCharAlpha(ci, 0);
            bouncingChars.Add(ci);
        }

        Vector2 startPos = localPoint;
        Vector2 peakPos = startPos + new Vector2(0f, bounceHeight);

        float half = bounceDuration * 0.5f;
        float t = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);
            float eased = Mathf.Sin(p * Mathf.PI * 0.5f);
            rt.anchoredPosition = Vector2.Lerp(startPos, peakPos, eased);
            foreach (int ci in validIndices)
                HideCharImmediate(ci);
            yield return null;
        }

        t = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);
            float eased = 1f - Mathf.Cos(p * Mathf.PI * 0.5f);
            rt.anchoredPosition = Vector2.Lerp(peakPos, startPos, eased);
            foreach (int ci in validIndices)
                HideCharImmediate(ci);
            yield return null;
        }

        Destroy(bounceText.gameObject);

        foreach (int ci in validIndices)
            bouncingChars.Remove(ci);
        ApplyGrayedCharacters();

        isAnimating = false;
    }

    private bool IsCharacterInLink(int charIndex)
    {
        if (storyText == null) return false;

        storyText.ForceMeshUpdate();

        var textInfo = storyText.textInfo;

        for (int i = 0; i < textInfo.linkCount; i++)
        {
            var linkInfo = textInfo.linkInfo[i];
            int first = linkInfo.linkTextfirstCharacterIndex;
            int last = first + linkInfo.linkTextLength - 1;

            if (charIndex >= first && charIndex <= last)
                return true;
        }

        return false;
    }

    private void HideCharImmediate(int charIndex)
    {
        if (storyText == null) return;
        if (charIndex < 0 || charIndex >= storyText.textInfo.characterCount) return;

        TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[charIndex];
        if (!charInfo.isVisible) return;

        int materialIndex = charInfo.materialReferenceIndex;
        int vertexIndex = charInfo.vertexIndex;

        Color32[] colors = storyText.textInfo.meshInfo[materialIndex].colors32;
        if (colors == null || colors.Length == 0) return;

        colors[vertexIndex + 0].a = 0;
        colors[vertexIndex + 1].a = 0;
        colors[vertexIndex + 2].a = 0;
        colors[vertexIndex + 3].a = 0;

        storyText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    private void ShiftGrayedIndices(int changeStart, int oldLength, int delta)
    {
        if (currentPage == null || delta == 0) return;

        int pageIdx = currentPage.pageIndex;
        if (!grayedCharsByPage.ContainsKey(pageIdx)) return;

        HashSet<int> oldSet = grayedCharsByPage[pageIdx];
        HashSet<int> newSet = new HashSet<int>();

        foreach (int ci in oldSet)
        {
            if (ci < changeStart)
            {
                newSet.Add(ci);
            }
            else if (ci >= changeStart + oldLength)
            {
                newSet.Add(ci + delta);
            }
        }

        grayedCharsByPage[pageIdx] = newSet;
    }

    private void SetSingleCharAlpha(int charIndex, byte alpha)
    {
        if (storyText == null) return;

        storyText.ForceMeshUpdate();

        if (charIndex < 0 || charIndex >= storyText.textInfo.characterCount) return;

        TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[charIndex];
        if (!charInfo.isVisible) return;

        int materialIndex = charInfo.materialReferenceIndex;
        int vertexIndex = charInfo.vertexIndex;

        Color32[] colors = storyText.textInfo.meshInfo[materialIndex].colors32;
        if (colors == null || colors.Length == 0) return;

        colors[vertexIndex + 0].a = alpha;
        colors[vertexIndex + 1].a = alpha;
        colors[vertexIndex + 2].a = alpha;
        colors[vertexIndex + 3].a = alpha;

        ApplyGrayedColorsToMesh();
        storyText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    private void ApplyGrayedCharacters()
    {
        if (storyText == null || currentPage == null) return;
        if (!currentPage.enableNonLinkTapEffect) return;

        int pageIdx = currentPage.pageIndex;
        if (!grayedCharsByPage.ContainsKey(pageIdx)) return;

        storyText.ForceMeshUpdate();
        ApplyGrayedColorsToMesh();
        storyText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    private void ApplyGrayedColorsToMesh()
    {
        if (storyText == null || currentPage == null) return;
        if (!currentPage.enableNonLinkTapEffect) return;

        int pageIdx = currentPage.pageIndex;
        if (!grayedCharsByPage.ContainsKey(pageIdx)) return;

        Color32 gray = nonLinkTapColor;

        foreach (int ci in grayedCharsByPage[pageIdx])
        {
            if (bouncingChars.Contains(ci)) continue;
            if (ci < 0 || ci >= storyText.textInfo.characterCount) continue;

            TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[ci];
            if (!charInfo.isVisible) continue;

            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;

            Color32[] colors = storyText.textInfo.meshInfo[materialIndex].colors32;
            if (colors == null || colors.Length == 0) continue;

            colors[vertexIndex + 0] = gray;
            colors[vertexIndex + 1] = gray;
            colors[vertexIndex + 2] = gray;
            colors[vertexIndex + 3] = gray;
        }
    }

    private bool HasTouched(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;

        if (!touchedStates.ContainsKey(key))
        {
            touchedStates[key] = false;
        }

        return touchedStates[key];
    }

    private void MarkTouched(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        if (!touchedStates.ContainsKey(key))
        {
            touchedStates[key] = false;
        }

        touchedStates[key] = true;
    }

    private void SetLinkCharactersAlpha(TMP_LinkInfo linkInfo, byte alpha)
    {
        if (storyText == null) return;

        storyText.ForceMeshUpdate();

        int firstIndex = linkInfo.linkTextfirstCharacterIndex;
        int length = linkInfo.linkTextLength;

        for (int i = 0; i < length; i++)
        {
            int charIndex = firstIndex + i;
            if (charIndex < 0 || charIndex >= storyText.textInfo.characterCount) continue;

            TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[charIndex];
            if (!charInfo.isVisible) continue;

            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;

            Color32[] colors = storyText.textInfo.meshInfo[materialIndex].colors32;
            if (colors == null || colors.Length == 0) continue;

            colors[vertexIndex + 0].a = alpha;
            colors[vertexIndex + 1].a = alpha;
            colors[vertexIndex + 2].a = alpha;
            colors[vertexIndex + 3].a = alpha;
        }

        ApplyGrayedColorsToMesh();
        storyText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    private void RestoreStoryTextAlpha()
    {
        if (storyText == null) return;

        storyText.ForceMeshUpdate();

        for (int i = 0; i < storyText.textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;

            Color32[] colors = storyText.textInfo.meshInfo[materialIndex].colors32;
            if (colors == null || colors.Length == 0) continue;

            colors[vertexIndex + 0].a = 255;
            colors[vertexIndex + 1].a = 255;
            colors[vertexIndex + 2].a = 255;
            colors[vertexIndex + 3].a = 255;
        }

        ApplyGrayedColorsToMesh();
        storyText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
    }

    private Vector3 GetLinkCenterPosition(TMP_LinkInfo linkInfo)
    {
        if (storyText == null) return Vector3.zero;

        int firstIndex = linkInfo.linkTextfirstCharacterIndex;
        int length = linkInfo.linkTextLength;

        if (length <= 0) return Vector3.zero;

        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;
        bool found = false;

        for (int i = 0; i < length; i++)
        {
            int charIndex = firstIndex + i;
            if (charIndex < 0 || charIndex >= storyText.textInfo.characterCount) continue;

            TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[charIndex];
            if (!charInfo.isVisible) continue;

            Vector3 bl = storyText.transform.TransformPoint(charInfo.bottomLeft);
            Vector3 tr = storyText.transform.TransformPoint(charInfo.topRight);

            min = Vector3.Min(min, bl);
            max = Vector3.Max(max, tr);
            found = true;
        }

        if (!found) return Vector3.zero;

        return (min + max) * 0.5f;
    }

    private float GetLinkWidth(TMP_LinkInfo linkInfo)
    {
        if (storyText == null) return 100f;

        int firstIndex = linkInfo.linkTextfirstCharacterIndex;
        int length = linkInfo.linkTextLength;

        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        bool found = false;

        for (int i = 0; i < length; i++)
        {
            int charIndex = firstIndex + i;
            if (charIndex < 0 || charIndex >= storyText.textInfo.characterCount) continue;

            TMP_CharacterInfo charInfo = storyText.textInfo.characterInfo[charIndex];
            if (!charInfo.isVisible) continue;

            minX = Mathf.Min(minX, charInfo.bottomLeft.x);
            maxX = Mathf.Max(maxX, charInfo.topRight.x);
            found = true;
        }

        if (!found) return 100f;

        return maxX - minX;
    }

    public void NextPage()
    {
        if (currentPage == null) return;
        if (IsGoalPage()) return;

        int nextIndex = GetCurrentNextPageIndex();
        if (nextIndex == 0) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPageTurnSE();
        }

        ShowPage(nextIndex, true);
    }

    public void BackPage()
    {
        if (IsGoalPage()) return;
        if (pageHistory.Count == 0) return;

        int previousPage = pageHistory.Pop();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPageTurnSE();
        }

        ShowPage(previousPage, false);
    }

    public void JumpToPage(int pageIndex)
    {
        if (isAnimating) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPageTurnSE();
        }

        int targetPage = ResolveJumpPage(pageIndex);
        ShowPage(targetPage, true);
    }

    private int ResolveJumpPage(int pageIndex)
    {
        foreach (var branch in jumpPageBranches)
        {
            if (branch == null) continue;
            if (branch.originalPageIndex != pageIndex) continue;

            if (IsConditionMatch(branch.conditions))
            {
                return branch.branchPageIndex;
            }
        }

        return pageIndex;
    }

    private void RefreshConditionalButtons()
    {
        foreach (var buttonData in sceneLinkedButtons)
        {
            if (buttonData == null) continue;
            if (string.IsNullOrEmpty(buttonData.key)) continue;

            bool isOn = GetFlag(buttonData.key);

            if (buttonData.normalButton != null)
            {
                buttonData.normalButton.SetActive(!isOn);
            }

            if (buttonData.changedButton != null)
            {
                buttonData.changedButton.SetActive(isOn);
            }
        }
    }

    private void RefreshPageVisibleButtons()
    {
        foreach (var data in pageVisibleButtons)
        {
            if (data == null) continue;
            if (data.buttonObject == null) continue;

            bool pageMatch = false;
            bool flagMatch = true;

            if (currentPage != null && data.visiblePageIndexes != null)
            {
                pageMatch = data.visiblePageIndexes.Contains(currentPage.pageIndex);
            }

            if (data.useFlagCondition)
            {
                flagMatch = GetFlag(data.flagKey) == data.requiredFlagValue;
            }

            bool shouldShow = pageMatch && flagMatch;
            data.buttonObject.SetActive(shouldShow);
        }
    }

    public void ToggleSoundWindow()
    {
        if (soundWindow == null) return;

        soundWindow.SetActive(!soundWindow.activeSelf);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPageTurnSE();
        }
    }

    private void ApplyPageAudio()
    {
        if (currentPage == null) return;
        if (AudioManager.Instance == null) return;

        if (currentPage.audioData != null)
        {
            if (currentPage.audioData.overrideBGM)
            {
                if (currentPage.audioData.bgmClip != null)
                {
                    AudioManager.Instance.PlayBGM(currentPage.audioData.bgmClip);
                }
                else
                {
                    AudioManager.Instance.StopBGM();
                }
            }
            else
            {
                AudioManager.Instance.PlayDefaultBGM();
            }

            if (currentPage.audioData.oneShotSE != null)
            {
                if (currentPage.audioData.playSEOnlyOnce)
                {
                    if (!playedPageSEPages.Contains(currentPage.pageIndex))
                    {
                        AudioManager.Instance.PlaySE(currentPage.audioData.oneShotSE);
                        playedPageSEPages.Add(currentPage.pageIndex);
                    }
                }
                else
                {
                    AudioManager.Instance.PlaySE(currentPage.audioData.oneShotSE);
                }
            }
        }
        else
        {
            AudioManager.Instance.PlayDefaultBGM();
        }
    }
}