using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class WaveProgressUI : MonoBehaviour
{
    public Slider progressSlider;
    public TextMeshProUGUI waveText;
    public TextMeshProUGUI enemyCountText;

    private void Start()
    {
        GameEvents.OnWaveProgressChanged += UpdateProgress;
        GameEvents.OnWaveStarted += OnWaveStarted;
        
        if (progressSlider != null)
        {
            progressSlider.value = 0;
        }
        
        if (waveText != null) waveText.alpha = 0;
        if (enemyCountText != null) enemyCountText.alpha = 0;
    }

    private void OnDestroy()
    {
        GameEvents.OnWaveProgressChanged -= UpdateProgress;
        GameEvents.OnWaveStarted -= OnWaveStarted;
    }

    private void OnWaveStarted(int waveNumber, int totalEnemies)
    {
        if (waveText != null)
        {
            waveText.DOKill();
            waveText.transform.DOKill();
            waveText.text = $"Wave {waveNumber}";
            waveText.alpha = 0;
            waveText.transform.localScale = Vector3.one * 0.5f;
            
            waveText.DOFade(1f, 0.5f).SetEase(Ease.OutQuad).SetLink(waveText.gameObject);
            waveText.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetLink(waveText.gameObject);
        }
        
        if (enemyCountText != null)
        {
            enemyCountText.DOKill();
            enemyCountText.alpha = 0;
            enemyCountText.DOFade(1f, 0.5f).SetDelay(0.2f).SetLink(enemyCountText.gameObject);
        }
        
        UpdateProgress(0, totalEnemies);
    }

    private void UpdateProgress(int enemiesKilled, int totalEnemies)
    {
        if (progressSlider != null)
        {
            progressSlider.DOKill();
            float targetValue = totalEnemies > 0 ? (float)enemiesKilled / totalEnemies : 0;
            progressSlider.DOValue(targetValue, 0.3f).SetEase(Ease.OutQuad).SetLink(progressSlider.gameObject);
        }

        if (enemyCountText != null)
        {
            enemyCountText.text = $"{enemiesKilled}/{totalEnemies}";
            
            if (enemiesKilled > 0)
            {
                enemyCountText.transform.DOKill();
                enemyCountText.transform.localScale = Vector3.one;
                enemyCountText.transform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 5, 0.5f).SetLink(enemyCountText.gameObject);
            }
        }
        
        if (enemiesKilled >= totalEnemies && totalEnemies > 0)
        {
            CelebrateWaveComplete();
        }
    }

    private void CelebrateWaveComplete()
    {
        if (progressSlider != null && progressSlider.fillRect != null)
        {
            Image fillImage = progressSlider.fillRect.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.DOKill();
                Color originalColor = fillImage.color;
                fillImage.DOColor(Color.yellow, 0.2f).SetLoops(3, LoopType.Yoyo).SetLink(fillImage.gameObject).OnComplete(() =>
                {
                    if (fillImage != null) fillImage.color = originalColor;
                });
            }
        }
        
        if (waveText != null)
        {
            waveText.transform.DOKill();
            waveText.transform.localScale = Vector3.one;
            waveText.transform.DOPunchScale(Vector3.one * 0.3f, 0.5f, 5, 0.5f).SetLink(waveText.gameObject);
        }
    }
}
