using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class TitleTextLinkHandler : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private TitleController titleController;
    [SerializeField] private Camera uiCamera;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (targetText == null || titleController == null) return;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(
            targetText,
            eventData.position,
            uiCamera
        );

        if (linkIndex != -1)
        {
            TMP_LinkInfo linkInfo = targetText.textInfo.linkInfo[linkIndex];
            string linkId = linkInfo.GetLinkID();
            titleController.OnTextLinkClicked(linkId, linkInfo);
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
            titleController.OnNonLinkCharClicked(charIndex);
        }
    }
}