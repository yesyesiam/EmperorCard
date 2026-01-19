using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PlayerCounter : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;

    private string label = "players:";


    private void OnEnable()
    {
        SimpleEventBus.Instance.OnPlayerCountChanged += SetCount;
        SetCount(0);
    }

    private void OnDisable()
    {
        SimpleEventBus.Instance.OnPlayerCountChanged -= SetCount;
    }

    public void SetCount(int count) => text.text = $"{label} {count}/2";

    public void Show() => text.gameObject.SetActive(true);

    public void Hide() => text.gameObject.SetActive(false);
}
