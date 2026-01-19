using DG.Tweening;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GameResultsUI : MonoBehaviour
{
    private AudioSource _audioSource;
    [SerializeField] private AudioClip resultsSound;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;

    [SerializeField] private TextMeshProUGUI gameStartText;

    [SerializeField] private float duration = 1.5f;
    [SerializeField] private string message = "ИГРА НАЧАЛАСЬ";
    public Ease scaleEase = Ease.OutQuad;

    private void OnEnable()
    {
        SimpleEventBus.Instance.PlayerWon += ShowWin;
        SimpleEventBus.Instance.PlayerDead += ShowLose;

        SimpleEventBus.Instance.NewGameStarted += ShowGameStart;
    }

    private void OnDisable()
    {
        SimpleEventBus.Instance.PlayerWon -= ShowWin;
        SimpleEventBus.Instance.PlayerDead -= ShowLose;

        SimpleEventBus.Instance.NewGameStarted -= ShowGameStart;
    }

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }

    public void ShowWin()
    {
        winPanel.SetActive(true);
        losePanel.SetActive(false);

        _audioSource.PlayOneShot(resultsSound);
    }

    public void ShowLose()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(true);

        _audioSource.PlayOneShot(resultsSound);
    }

    public void HideAllPanels()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }

    public void ShowGameStart()
    {
        ShowStartText();
        HideAllPanels();
    }

    [ContextMenu("Show Text")]
    public void ShowStartText()
    {
        // 1. Начальные настройки
        gameStartText.text = message;
        gameStartText.transform.localScale = Vector3.one * 0.7f;
        gameStartText.alpha = 0f;
        gameStartText.gameObject.SetActive(true);

        // 2. НЕПРЕРЫВНОЕ УВЕЛИЧЕНИЕ (на протяжении всего времени)
        gameStartText.transform.DOScale(1.4f, duration).SetEase(scaleEase);

        // 3. ПОЯВЛЕНИЕ И ИСЧЕЗНОВЕНИЕ (Fade In -> Stay -> Fade Out)
        Sequence fadeSequence = DOTween.Sequence();

        float fadeTime = duration * 0.3f; // 30% времени на появление
        float stayTime = duration * 0.4f; // 40% времени текст полностью виден
        float fadeOutTime = duration * 0.3f; // 30% времени на исчезновение

        fadeSequence.Append(gameStartText.DOFade(1, fadeTime).SetEase(Ease.OutQuad)); // Появление
        fadeSequence.AppendInterval(stayTime);                                       // Задержка в "1"
        fadeSequence.Append(gameStartText.DOFade(0, fadeOutTime).SetEase(Ease.InQuad)); // Исчезновение

        fadeSequence.OnComplete(() => gameStartText.gameObject.SetActive(false));
    }
}
