
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class PauseMenuController : MonoBehaviour
{
    [Header("Settings Panel")]
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private CanvasGroup settingsOverlay;
    [SerializeField] private CanvasGroup[] settingsGroups;

    [Header("Tutorial Panel")]
    [SerializeField] private RectTransform tutorialPanel;
    [SerializeField] private CanvasGroup[] tutorialGroups;

    [Header("Tutorial Pages")]
    [SerializeField] private CanvasGroup[] tutorialPages;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;

    [Header("Panel Positions")]
    [SerializeField] private RectTransform closedTarget;
    [SerializeField] private RectTransform openTarget;

    [Header("Animation")]
    [SerializeField] private float duration = 0.25f;
    

    private bool isPaused = false;
    private bool isTutorialOpen = false;
    private bool isPageTurning = false;

    private int currentPage = 0;

    // Separate animations so page turning cannot interrupt panel movement.
    private Sequence panelTween;
    private Sequence pageTween;


    private void Awake()
    {
        // SETTINGS INITIAL STATE

        settingsPanel.position = closedTarget.position;
        settingsPanel.gameObject.SetActive(false);

        settingsOverlay.alpha = 0f;
        settingsOverlay.interactable = false;
        settingsOverlay.blocksRaycasts = false;

        SetGroupsAlpha(settingsGroups, 0f);
        SetGroupsInteraction(settingsGroups, false);


        // TUTORIAL INITIAL STATE

        tutorialPanel.position = closedTarget.position;
        tutorialPanel.gameObject.SetActive(false);

        SetGroupsAlpha(tutorialGroups, 0f);
        SetGroupsInteraction(tutorialGroups, false);

        ResetTutorialPages();
        UpdateTutorialButtons();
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


    // ----------------------------------
    // OPEN SETTINGS
    // ----------------------------------

    public void OpenPauseMenu()
    {
        if (isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;

        panelTween?.Kill();

        settingsPanel.gameObject.SetActive(true);

        settingsOverlay.alpha = 0f;
        settingsOverlay.interactable = true;
        settingsOverlay.blocksRaycasts = true;

        SetGroupsAlpha(settingsGroups, 0f);

        // Make controls usable immediately.
        SetGroupsInteraction(settingsGroups, true);

        panelTween = DOTween.Sequence().SetUpdate(true);

        panelTween.Append(settingsOverlay.DOFade(1f, duration));

        panelTween.Join(
            settingsPanel.DOMove(openTarget.position, duration)
                .SetEase(Ease.OutCubic)
        );

        FadeGroupsIn(panelTween, settingsGroups);
    }


    // ----------------------------------
    // CLOSE SETTINGS
    // ----------------------------------

    public void ClosePauseMenu()
    {
        if (!isPaused || isTutorialOpen) return;

        panelTween?.Kill();

        SetGroupsInteraction(settingsGroups, false);

        settingsOverlay.interactable = false;
        settingsOverlay.blocksRaycasts = false;

        panelTween = DOTween.Sequence().SetUpdate(true);

        panelTween.Append(settingsOverlay.DOFade(0f, duration));

        panelTween.Join(
            settingsPanel.DOMove(closedTarget.position, duration)
                .SetEase(Ease.InCubic)
        );

        FadeGroupsOut(panelTween, settingsGroups);

        panelTween.OnComplete(() =>
        {
            settingsPanel.gameObject.SetActive(false);

            isPaused = false;
            Time.timeScale = 1f;
        });
    }


    // ----------------------------------
    // OPEN TUTORIAL
    // ----------------------------------

    public void OpenTutorial()
    {
        if (!isPaused || isTutorialOpen) return;

        panelTween?.Kill();
        pageTween?.Kill();

        isTutorialOpen = true;
        isPageTurning = false;
        currentPage = 0;

        // Keep Settings visible, but disable its controls.
        SetGroupsInteraction(settingsGroups, false);

        // Activate Tutorial on top of Settings.
        tutorialPanel.gameObject.SetActive(true);
        tutorialPanel.position = closedTarget.position;

        SetGroupsAlpha(tutorialGroups, 0f);
        SetGroupsInteraction(tutorialGroups, true);

        ResetTutorialPages();

        UpdateTutorialButtons();

        // The shared overlay stays visible.

        panelTween = DOTween.Sequence().SetUpdate(true);

        panelTween.Append(
            tutorialPanel.DOMove(openTarget.position, duration)
                .SetEase(Ease.OutCubic)
        );

        FadeGroupsIn(panelTween, tutorialGroups);
    }


    // ----------------------------------
    // CLOSE TUTORIAL
    // ----------------------------------

    public void CloseTutorial()
    {
        if (!isTutorialOpen) return;

        panelTween?.Kill();
        pageTween?.Kill();

        isPageTurning = false;

        SetGroupsInteraction(tutorialGroups, false);
        SetTutorialPagesInteraction(false);

        panelTween = DOTween.Sequence().SetUpdate(true);

        panelTween.Append(
            tutorialPanel.DOMove(closedTarget.position, duration)
                .SetEase(Ease.InCubic)
        );

        FadeGroupsOut(panelTween, tutorialGroups);

        // Hide all tutorial pages together.
        foreach (CanvasGroup page in tutorialPages)
        {
            if (page == null) continue;

            panelTween.Join(page.DOFade(0f, duration));
        }

        panelTween.OnComplete(() =>
        {
            tutorialPanel.gameObject.SetActive(false);

            isTutorialOpen = false;

            // Settings is still open underneath.
            SetGroupsInteraction(settingsGroups, true);

            ResetTutorialPages();
            UpdateTutorialButtons();
        });
    }


    // ----------------------------------
    // TUTORIAL PAGE NAVIGATION
    // ----------------------------------

    public void NextTutorialPage()
    {
        if (!isTutorialOpen || isPageTurning) return;

        if (currentPage >= tutorialPages.Length - 1)
            return;

        ShowTutorialPage(currentPage + 1);
    }


    public void PreviousTutorialPage()
    {
        if (!isTutorialOpen || isPageTurning) return;

        if (currentPage <= 0)
            return;

        ShowTutorialPage(currentPage - 1);
    }


    private void ShowTutorialPage(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= tutorialPages.Length)
            return;

        if (tutorialPages[pageIndex] == null)
            return;

        pageTween?.Kill();

        isPageTurning = true;

        CanvasGroup oldPage = tutorialPages[currentPage];
        CanvasGroup newPage = tutorialPages[pageIndex];

        // Disable the previous page immediately.
        if (oldPage != null)
        {
            oldPage.interactable = false;
            oldPage.blocksRaycasts = false;
        }

        // Enable the new page immediately.
        newPage.alpha = 0f;
        newPage.interactable = true;
        newPage.blocksRaycasts = true;

        currentPage = pageIndex;

        UpdateTutorialButtons();

        // Fade old and new pages simultaneously.
        pageTween = DOTween.Sequence().SetUpdate(true);

        if (oldPage != null)
            pageTween.Append(oldPage.DOFade(0f, duration * 0.5f));

        pageTween.Join(
            newPage.DOFade(1f, duration * 0.5f)
        );

        pageTween.OnComplete(() =>
        {
            SetTutorialPagesInteraction(false);

            newPage.interactable = true;
            newPage.blocksRaycasts = true;

            isPageTurning = false;
            UpdateTutorialButtons();
        });
    }


    // ----------------------------------
    // TUTORIAL PAGE SETUP
    // ----------------------------------

    private void ResetTutorialPages()
    {
        currentPage = 0;

        for (int i = 0; i < tutorialPages.Length; i++)
        {
            if (tutorialPages[i] == null) continue;

            tutorialPages[i].alpha = i == 0 ? 1f : 0f;
            tutorialPages[i].interactable = false;
            tutorialPages[i].blocksRaycasts = false;
        }

        if (tutorialPages.Length > 0 && tutorialPages[0] != null)
        {
            tutorialPages[0].interactable = true;
            tutorialPages[0].blocksRaycasts = true;
        }
    }


    private void SetTutorialPagesInteraction(bool enabled)
    {
        for (int i = 0; i < tutorialPages.Length; i++)
        {
            if (tutorialPages[i] == null) continue;

            bool isCurrentPage = enabled && i == currentPage;

            tutorialPages[i].interactable = isCurrentPage;
            tutorialPages[i].blocksRaycasts = isCurrentPage;
        }
    }


    private void UpdateTutorialButtons()
    {
        if (previousButton != null)
            previousButton.interactable = currentPage > 0;

        if (nextButton != null)
            nextButton.interactable =
                currentPage < tutorialPages.Length - 1;
    }


    // ----------------------------------
    // CANVAS GROUP HELPERS
    // ----------------------------------

    private void SetGroupsAlpha(CanvasGroup[] groups, float alpha)
    {
        foreach (CanvasGroup group in groups)
        {
            if (group == null) continue;

            group.alpha = alpha;
        }
    }


    private void SetGroupsInteraction(CanvasGroup[] groups, bool enabled)
    {
        foreach (CanvasGroup group in groups)
        {
            if (group == null) continue;

            group.interactable = enabled;
            group.blocksRaycasts = enabled;
        }
    }


    private void FadeGroupsIn(Sequence sequence, CanvasGroup[] groups)
    {
        foreach (CanvasGroup group in groups)
        {
            if (group == null) continue;

            sequence.Join(group.DOFade(1f, duration));
        }
    }


    private void FadeGroupsOut(Sequence sequence, CanvasGroup[] groups)
    {
        foreach (CanvasGroup group in groups)
        {
            if (group == null) continue;

            sequence.Join(group.DOFade(0f, duration));
        }
    }

    // ----------------------------------
    // RETURN TO MAIN MENU
    // ----------------------------------

    public void ReturnToMainMenu()
    {
        if (GameOpeningTransitionController.Instance == null)
        {
            Debug.LogError("No active transition controller found!");
            return;
        }

        panelTween?.Kill();
        pageTween?.Kill();

        Time.timeScale = 1f;
        isPaused = false;
        isTutorialOpen = false;
        isPageTurning = false;

        GameOpeningTransitionController.Instance
            .LoadSceneWithTransition("MainMenu");
    }

    private void OnDestroy()
    {
        panelTween?.Kill();
        pageTween?.Kill();

        Time.timeScale = 1f;
    }
}
