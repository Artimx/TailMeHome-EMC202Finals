using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class OptionsManager : MonoBehaviour
{
    [SerializeField] private RectTransform optionsPanel;
    [SerializeField] private CanvasGroup optionsOverlay;
    [SerializeField] private CanvasGroup[] optionsGroup;

    [SerializeField] private RectTransform openTarget;
    [SerializeField] private RectTransform closedTarget;

    [SerializeField] private CanvasGroup gameOverlay;

    [SerializeField] private Button closeButton;

    [SerializeField] private float duration = 0.2f;

    private Sequence currentTween;

    private bool isOptionsOpen = false;

    private void Awake()
    {
        gameOverlay.alpha = 0f;
        gameOverlay.blocksRaycasts = false;
        gameOverlay.interactable = false;

        optionsPanel.position = closedTarget.position;

        optionsOverlay.alpha = 0f;
        optionsOverlay.blocksRaycasts = false;
        optionsOverlay.interactable = false;

        for (int i = 0; i < optionsGroup.Length; i++)
        {
            optionsGroup[i].alpha = 0f;
            optionsGroup[i].blocksRaycasts = false;
            optionsGroup[i].interactable = false;
        }

        closeButton.interactable = false;
    }

    public void openOptionsPanel()
    {
        isOptionsOpen = true;

        currentTween?.Kill();

        gameOverlay.blocksRaycasts = true;
        gameOverlay.interactable = true;

        optionsOverlay.blocksRaycasts = true;
        optionsOverlay.interactable = true;

        for (int i = 0; i < optionsGroup.Length; i++)
        {
            optionsGroup[i].interactable = true;
            optionsGroup[i].blocksRaycasts = true;
        }

        closeButton.interactable = true;

        currentTween = DOTween.Sequence().SetUpdate(true);

        currentTween.Append(gameOverlay.DOFade(1f, duration));

        currentTween.Join(optionsPanel.DOMove(openTarget.position, duration).SetEase(Ease.OutCubic));

        currentTween.Join(optionsOverlay.DOFade(1f, duration));

        for (int i = 0; i < optionsGroup.Length; i++)
        {
            currentTween.Append(optionsGroup[i].DOFade(1f, duration));
        }
    }

    public void closeOptionsPanel()
    {
        isOptionsOpen = false;

        currentTween?.Kill();

        for (int i = 0; i < optionsGroup.Length; i++)
        {
            optionsGroup[i].interactable = false;
            optionsGroup[i].blocksRaycasts = false;
        }

        closeButton.interactable = false;

        currentTween = DOTween.Sequence().SetUpdate(true);

        for (int i = 0; i < optionsGroup.Length; i++)
        {
            currentTween.Join(optionsGroup[i].DOFade(0f, duration));
        }

        currentTween.Join(optionsPanel.DOMove(closedTarget.position, duration).SetEase(Ease.InCubic));

        currentTween.Join(optionsOverlay.DOFade(0f, duration));

        currentTween.Join(gameOverlay.DOFade(0f, duration));

        currentTween.OnComplete(() =>
        {
            optionsOverlay.blocksRaycasts = false;
            optionsOverlay.interactable = false;

            gameOverlay.blocksRaycasts = false;
            gameOverlay.interactable = false;
        });
    }
}
