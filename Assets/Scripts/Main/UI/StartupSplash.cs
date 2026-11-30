using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Splash propio: muestra Resources/SplashScreen a pantalla completa al abrir el juego y lo desvanece
public class StartupSplash : MonoBehaviour
{
    const string SpritePath = "SplashScreen";
    const float HoldSeconds = 2f;
    const float FadeSeconds = 0.5f;

    CanvasGroup group;

    // Se crea solo una vez por ejecución, después de cargar la primera escena
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        Sprite sprite = Resources.Load<Sprite>(SpritePath);
        if (sprite == null) return;

        GameObject root = new GameObject("StartupSplash");
        DontDestroyOnLoad(root);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        root.AddComponent<GraphicRaycaster>();

        // Fondo negro que tapa el juego y bloquea los toques
        Image background = root.AddComponent<Image>();
        background.color = Color.black;

        // La imagen llena la pantalla sin deformarse (recorta lo que sobra)
        GameObject imageObject = new GameObject("Image", typeof(RectTransform));
        imageObject.transform.SetParent(root.transform, false);
        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        AspectRatioFitter fitter = imageObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = sprite.rect.width / sprite.rect.height;

        StartupSplash splash = root.AddComponent<StartupSplash>();
        splash.group = root.AddComponent<CanvasGroup>();
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(HoldSeconds);

        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / FadeSeconds;
            yield return null;
        }

        Destroy(gameObject);
    }
}
