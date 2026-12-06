
using UnityEngine;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;

public class NPCInteractable : MonoBehaviour
{
    [Header("NPC Dialogue")]
    public string npcName = "Friendly Cat";

    [TextArea(2, 5)]
    public string[] dialogueLines;

    [Header("Interaction UI")]
    public GameObject interactionPrompt;
    public GameObject dialoguePanel;

    [Header("Dialogue Text")]
    public TMP_Text npcNameText;
    public TMP_Text npcDialogueText;
    public TMP_Text continueText;

    [Header("Animation")]
    public float typingSpeed = 0.03f;
    [SerializeField] private float panelAnimationDuration = 0.25f;
    [SerializeField] private float panelSlideOffset = 35f;

    private readonly HashSet<Collider> playerColliders = new HashSet<Collider>();

    private bool playerNearby = false;
    private bool dialogueOpen = false;

    private int currentLine = 0;
    private Tween dialogueTween;
    private Tween panelTween;
    private RectTransform dialoguePanelTransform;
    private CanvasGroup dialogueCanvasGroup;
    private Vector2 dialoguePanelVisiblePosition;

    private void Start()
    {
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        if (dialoguePanel != null)
        {
            dialoguePanelTransform = dialoguePanel.GetComponent<RectTransform>();
            dialogueCanvasGroup = dialoguePanel.GetComponent<CanvasGroup>();

            if (dialogueCanvasGroup == null)
                dialogueCanvasGroup = dialoguePanel.AddComponent<CanvasGroup>();

            if (dialoguePanelTransform != null)
                dialoguePanelVisiblePosition = dialoguePanelTransform.anchoredPosition;

            dialogueCanvasGroup.alpha = 0f;
            dialogueCanvasGroup.interactable = false;
            dialogueCanvasGroup.blocksRaycasts = false;
            dialoguePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!playerNearby) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (!dialogueOpen)
            {
                StartDialogue();
            }
            else
            {
                ContinueDialogue();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<CatController>() == null)
            return;

        playerColliders.Add(other);
        playerNearby = true;

        if (!dialogueOpen && interactionPrompt != null)
            interactionPrompt.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!playerColliders.Remove(other))
            return;

        playerNearby = playerColliders.Count > 0;

        if (!playerNearby)
        {
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);

            if (dialogueOpen)
                CloseDialogue();
        }
    }

    private void StartDialogue()
    {
        if (dialogueLines == null || dialogueLines.Length == 0)
        {
            Debug.LogWarning(npcName + " has no dialogue lines!");
            return;
        }

        dialogueOpen = true;
        currentLine = 0;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
            OpenDialoguePanel();
        }

        if (npcNameText != null)
            npcNameText.text = npcName;

        if (continueText != null)
            continueText.gameObject.SetActive(true);

        ShowCurrentLine();
    }


    private void ShowCurrentLine()
    {
        dialogueTween?.Kill();

        if (npcDialogueText == null)
            return;

        string line = dialogueLines[currentLine];

        npcDialogueText.text = line;
        npcDialogueText.maxVisibleCharacters = 0;

        dialogueTween = DOTween.To(
            () => npcDialogueText.maxVisibleCharacters,
            value => npcDialogueText.maxVisibleCharacters = value,
            line.Length,
            line.Length * typingSpeed
        ).SetEase(Ease.Linear);
    }


    private void ContinueDialogue()
    {
        // If the text is still typing, reveal it immediately.
        if (dialogueTween != null && dialogueTween.IsActive() && dialogueTween.IsPlaying())
        {
            dialogueTween.Complete();
            return;
        }

        currentLine++;

        if (currentLine >= dialogueLines.Length)
        {
            CloseDialogue();
            return;
        }

        ShowCurrentLine();
    }

    private void CloseDialogue()
    {
        dialogueTween?.Kill();
        dialogueTween = null;

        dialogueOpen = false;

        CloseDialoguePanel();

        if (interactionPrompt != null && playerNearby)
            interactionPrompt.SetActive(true);
    }

    private void OpenDialoguePanel()
    {
        if (dialoguePanelTransform == null || dialogueCanvasGroup == null)
            return;

        panelTween?.Kill();

        dialogueCanvasGroup.alpha = 0f;
        dialogueCanvasGroup.interactable = true;
        dialogueCanvasGroup.blocksRaycasts = true;
        dialoguePanelTransform.anchoredPosition =
            dialoguePanelVisiblePosition + Vector2.down * panelSlideOffset;

        panelTween = DOTween.Sequence()
            .Append(dialogueCanvasGroup.DOFade(1f, panelAnimationDuration))
            .Join(dialoguePanelTransform.DOAnchorPos(
                dialoguePanelVisiblePosition,
                panelAnimationDuration
            ).SetEase(Ease.OutCubic));
    }

    private void CloseDialoguePanel()
    {
        if (dialoguePanel == null)
            return;

        if (dialoguePanelTransform == null || dialogueCanvasGroup == null)
        {
            dialoguePanel.SetActive(false);
            return;
        }

        panelTween?.Kill();
        dialogueCanvasGroup.interactable = false;
        dialogueCanvasGroup.blocksRaycasts = false;

        panelTween = DOTween.Sequence()
            .Append(dialogueCanvasGroup.DOFade(0f, panelAnimationDuration))
            .Join(dialoguePanelTransform.DOAnchorPos(
                dialoguePanelVisiblePosition + Vector2.down * panelSlideOffset,
                panelAnimationDuration
            ).SetEase(Ease.InCubic))
            .OnComplete(() =>
            {
                if (dialoguePanel != null)
                {
                    dialoguePanel.SetActive(false);
                    dialoguePanelTransform.anchoredPosition = dialoguePanelVisiblePosition;
                }
            });
    }

    private void OnDestroy()
    {
        dialogueTween?.Kill();
        panelTween?.Kill();
    }
}
