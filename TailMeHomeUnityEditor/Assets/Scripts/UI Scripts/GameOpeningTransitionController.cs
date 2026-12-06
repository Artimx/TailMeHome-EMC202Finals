
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;
using System.Collections;

public class GameOpeningTransitionController : MonoBehaviour
{
    public static GameOpeningTransitionController Instance { get; private set; }

    [Header("References")]
    public Image irisImage;

    [Header("Animation Settings")]
    public float closeDuration = 1f;
    public float openDuration = 1.2f;
    public float blackoutDuration = 0.3f;

    [Header("Main Menu")]
    [SerializeField] private string playButtonObjectName = "PlayBTN";
    [SerializeField] private string quitButtonObjectName = "QuitBTN";

    private Material irisMaterial;

    private static readonly int RadiusID =
        Shader.PropertyToID("_Radius");

    private bool isTransitioning = false;

    private void Awake()
    {
        // Prevent duplicate transition controllers.
        if (Instance != null && Instance != this)
        {
            Destroy(transform.root.gameObject);
            return;
        }

        Instance = this;

        // Keep the first controller alive between scenes.
        DontDestroyOnLoad(transform.root.gameObject);

        // Initialize the paw transition material.
        if (irisImage != null && irisImage.material != null)
        {
            irisMaterial = Instantiate(irisImage.material);
            irisImage.material = irisMaterial;

            irisMaterial.SetFloat(RadiusID, 1.5f);

            Debug.Log("IRIS MATERIAL INITIALIZED");
        }
        else
        {
            Debug.LogError("IRIS IMAGE OR MATERIAL IS MISSING!");
        }
    }

    private void Start()
    {
        ConnectMainMenuButtons();
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log("SCENE DETECTED: " + scene.name);

        if (scene.name == "MainMenu")
        {
            ConnectMainMenuButtons();
        }
    }

    // Automatically reconnect Main Menu buttons.
    private void ConnectMainMenuButtons()
    {
        // CONNECT PLAY BUTTON
        GameObject playObject =
            GameObject.Find(playButtonObjectName);

        if (playObject != null)
        {
            Button playButton = playObject.GetComponent<Button>();

            if (playButton != null)
            {
                playButton.onClick.RemoveListener(PlayGame);
                playButton.onClick.AddListener(PlayGame);

                Debug.Log("PLAY BUTTON CONNECTED!");
            }
            else
            {
                Debug.LogError("Play button has no Button component!");
            }
        }
        else
        {
            Debug.LogWarning("Could not find Play button!");
        }

        // CONNECT QUIT BUTTON
        GameObject quitObject =
            GameObject.Find(quitButtonObjectName);

        if (quitObject != null)
        {
            Button quitButton = quitObject.GetComponent<Button>();

            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(QuitGame);
                quitButton.onClick.AddListener(QuitGame);

                Debug.Log("QUIT BUTTON CONNECTED!");
            }
            else
            {
                Debug.LogError("Quit button has no Button component!");
            }
        }
        else
        {
            Debug.LogWarning("Could not find Quit button!");
        }
    }

    // PLAY GAME
    public void PlayGame()
    {
        LoadSceneWithTransition("Level1");
    }

    // SCENE TRANSITION
    public void LoadSceneWithTransition(string sceneName)
    {
        Debug.Log("Starting transition to: " + sceneName);

        if (isTransitioning)
            return;

        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        isTransitioning = true;

        Debug.Log("TRANSITION STARTED");

        if (irisImage == null || irisMaterial == null)
        {
            Debug.LogError("IRIS IMAGE OR MATERIAL IS MISSING!");
            isTransitioning = false;
            yield break;
        }

        irisImage.gameObject.SetActive(true);

        Debug.Log("IRIS IMAGE ACTIVATED");

        irisMaterial.SetFloat(RadiusID, 1.5f);

        Debug.Log("STARTING CLOSING ANIMATION");

        yield return irisMaterial.DOFloat(
            0f,
            RadiusID,
            closeDuration
        ).SetEase(Ease.InOutSine).WaitForCompletion();

        Debug.Log("CLOSING ANIMATION FINISHED");

        yield return new WaitForSeconds(blackoutDuration);

        Debug.Log("LOADING SCENE: " + sceneName);

        AsyncOperation operation =
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName);

        if (operation == null)
        {
            Debug.LogError("Could not load scene: " + sceneName);
            isTransitioning = false;
            yield break;
        }

        yield return operation;

        Debug.Log("SCENE LOADED");

        yield return null;

        Debug.Log("STARTING OPENING ANIMATION");

        yield return irisMaterial.DOFloat(
            1.5f,
            RadiusID,
            openDuration
        ).SetEase(Ease.InOutSine).WaitForCompletion();

        Debug.Log("OPENING ANIMATION FINISHED");

        irisImage.gameObject.SetActive(false);

        isTransitioning = false;
    }

    // QUIT GAME
    public void QuitGame()
    {
        Debug.Log("QUIT BUTTON CLICKED!");

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (irisMaterial != null)
        {
            Destroy(irisMaterial);
        }
    }
}
