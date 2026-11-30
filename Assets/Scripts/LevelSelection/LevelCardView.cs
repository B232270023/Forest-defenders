﻿using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LevelCardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image cardImage;
    [SerializeField] private Outline cardOutline;
    [SerializeField] private Image previewImage;
    [SerializeField] private TMP_Text levelNumberLabel;
    [SerializeField] private TMP_Text levelNameLabel;
    [SerializeField] private TMP_Text developmentStatusLabel;
    [SerializeField] private TMP_Text availabilityLabel;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionLabel;

    private Action<LevelDefinition> onLaunch;
    private LevelDefinition definition;
    private Vector3 restingScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private Color restingCardColor;
    private Color restingOutlineColor;
    private bool isConfigured;

    private void Awake()
    {
        restingScale = transform.localScale;
        targetScale = restingScale;
        if (cardImage != null)
            restingCardColor = cardImage.color;
        if (cardOutline != null)
            restingOutlineColor = cardOutline.effectColor;
    }

    private void Update()
    {
        if (!isConfigured)
            return;

        float blend = 1f - Mathf.Exp(-13f * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, blend);
    }

    public void Configure(LevelDefinition level, bool unlocked, Sprite fallbackPreview, Action<LevelDefinition> launchHandler)
    {
        if (level == null)
            return;

        definition = level;
        onLaunch = launchHandler;
        isConfigured = true;
        restingScale = Vector3.one;
        targetScale = restingScale;
        restingCardColor = new Color32(35, 31, 23, 248);
        restingOutlineColor = new Color32(155, 111, 54, 255);

        if (cardImage != null)
            cardImage.color = restingCardColor;
        if (cardOutline != null)
            cardOutline.effectColor = restingOutlineColor;
        if (previewImage != null)
        {
            previewImage.sprite = level.PreviewImage != null ? level.PreviewImage : fallbackPreview;
            previewImage.color = level.LevelNumber == 1 ? Color.white : new Color(0.83f, 0.91f, 0.82f, 1f);
            previewImage.enabled = previewImage.sprite != null;
        }
        if (levelNumberLabel != null)
            levelNumberLabel.text = "LEVEL " + level.LevelNumber.ToString("00");
        if (levelNameLabel != null)
            levelNameLabel.text = level.DisplayName;
        bool completed = LevelUnlockProgress.HasCompleted(level.LevelNumber);
        bool canLaunch = level.AvailableForLaunch && unlocked && !string.IsNullOrWhiteSpace(level.SceneName);
        if (developmentStatusLabel != null)
        {
            developmentStatusLabel.text = completed ? "COMPLETED" : level.AvailableForLaunch ? "NOT CLEARED" : "IN DEVELOPMENT";
            developmentStatusLabel.color = completed ? new Color32(137, 204, 127, 255) : level.AvailableForLaunch ? new Color32(232, 204, 151, 255) : new Color32(225, 187, 112, 255);
        }

        string availabilityText = !level.AvailableForLaunch ? "COMING SOON" : !unlocked ? "LOCKED" : completed ? "PLAY AGAIN" : "READY TO PLAY";
        if (availabilityLabel != null)
        {
            availabilityLabel.text = availabilityText;
            availabilityLabel.color = canLaunch ? new Color32(156, 224, 141, 255) : new Color32(190, 176, 148, 255);
        }
        if (actionLabel != null)
            actionLabel.text = !level.AvailableForLaunch ? "COMING SOON" : !unlocked ? "LOCKED" : completed ? "PLAY AGAIN" : "PLAY LEVEL";

        if (actionButton != null)
        {
            actionButton.onClick.RemoveListener(HandleAction);
            actionButton.onClick.AddListener(HandleAction);
            actionButton.interactable = canLaunch;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = restingScale * 1.025f;
        if (cardImage != null)
            cardImage.color = new Color32(48, 40, 27, 255);
        if (cardOutline != null)
            cardOutline.effectColor = new Color32(244, 197, 105, 255);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = restingScale;
        if (cardImage != null)
            cardImage.color = restingCardColor;
        if (cardOutline != null)
            cardOutline.effectColor = restingOutlineColor;
    }

    private void HandleAction()
    {
        if (definition != null && definition.AvailableForLaunch && LevelUnlockProgress.IsUnlocked(definition))
            onLaunch?.Invoke(definition);
    }
}
