using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Melhora o contraste e a legibilidade do menu sobre a cena 3D (estilo Subway Surfers):
/// 1) Adiciona um degradê escuro (scrim) da esquerda para a direita atrás do menu,
///    mantendo o personagem e a ponte visíveis sem poluir a tela.
/// 2) Adiciona um fundo escuro semitransparente atrás de cada botão preservando a borda dourada.
/// </summary>
public class MenuContrastEnhancer : MonoBehaviour
{
    [Header("Degradê de Fundo (Scrim)")]
    [SerializeField] private bool enableGradientScrim = true;
    [SerializeField] private Color scrimLeftColor = new Color(0.02f, 0.04f, 0.08f, 0.80f);
    [SerializeField] private Color scrimMidColor = new Color(0.02f, 0.04f, 0.08f, 0.35f);
    [SerializeField] private Color scrimRightColor = new Color(0.02f, 0.04f, 0.08f, 0.0f);
    [Range(0.2f, 1f)]
    [SerializeField] private float scrimCoverageWidth = 0.65f;

    [Header("Fundo dos Botões")]
    [SerializeField] private bool enableButtonBackdrops = true;
    [SerializeField] private Color buttonBackdropColor = new Color(0.03f, 0.05f, 0.10f, 0.65f);
    [SerializeField] private float backdropInset = 2f;

    private Texture2D gradientTexture;
    private bool initialized = false;

    private void Awake()
    {
        ApplyContrastEnhancements();
    }

    private void OnDestroy()
    {
        if (gradientTexture != null)
        {
            Destroy(gradientTexture);
            gradientTexture = null;
        }
    }

    public void ApplyContrastEnhancements()
    {
        if (initialized) return;
        initialized = true;

        if (enableGradientScrim)
            CreateGradientScrim();

        if (enableButtonBackdrops)
            AddBackdropsToButtons();
    }

    private void CreateGradientScrim()
    {
        if (transform.Find("MenuContrastScrim") != null) return;

        GameObject scrimObj = new GameObject("MenuContrastScrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        scrimObj.transform.SetParent(transform, false);
        scrimObj.transform.SetAsFirstSibling();

        RectTransform rect = scrimObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(scrimCoverageWidth, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        RawImage rawImage = scrimObj.GetComponent<RawImage>();
        rawImage.texture = BuildHorizontalGradientTexture();
        rawImage.raycastTarget = false;
    }

    private Texture2D BuildHorizontalGradientTexture()
    {
        const int width = 256;
        gradientTexture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int x = 0; x < width; x++)
        {
            float t = x / (float)(width - 1);
            Color c = t < 0.55f
                ? Color.Lerp(scrimLeftColor, scrimMidColor, t / 0.55f)
                : Color.Lerp(scrimMidColor, scrimRightColor, (t - 0.55f) / 0.45f);
            gradientTexture.SetPixel(x, 0, c);
        }

        gradientTexture.Apply();
        return gradientTexture;
    }

    private void AddBackdropsToButtons()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        foreach (Button btn in buttons)
        {
            if (btn == null) continue;
            if (btn.transform.Find("ContrastBackdrop") != null) continue;

            // Apenas adiciona fundo se o botão já tiver um Image (ex.: moldura transparente do SlimUI)
            Image btnImage = btn.GetComponent<Image>();
            if (btnImage == null) continue;

            GameObject backdrop = new GameObject("ContrastBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backdrop.transform.SetParent(btn.transform, false);
            backdrop.transform.SetAsFirstSibling();

            RectTransform rect = backdrop.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(backdropInset, backdropInset);
            rect.offsetMax = new Vector2(-backdropInset, -backdropInset);

            Image bgImage = backdrop.GetComponent<Image>();
            bgImage.color = buttonBackdropColor;
            bgImage.raycastTarget = false;
        }
    }
}
