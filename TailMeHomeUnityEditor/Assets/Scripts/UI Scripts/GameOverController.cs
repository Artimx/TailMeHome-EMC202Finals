
using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class GameOverController : MonoBehaviour
{
    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;

    [Header("Animation Settings")]
    [SerializeField] private float fadeDuration = 0.35f;
    [SerializeField] private float scaleDuration = 0.45f;
    [SerializeField] private float startingScale = 0.85f;

    private CanvasGroup canvasGroup;
    private RectTransform panelTransform;
    private Vector3 originalScale;

    private bool isGameOver = false;
    private Sequence gameOverTween;

    private void Awake()
    {
        if (gameOverPanel == null)
        {
            Debug.LogError("Game Over Panel is not assigned!");
            return;
        }

        panelTransform = gameOverPanel.GetComponent<RectTransform>();
        canvasGroup = gameOverPanel.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup = gameOverPanel.AddComponent<CanvasGroup>();
        }

        originalScale = panelTransform.localScale;

        gameOverPanel.SetActive(false);
        canvasGroup.alpha = 0f;
    }

    public void ShowGameOver()
    {
        if (isGameOver)
            return;

        isGameOver = true;

        Debug.Log("GAME OVER!");

        gameOverPanel.SetActive(true);

        // Prepare the entrance animation.
        canvasGroup.alpha = 0f;
        panelTransform.localScale = originalScale * startingScale;

        // Freeze gameplay.
        Time.timeScale = 0f;

        // Animate even while the game is paused.
        gameOverTween = DOTween.Sequence()
            .SetUpdate(true)
            .Append(canvasGroup.DOFade(1f, fadeDuration))
            .Join(
                panelTransform.DOScale(
                    originalScale,
                    scaleDuration
                ).SetEase(Ease.OutBack)
            );
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        string currentScene =
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        if (GameOpeningTransitionController.Instance != null)
        {
            GameOpeningTransitionController.Instance
                .LoadSceneWithTransition(currentScene);
        }
        else
        {
            Debug.LogError("Transition Controller not found!");
        }
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        if (GameOpeningTransitionController.Instance != null)
        {
            GameOpeningTransitionController.Instance
                .LoadSceneWithTransition("MainMenu");
        }
        else
        {
            Debug.LogError("Transition Controller not found!");
        }
    }

    private void OnDestroy()
    {
        gameOverTween?.Kill();
    }
}
