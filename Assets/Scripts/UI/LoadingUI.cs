using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LoadingUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI textLoading;
    [SerializeField] private TextMeshProUGUI textStatus;

    [SerializeField] private GameObject buttonsPanel;
    [SerializeField] private GameObject disconnectBtn;

    private void Awake()
    {
        Hide(); // Скрываем при старте
    }

    public void Show(string message = "Загрузка...")
    {
        panel.SetActive(true);
        textLoading.text = message;
        textStatus.text = "";
    }

    public void UpdateMessage(string message)
    {
        textLoading.text = message;
    }

    public void ShowSuccess(string message = "Успех! Игра началась.")
    {
        textLoading.text = "Загрузка завершена";
        textStatus.text = message;
        Invoke(nameof(Hide), 2f); // Автоматически скрыть через 2 секунды
    }

    public void ShowError(string errorMessage)
    {
        panel.SetActive(true);
        textLoading.text = "Ошибка!";
        textStatus.text = errorMessage;
        // Не скрываем автоматически — пусть игрок увидит ошибку
    }

    public void ShowButtons()
    {
        buttonsPanel.SetActive(true);
    }

    public void HideButtons()
    {
        buttonsPanel.SetActive(false);
    }

    public void DisconnectButton(bool state)
    {
        disconnectBtn.gameObject.SetActive(state);
    }

    public void Hide()
    {
        panel.SetActive(false);
    }
}
