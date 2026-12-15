using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>Simple fade-to-dark between scenes. Uses unscaled time so it works while paused.</summary>
    public sealed class SceneTransition : MonoBehaviour
    {
        private const float FadeOut = .35f, FadeIn = .45f;
        private static SceneTransition instance;
        private CanvasGroup group;
        private bool busy;

        public static bool IsBusy => instance && instance.busy;

        public static void Load(string sceneOrPath)
        {
            Ensure();
            if (instance.busy) return;
            instance.StartCoroutine(instance.Run(sceneOrPath));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FirstScene()
        {
            Ensure();
            instance.group.alpha = 1f;
            instance.StartCoroutine(instance.Fade(1f, 0f, FadeIn));
        }

        private static void Ensure()
        {
            if (instance) return;
            var go = new GameObject("[Scene Transition]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneTransition>();
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            go.AddComponent<GraphicRaycaster>();
            instance.group = go.AddComponent<CanvasGroup>();
            var img = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var rt = (RectTransform)img.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.color = new Color32(0x1B, 0x19, 0x16, 0xFF);
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
        }

        private IEnumerator Run(string scene)
        {
            busy = true;
            group.blocksRaycasts = true;
            yield return Fade(group.alpha, 1f, FadeOut);
            Time.timeScale = 1f;
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            yield return Fade(1f, 0f, FadeIn);
            group.blocksRaycasts = false;
            busy = false;
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
