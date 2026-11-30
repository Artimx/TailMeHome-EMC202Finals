using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class HomepageDOTween : MonoBehaviour
{
    [Header("Settings Panel")]
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private CanvasGroup SettingsOverlay;
    [SerializeField] private CanvasGroup[] SettingsGroup;
    [SerializeField] private CanvasGroup TutorialButton;

    [Header("Credits Panel")]
    [SerializeField] private RectTransform creditsPanel;
    [SerializeField] private CanvasGroup CreditsOverlay;
    [SerializeField] private CanvasGroup[] CreditsGroup;
    [SerializeField] private CanvasGroup[] CreditsPages;

    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;

    private int currentPage = 0;

    [Header("General Components")]
    [SerializeField] private RectTransform openTarget;
    [SerializeField] private RectTransform closedTarget;
    [SerializeField] private CanvasGroup homepageOverlay;
    [SerializeField] private Button[] closeButtons;

    [Header("Animation Settings")]
    [SerializeField] private float duration = 0.2f;
    [SerializeField] private float stagger = 0.08f;

    private Sequence currentTween;

    private bool isSettingsOpen = false;
    private bool isCreditsOpen = false;

    private void Awake()
    {
        homepageOverlay.alpha = 0f;
        homepageOverlay.blocksRaycasts = false;
        homepageOverlay.interactable = false;

        settingsPanel.position = closedTarget.position;

        SettingsOverlay.alpha = 0f;
        SettingsOverlay.blocksRaycasts = false;
        SettingsOverlay.interactable = false;

        for (int i = 0; i < SettingsGroup.Length; i++)
        {
            SettingsGroup[i].alpha = 0f;
            SettingsGroup[i].blocksRaycasts = false;
            SettingsGroup[i].interactable = false;
        }

        creditsPanel.position = closedTarget.position;

        CreditsOverlay.alpha = 0f;
        CreditsOverlay.blocksRaycasts = false;
        CreditsOverlay.interactable = false;

        for (int i = 0; i < CreditsPages.Length; i++)
        {
            CreditsPages[i].alpha = 0f;
            CreditsPages[i].blocksRaycasts = false;
            CreditsPages[i].interactable = false;
        }

        if (CreditsPages.Length > 0)
        {
            CreditsPages[0].alpha = 1f;
            CreditsPages[0].blocksRaycasts = true;
            CreditsPages[0].interactable = true;
        }

        for (int i = 0; i < CreditsGroup.Length; i++)
        {
            CreditsGroup[i].alpha = 0f;
            CreditsGroup[i].blocksRaycasts = false;
            CreditsGroup[i].interactable = false;
        }

        foreach (Button button in closeButtons)
        {
            button.interactable = false;
        }
    }

    public void openSettingsPanel()
    {
        isSettingsOpen = true;

        currentTween?.Kill();

        homepageOverlay.blocksRaycasts = true;
        homepageOverlay.interactable = true;

        SettingsOverlay.blocksRaycasts = true;
        SettingsOverlay.interactable = true;

        for (int i = 0; i < SettingsGroup.Length; i++)
        {
            SettingsGroup[i].interactable = true;
            SettingsGroup[i].blocksRaycasts = true;
        }

        foreach (Button button in closeButtons)
        {
            button.interactable = true;
        }

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Append(homepageOverlay.DOFade(1f, duration));

        currentTween.Join(settingsPanel.DOMove(openTarget.position, duration).SetEase(Ease.OutCubic));

        currentTween.Join(SettingsOverlay.DOFade(1f, duration));

        for (int i = 0; i < SettingsGroup.Length; i++)
        {
            currentTween.Append(SettingsGroup[i].DOFade(1f, duration));
        }
    }

    public void closeSettingsPanel()
    {
        isSettingsOpen = false;

        currentTween?.Kill();

        for (int i = 0; i < SettingsGroup.Length; i++)
        {
            SettingsGroup[i].interactable = false;
            SettingsGroup[i].blocksRaycasts = false;
        }

        foreach (Button button in closeButtons)
        {
            button.interactable = false;
        }

        currentTween = DOTween.Sequence().SetUpdate(true);

        for (int i = 0; i < SettingsGroup.Length; i++)
        {
            currentTween.Join(SettingsGroup[i].DOFade(0f, duration));
        }

        currentTween.Join(settingsPanel.DOMove(closedTarget.position, duration).SetEase(Ease.InCubic));

        currentTween.Join(SettingsOverlay.DOFade(0f, duration));

        currentTween.Join(homepageOverlay.DOFade(0f, duration));

        currentTween.OnComplete(() =>
        {
            SettingsOverlay.blocksRaycasts = false;
            SettingsOverlay.interactable = false;

            homepageOverlay.blocksRaycasts = false;
            homepageOverlay.interactable = false;
        });
    }

    public void openCreditsPanel()
    {
        isCreditsOpen = true;

        currentTween?.Kill();

        homepageOverlay.blocksRaycasts = true;
        homepageOverlay.interactable = true;

        CreditsOverlay.blocksRaycasts = true;
        CreditsOverlay.interactable = true;

        for (int i = 0; i < CreditsGroup.Length; i++)
        {
            CreditsGroup[i].interactable = true;
            CreditsGroup[i].blocksRaycasts = true;
        }

        foreach (Button button in closeButtons)
        {
            button.interactable = true;
        }

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Append(homepageOverlay.DOFade(1f, duration));

        currentTween.Join(creditsPanel.DOMove(openTarget.position, duration).SetEase(Ease.OutCubic));

        currentTween.Join(CreditsOverlay.DOFade(1f, duration));

        for (int i = 0; i < CreditsGroup.Length; i++)
        {
            currentTween.Append(CreditsGroup[i].DOFade(1f, duration));
        }
    }

    public void nextCreditPage()
    {
        if (currentPage >= CreditsPages.Length - 1)
        {
            return;
        }

        changeCreditPages(currentPage + 1);
    }

    public void prevCreditPage()
    {
        if (currentPage <= 0)
        {
            return;
        }

        changeCreditPages(currentPage - 1);
    }

    private void changeCreditPages(int newPage)
    {
        currentTween?.Kill();

        int oldPage = currentPage;
        currentPage = newPage;

        CreditsPages[oldPage].blocksRaycasts = false;
        CreditsPages[oldPage].interactable = false;

        CreditsPages[currentPage].alpha = 0f;
        CreditsPages[currentPage].blocksRaycasts = true;
        CreditsPages[currentPage].interactable = true;

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Append(CreditsPages[oldPage].DOFade(0f, duration));
        currentTween.Join(CreditsPages[currentPage].DOFade(1f, duration));

        updateCreditsButtons();
    }

    private void updateCreditsButtons()
    {
        previousButton.interactable = currentPage > 0;

        nextButton.interactable = currentPage < CreditsPages.Length - 1;
    }

    public void closeCreditsPanel()
    {
        isCreditsOpen = false;

        currentTween?.Kill();

        for (int i = 0; i < CreditsGroup.Length; i++)
        {
            CreditsGroup[i].interactable = false;
            CreditsGroup[i].blocksRaycasts = false;
        }

        foreach (Button button in closeButtons)
        {
            button.interactable = false;
        }

        currentTween = DOTween.Sequence().SetUpdate(true);

        for (int i = 0; i < CreditsGroup.Length; i++)
        {
            currentTween.Join(CreditsGroup[i].DOFade(0f, duration));
        }

        currentTween.Join(creditsPanel.DOMove(closedTarget.position, duration).SetEase(Ease.InCubic));

        currentTween.Join(CreditsOverlay.DOFade(0f, duration));

        currentTween.Join(homepageOverlay.DOFade(0f, duration));

        currentTween.OnComplete(() =>
        {
            CreditsOverlay.blocksRaycasts = false;
            CreditsOverlay.interactable = false;

            homepageOverlay.blocksRaycasts = false;
            homepageOverlay.interactable = false;
        });
    }

    private void OnDestroy()
    {
        currentTween?.Kill();
    }
}
