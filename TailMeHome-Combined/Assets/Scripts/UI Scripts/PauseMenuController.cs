
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class PauseMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private RectTransform closedTarget;
    [SerializeField] private RectTransform openTarget;
    [SerializeField] private CanvasGroup settingsOverlay;

    [Header("Tutorial Pages")]
    [SerializeField] private CanvasGroup[] tutorialPages;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;

    [Header("Animation")]
    [SerializeField] private float duration = 0.2f;

    private bool isPaused = false;
    private bool isTutorialOpen = false;

    private int currentPage = 0;
    private Sequence currentTween;

    private void Start()
    {
        settingsPanel.position = closedTarget.position;

        settingsOverlay.alpha = 0f;
        settingsOverlay.blocksRaycasts = false;
        settingsOverlay.interactable = false;

        settingsPanel.gameObject.SetActive(false);
        tutorialPanel.SetActive(false);

        for (int i = 0; i < tutorialPages.Length; i++)
        {
            tutorialPages[i].alpha = 0f;
            tutorialPages[i].blocksRaycasts = false;
            tutorialPages[i].interactable = false;
        }

        if (tutorialPages.Length > 0)
            ShowTutorialPage(0);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!isPaused)
            {
                OpenPauseMenu();
            }
            else if (isTutorialOpen)
            {
                CloseTutorial();
            }
            else
            {
                ClosePauseMenu();
            }
        }
    }

    public void OpenPauseMenu()
    {
        if (isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;

        settingsPanel.gameObject.SetActive(true);

        currentTween?.Kill();

        settingsOverlay.blocksRaycasts = true;
        settingsOverlay.interactable = true;

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Join(settingsOverlay.DOFade(1f, duration));

        currentTween.Join(
            settingsPanel.DOMove(openTarget.position, duration)
                .SetEase(Ease.OutCubic)
        );
    }

    public void ClosePauseMenu()
    {
        if (!isPaused) return;

        currentTween?.Kill();

        settingsOverlay.interactable = false;
        settingsOverlay.blocksRaycasts = false;

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Join(settingsOverlay.DOFade(0f, duration));

        currentTween.Join(
            settingsPanel.DOMove(closedTarget.position, duration)
                .SetEase(Ease.InCubic)
        );

        currentTween.OnComplete(() =>
        {
            settingsPanel.gameObject.SetActive(false);
            tutorialPanel.SetActive(false);

            isTutorialOpen = false;
            Time.timeScale = 1f;
            isPaused = false;
        });
    }

    public void OpenTutorial()
    {
        currentPage = 0;
        isTutorialOpen = true;

        settingsPanel.gameObject.SetActive(false);
        tutorialPanel.SetActive(true);

        ShowTutorialPage(currentPage);
    }

    public void CloseTutorial()
    {
        isTutorialOpen = false;

        tutorialPanel.SetActive(false);
        settingsPanel.gameObject.SetActive(true);
    }

    public void NextTutorialPage()
    {
        if (currentPage >= tutorialPages.Length - 1)
            return;

        ShowTutorialPage(currentPage + 1);
    }

    public void PreviousTutorialPage()
    {
        if (currentPage <= 0)
            return;

        ShowTutorialPage(currentPage - 1);
    }

    private void ShowTutorialPage(int pageIndex)
    {
        currentPage = pageIndex;

        for (int i = 0; i < tutorialPages.Length; i++)
        {
            bool isCurrentPage = i == currentPage;

            tutorialPages[i].alpha = isCurrentPage ? 1f : 0f;
            tutorialPages[i].blocksRaycasts = isCurrentPage;
            tutorialPages[i].interactable = isCurrentPage;
        }

        previousButton.interactable = currentPage > 0;
        nextButton.interactable = currentPage < tutorialPages.Length - 1;
    }

    private void OnDestroy()
    {
        currentTween?.Kill();
        Time.timeScale = 1f;
    }
}
