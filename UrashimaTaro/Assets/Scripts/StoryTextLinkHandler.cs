using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class StoryTextLinkHandler : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private PageController pageController;
    [SerializeField] private Camera uiCamera;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (targetText == null || pageController == null) return;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(
            targetText,
            eventData.position,
            uiCamera
        );

        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo = targetText.textInfo.linkInfo[linkIndex];
            string linkId = linkInfo.GetLinkID();
            pageController.OnTextLinkClicked(linkId, linkInfo);
            return;
        }

        int charIndex = TMP_TextUtilities.FindIntersectingCharacter(
            targetText,
            eventData.position,
            uiCamera,
            false
        );

        if (charIndex != -1)
        {
            pageController.OnNonLinkCharClicked(charIndex);
        }
    }
}