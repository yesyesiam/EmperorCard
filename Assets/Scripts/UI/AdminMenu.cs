using System;
using UnityEngine;
using UnityEngine.UI;

public class AdminMenu : MonoBehaviour
{
    [SerializeField] private Button adminButton;

    public Action OnAdminButtonClick;

    private void OnEnable()
    {
        adminButton.onClick.AddListener(HandleClick);
    }

    private void OnDisable()
    {
        adminButton.onClick.RemoveListener(HandleClick);
    }

    private void HandleClick()
    {
        OnAdminButtonClick?.Invoke();
    }

    public void ShowMenu(bool state)
    {
        adminButton.gameObject.SetActive(state);
    }
}
