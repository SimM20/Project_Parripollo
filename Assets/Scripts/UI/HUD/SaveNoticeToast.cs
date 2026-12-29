using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cartel breve arriba de la pantalla cuando el guardado falla, no se puede abrir o se recuperó de un respaldo
/// (<see cref="GameSaveFile.NoticeRaised"/>). No bloquea clicks ni toma foco.
/// Se crea solo la primera vez que hace falta, sin setup de escena, y vive en DontDestroyOnLoad.
/// Queda por debajo del velo de <see cref="SceneFadeIn"/>, y su tiempo no corre mientras la pantalla funde a negro.
/// </summary>
public sealed class SaveNoticeToast : MonoBehaviour
{
    private const float VisibleSeconds = 4f;
    private const float FadeSeconds = 0.25f;
    private const int CanvasSortingOrder = 30900;
    private const string FontResource = "ParripolloPixel SDF";
    private static readonly Color PanelColor = new Color(0.16f, 0.08f, 0.05f, 0.96f);
    private static readonly Color TextColor = new Color(1f, 0.93f, 0.78f, 1f);

    private static SaveNoticeToast instance;

    private CanvasGroup group;
    private Canvas canvas;
    private TextMeshProUGUI label;
    private float elapsed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        instance = null;
        GameSaveFile.NoticeRaised -= Show;
        GameSaveFile.NoticeRaised += Show;
    }

    private static string KeyFor(GameSaveFile.Notice notice)
    {
        switch (notice)
        {
            case GameSaveFile.Notice.LoadBlocked: return "save.notice.blocked";
            case GameSaveFile.Notice.RecoveredFromBackup: return "save.notice.recovered";
            case GameSaveFile.Notice.Unrecoverable: return "save.notice.lost";
            default: return "save.notice.failed";
        }
    }

    private static void Show(GameSaveFile.Notice notice)
    {
        if (!Application.isPlaying)
            return;

        if (instance == null)
            instance = Create();

        instance.label.text = Loc.Get(KeyFor(notice));
        instance.elapsed = 0f;
        instance.canvas.enabled = true;
        instance.enabled = true;
    }

    private static SaveNoticeToast Create()
    {
        var go = new GameObject("SaveNoticeToast");
        DontDestroyOnLoad(go);

        SaveNoticeToast toast = go.AddComponent<SaveNoticeToast>();
        toast.canvas = go.AddComponent<Canvas>();
        toast.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        toast.canvas.sortingOrder = CanvasSortingOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        toast.group = go.AddComponent<CanvasGroup>();
        toast.group.alpha = 0f;
        toast.group.blocksRaycasts = false;
        toast.group.interactable = false;

        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(go.transform, false);
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -104f); // debajo de la barra del HUD de GameScene
        panelRect.sizeDelta = new Vector2(760f, 76f);
        Image background = panel.AddComponent<Image>();
        background.color = PanelColor;
        background.raycastTarget = false;

        var text = new GameObject("Label", typeof(RectTransform));
        text.transform.SetParent(panel.transform, false);
        RectTransform textRect = (RectTransform)text.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(28f, 14f);
        textRect.offsetMax = new Vector2(-28f, -14f);

        toast.label = text.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(FontResource);
        if (font != null)
            toast.label.font = font;
        toast.label.color = TextColor;
        toast.label.alignment = TextAlignmentOptions.Center;
        toast.label.enableAutoSizing = true;
        toast.label.fontSizeMin = 18f;
        toast.label.fontSizeMax = 34f;
        toast.label.raycastTarget = false;
        return toast;
    }

    private void Update()
    {
        // Muchos guardados ocurren justo al cambiar de escena: sin esto el cartel se iría tapado por el velo.
        if (SceneFadeIn.IsFadingOut)
            return;

        elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        group.alpha = Mathf.Min(
            Mathf.Clamp01(elapsed / FadeSeconds),
            Mathf.Clamp01((VisibleSeconds - elapsed) / FadeSeconds));

        if (elapsed < VisibleSeconds)
            return;

        canvas.enabled = false;
        enabled = false;
    }
}
