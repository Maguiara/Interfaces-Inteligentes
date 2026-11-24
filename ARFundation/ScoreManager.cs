using TMPro;
using UnityEngine;
using UnityEngine.UI;

/**
 * Lleva la puntuación y la muestra en pantalla.
 * Asigna un texto TextMeshPro (UI) en ScoreText; si lo dejas vacío,
 * crea él solo un Canvas con un texto en la esquina superior izquierda.
 */
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public TMP_Text ScoreText;
    public int Score { get; private set; }

    private Text m_FallbackText;

    private void Awake()
    {
        Instance = this;
        if (ScoreText == null) CreateFallbackText();
        Refresh();
    }

    public void AddPoints(int amount)
    {
        Score += amount;
        Refresh();
    }

    private void Refresh()
    {
        var text = "Puntos: " + Score;
        if (ScoreText != null) ScoreText.text = text;
        if (m_FallbackText != null) m_FallbackText.text = text;
    }

    private void CreateFallbackText()
    {
        var canvasGo = new GameObject("Score Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);

        var textGo = new GameObject("Score Text", typeof(Text));
        textGo.transform.SetParent(canvasGo.transform, false);
        m_FallbackText = textGo.GetComponent<Text>();
        m_FallbackText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        m_FallbackText.fontSize = 72;
        m_FallbackText.color = Color.white;

        var rt = m_FallbackText.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(40, -80);
        rt.sizeDelta = new Vector2(800, 120);
    }
}
