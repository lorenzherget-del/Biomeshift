using System.Collections;
using UnityEngine;

public class CheckpointNotification : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private CanvasGroup banner;
    [SerializeField] private RectTransform bannerRect;
    [SerializeField] private TMPro.TMP_Text subtitle;
    [SerializeField] private GameObject resetButton;
    [SerializeField] private float enterDuration = 0.2f;
    [SerializeField] private float holdDuration = 2f;
    [SerializeField] private float exitDuration = 0.4f;
    private Coroutine animationRoutine;
    private Vector2 restPosition;

    private void Awake()
    {
        if (bannerRect != null)
        {
            restPosition = bannerRect.anchoredPosition;
        }
        if (resetButton != null)
        {
            resetButton.SetActive(false); 
        }
        Hide();
    }

    private void OnEnable()
    {
        if (manager == null) return;
        manager.CheckpointActivated += Show;
        manager.CheckpointProgressReset += Hide;
    }

    private void OnDisable()
    {
        if (manager != null)
        {
            manager.CheckpointActivated -= Show;
            manager.CheckpointProgressReset -= Hide;
        }
        Hide();
    }

    private void Show(int id)
    {
        if (GameSettings.IsHardcoreMode) return;

        Hide();
        if (subtitle != null)
        {
            subtitle.text = "CHECKPOINT " + id + "  /  PROGRESS SAVED";
        }
        animationRoutine = StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        for (float t = 0; t < enterDuration; t += Time.unscaledDeltaTime)
        {
            float f = Mathf.Clamp01(t / enterDuration);
            banner.alpha = f;
            bannerRect.anchoredPosition = restPosition + Vector2.up * Mathf.Lerp(24, 0, f);
            bannerRect.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, Mathf.SmoothStep(0, 1, f));
            yield return null;
        }
        banner.alpha = 1;
        bannerRect.localScale = Vector3.one;
        bannerRect.anchoredPosition = restPosition;
        yield return new WaitForSecondsRealtime(holdDuration);
        for (float t = 0; t < exitDuration; t += Time.unscaledDeltaTime)
        {
            banner.alpha = 1 - Mathf.Clamp01(t / exitDuration);
            yield return null;
        }
        banner.alpha = 0;
        animationRoutine = null;
    }

    private void Hide()
    {
        if (animationRoutine != null) StopCoroutine(animationRoutine);
        animationRoutine = null;
        if (banner != null) banner.alpha = 0;
        if (bannerRect != null)
        {
            bannerRect.anchoredPosition = restPosition;
            bannerRect.localScale = Vector3.one;
        }
    }
}