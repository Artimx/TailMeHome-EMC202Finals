using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Runtime.CompilerServices;

public class TutorialManager : MonoBehaviour
{
    [SerializeField] private RectTransform tutorialPanel;
    [SerializeField] private RectTransform openTarget;
    [SerializeField] private RectTransform closedTarget;

    [SerializeField] private CanvasGroup TutorialOverlay;
    [SerializeField] private CanvasGroup[] TutorialGroup;
    [SerializeField] private CanvasGroup[] TutorialPages;

    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button closeButton;

    [SerializeField] private float duration = 0.4f;

    private Sequence currentTween;

    private int currentPage = 0;
    private bool isPageTurning = false;
    private bool isTutorialOpen = false;

    private void Awake()
    {
        tutorialPanel.position = closedTarget.position;

        TutorialOverlay.alpha = 0f;
        TutorialOverlay.blocksRaycasts = false;
        TutorialOverlay.interactable = false;

        for (int i = 0; i < TutorialGroup.Length; i++)
        {
            TutorialGroup[i].alpha = 0f;
            TutorialGroup[i].blocksRaycasts = false;
            TutorialGroup[i].interactable = false;
        }

        for (int i = 0; i < TutorialPages.Length; i++)
        {
            TutorialPages[i].alpha = 0f;
            TutorialPages[i].blocksRaycasts = false;
            TutorialPages[i].interactable = false;
        }

        if (TutorialPages.Length > 0)
        {
            TutorialPages[0].alpha = 1f;
            TutorialPages[0].blocksRaycasts = true;
            TutorialPages[0].interactable = true;
        }

        for (int i = 0; i < TutorialGroup.Length; i++)
        {
            TutorialGroup[i].alpha = 0f;
            TutorialGroup[i].blocksRaycasts = false;
            TutorialGroup[i].interactable = false;
        }

        closeButton.interactable = false;
    }

    public void openTutorialPanel()
    {
        isTutorialOpen = true;
        isPageTurning = false;

        currentTween?.Kill();

        TutorialOverlay.blocksRaycasts = true;
        TutorialOverlay.interactable = true;

        for (int i = 0; i < TutorialGroup.Length; i++)
        {
            TutorialGroup[i].interactable = true;
            TutorialGroup[i].blocksRaycasts = true;
        }

        closeButton.interactable = true;

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Append(tutorialPanel.DOMove(openTarget.position, duration).SetEase(Ease.OutCubic));

        currentTween.Join(TutorialOverlay.DOFade(1f, duration));

        for (int i = 0; i < TutorialGroup.Length; i++)
        {
            currentTween.Append(TutorialGroup[i].DOFade(1f, duration));
        }

        updateTutorialButtons();
    }

    public void nextTutorialPage()
    {
        if (isPageTurning || currentPage >= TutorialPages.Length - 1)
        {
            return;
        }

        changeTutorialPages(currentPage + 1);
    }

    public void prevTutorialPage()
    {
        if (isPageTurning || currentPage <= 0)
        {
            return;
        }

        changeTutorialPages(currentPage - 1);
    }

    private void changeTutorialPages(int newPage)
    {
        if (isPageTurning || !isTutorialOpen)
        {
            return;
        }

        isPageTurning = true;

        currentTween?.Kill();

        int oldPage = currentPage;
        currentPage = newPage;

        nextButton.interactable = false;
        previousButton.interactable = false;

        TutorialPages[oldPage].blocksRaycasts = false;
        TutorialPages[oldPage].interactable = false;

        TutorialPages[currentPage].alpha = 0f;
        TutorialPages[currentPage].blocksRaycasts = true;
        TutorialPages[currentPage].interactable = true;

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Append(TutorialPages[oldPage].DOFade(0f, duration));
        currentTween.Join(TutorialPages[currentPage].DOFade(1f, duration));

        currentTween.OnComplete(() =>
        {
            isPageTurning = false;

            updateTutorialButtons();
        });
    }

    private void updateTutorialButtons()
    {
        previousButton.interactable = currentPage > 0;

        nextButton.interactable = currentPage < TutorialPages.Length - 1;
    }

    private void resetTutorialPages()
    {
        currentTween?.Kill();

        currentPage = 0;
        isPageTurning = false;

        for (int i = 0; i < TutorialPages.Length; i++)
        {
            TutorialPages[i].alpha = 0f;
            TutorialPages[i].interactable = false;
            TutorialPages[i].blocksRaycasts = false;
        }

        if (TutorialPages.Length > 0)
        {
            TutorialPages[0].interactable = true;
            TutorialPages[0].blocksRaycasts = true;
        }

        updateTutorialButtons();
    }

    public void closeTutorialPanel()
    {
        isTutorialOpen = false;
        isPageTurning = false;

        currentTween?.Kill();

        for (int i = 0; i < TutorialGroup.Length; i++)
        {
            TutorialGroup[i].interactable = false;
            TutorialGroup[i].blocksRaycasts = false;
        }

        closeButton.interactable = false;

        currentTween = DOTween.Sequence().SetUpdate(true);

        for (int i = 0; i < TutorialGroup.Length; i++)
        {
            currentTween.Join(TutorialGroup[i].DOFade(0f, duration));
        }

        currentTween.Join(tutorialPanel.DOMove(closedTarget.position, duration).SetEase(Ease.InCubic));

        currentTween.Join(TutorialOverlay.DOFade(0f, duration));

        currentTween.OnComplete(() =>
        {
            TutorialOverlay.blocksRaycasts = false;
            TutorialOverlay.interactable = false;

            resetTutorialPages();
        });
    }
}
