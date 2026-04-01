using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ToggleWordData
{
    [Header("フラグキー")]
    public string key;

    [Header("通常表示テキスト")]
    public string normalText;

    [Header("変化後テキスト")]
    public string changedText;
}

[System.Serializable]
public class ConditionalCharacterData
{
    [Header("キャラクター名（管理用）")]
    public string characterName;

    [Header("どの条件にも一致しないときのSprite")]
    public Sprite defaultSprite;

    [Header("見た目の分岐一覧")]
    public List<CharacterVariantData> variants = new List<CharacterVariantData>();

    [Header("表示順（大きいほど手前）")]
    public int sortOrder = 0;
}

[System.Serializable]
public class StaticCharacterData
{
    [Header("常に表示するキャラ")]
    public Sprite sprite;

    [Header("表示順（大きいほど手前）")]
    public int sortOrder = 0;
}

[System.Serializable]
public class CharacterVariantData
{
    [Header("この見た目の条件")]
    public List<FlagCondition> conditions = new List<FlagCondition>();

    [Header("条件一致時のSprite")]
    public Sprite sprite;
}

[System.Serializable]
public class ConditionalBackgroundData
{
    [Header("この背景に対応するフラグキー")]
    public string key;

    [Header("フラグがOFFのときの背景")]
    public Sprite normalBackground;

    [Header("フラグがONのときの背景")]
    public Sprite changedBackground;
}

[System.Serializable]
public class FlagCondition
{
    [Header("条件に使うフラグキー")]
    public string key;

    [Header("一致させたい値")]
    public bool requiredValue = true;
}

[System.Serializable]
public class FlagBranchData
{
    [Header("この分岐の条件一覧")]
    public List<FlagCondition> conditions = new List<FlagCondition>();

    [Header("条件一致時の次ページ")]
    public int nextPageIndex;
}

[System.Serializable]
public class PageAudioData
{
    [Header("このページでBGM設定を上書きするか")]
    public bool overrideBGM = false;

    [Header("このページのBGM（Noneなら無音）")]
    public AudioClip bgmClip;

    [Header("このページに入った時に1回だけ鳴らす効果音")]
    public AudioClip oneShotSE;

    [Header("このページの入場SEを1回だけにする")]
    public bool playSEOnlyOnce = true;
}

[CreateAssetMenu(fileName = "PageData", menuName = "Game/Page Data")]
public class PageData : ScriptableObject
{
    [Header("ページ番号")]
    public int pageIndex;

    [Header("本文テンプレート")]
    [TextArea(3, 10)]
    public string textTemplate;

    [Header("切り替え単語")]
    public List<ToggleWordData> toggleWords = new List<ToggleWordData>();

    [Header("基本背景")]
    public Sprite background;

    [Header("背景分岐設定")]
    public List<ConditionalBackgroundData> backgrounds = new List<ConditionalBackgroundData>();

    [Header("表示キャラ")]
    public List<ConditionalCharacterData> characters = new List<ConditionalCharacterData>();

    [Header("固定表示キャラ")]
    public List<StaticCharacterData> staticCharacters = new List<StaticCharacterData>();

    [Header("通常の次ページ")]
    public int defaultNextPageIndex;

    [Header("フラグ分岐を使うか")]
    public bool useBranchByFlags = false;

    [Header("フラグ分岐リスト")]
    public List<FlagBranchData> flagBranches = new List<FlagBranchData>();

    [Header("音設定")]
    public PageAudioData audioData;

    [Header("非リンク文字タップ演出を有効にするか")]
    public bool enableNonLinkTapEffect = true;
}