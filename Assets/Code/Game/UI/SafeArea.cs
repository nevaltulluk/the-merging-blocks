using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MergingBlocks.Game.UI
{
    // Keeps UI out of the notch, rounded corners and home indicator. Every scene's screen-space canvas
    // gets this automatically on load: its children are moved into stretched "SafeArea" groups whose
    // anchors follow Screen.safeArea, so anything anchored to an edge lands inside the safe rect.
    //
    // Full-bleed pieces stay where they are so they still cover the whole screen:
    //   - art sized to cover its parent (an AspectRatioFitter set to Envelope Parent: the menu and
    //     splash backgrounds);
    //   - stretched overlays with a graphic, directly or down stretched children (the result panel's
    //     dim, the settings panel's dim) - their own children are wrapped instead, so the dim covers
    //     everything but the card sits in the safe rect.
    // Siblings are grouped in runs so draw order never changes.
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        public const string GroupName = "SafeArea";

        private RectTransform _rect;
        private Rect _applied;
        private Vector2Int _screen;

        // Screen.safeArea in screen pixels, normalised to 0..1.
        public static Rect Normalized
        {
            get
            {
                Rect safe = Screen.safeArea;
                float w = Mathf.Max(1, Screen.width);
                float h = Mathf.Max(1, Screen.height);
                return Rect.MinMaxRect(safe.xMin / w, safe.yMin / h, safe.xMax / w, safe.yMax / h);
            }
        }

        private void Awake() => _rect = (RectTransform)transform;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != _applied || Screen.width != _screen.x || Screen.height != _screen.y)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_rect == null)
            {
                _rect = (RectTransform)transform;
            }

            _applied = Screen.safeArea;
            _screen = new Vector2Int(Screen.width, Screen.height);

            Rect n = Normalized;
            _rect.anchorMin = n.min;
            _rect.anchorMax = n.max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace)
                    {
                        Wrap(canvas.transform);
                    }
                }
            }
        }

        private static void Wrap(Transform container)
        {
            if (container.GetComponentInChildren<SafeArea>(true) != null)
            {
                return;
            }

            var children = new List<Transform>();
            foreach (Transform child in container)
            {
                children.Add(child);
            }

            RectTransform group = null;
            foreach (Transform child in children)
            {
                if (IsFullBleed(child, out bool wrapInside))
                {
                    group = null;
                    if (wrapInside)
                    {
                        Wrap(child);
                    }

                    continue;
                }

                if (group == null)
                {
                    group = CreateGroup(container, child.GetSiblingIndex());
                }

                child.SetParent(group, false);
            }
        }

        private static bool IsFullBleed(Transform child, out bool wrapInside)
        {
            wrapInside = false;
            if (child.TryGetComponent(out AspectRatioFitter fitter)
                && fitter.aspectMode == AspectRatioFitter.AspectMode.EnvelopeParent)
            {
                return true;
            }

            if (IsStretched(child) && HasFullScreenGraphic(child))
            {
                wrapInside = true;
                return true;
            }

            return false;
        }

        // A stretched graphic on this object, or down a chain of stretched children (a panel root whose
        // dim sits a level or two down, like the settings panel).
        private static bool HasFullScreenGraphic(Transform node)
        {
            if (node.GetComponent<Graphic>() != null)
            {
                return true;
            }

            foreach (Transform child in node)
            {
                if (IsStretched(child) && HasFullScreenGraphic(child))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsStretched(Transform node) =>
            node is RectTransform rect && rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one;

        private static RectTransform CreateGroup(Transform parent, int siblingIndex)
        {
            var go = new GameObject(GroupName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.SetSiblingIndex(siblingIndex);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            go.AddComponent<SafeArea>();
            return rect;
        }
    }
}
