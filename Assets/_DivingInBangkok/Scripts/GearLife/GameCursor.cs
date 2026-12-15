using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

namespace DivingInBangkok
{
    /// <summary>Gear Life cursors: Arrow by default, Pointer over clickable UI, Grab while dragging sliders/scroll views.</summary>
    public sealed class GameCursor : MonoBehaviour
    {
        private const bool UseCustomCursor = false;
        public enum Kind { Arrow, Pointer, Grab, Busy, Look }
        private static readonly Vector2[] Hotspots = { new Vector2(6, 4), new Vector2(19, 5), new Vector2(24, 22), new Vector2(24, 24), new Vector2(24, 24) };
        private static readonly string[] Names = { "cursor_arrow", "cursor_pointer", "cursor_grab", "cursor_busy", "cursor_look" };
        private readonly Texture2D[] textures = new Texture2D[5];
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private PointerEventData pointer;
        private Kind current = (Kind)(-1);
        private bool dragging;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            // Custom cursors disabled: use the normal system cursor.
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            if (!UseCustomCursor) return;
            var go = new GameObject("[Game Cursor]");
            DontDestroyOnLoad(go);
            go.AddComponent<GameCursor>();
        }

        private void Awake()
        {
            for (int i = 0; i < Names.Length; i++) textures[i] = Resources.Load<Texture2D>("GearLifeCursors/" + Names[i]);
            Apply(Kind.Arrow);
        }

        private void Update()
        {
            if (!Cursor.visible || Mouse.current == null) return;
            Kind want = Kind.Arrow;
            if (SceneTransition.IsBusy) want = Kind.Busy;
            else
            {
                GameObject hit = HoveredObject();
                bool down = Mouse.current.leftButton.isPressed;
                if (!down) dragging = false;
                if (hit)
                {
                    bool drag = hit.GetComponentInParent<Slider>() || hit.GetComponentInParent<ScrollRect>() || hit.GetComponentInParent<Scrollbar>();
                    if (drag && down) dragging = true;
                    var sel = hit.GetComponentInParent<Selectable>();
                    if (dragging) want = Kind.Grab;
                    else if (sel && sel.IsInteractable()) want = Kind.Pointer;
                }
                else if (dragging) want = Kind.Grab;
            }
            Apply(want);
        }

        private GameObject HoveredObject()
        {
            var es = EventSystem.current;
            if (!es) return null;
            pointer ??= new PointerEventData(es);
            pointer.position = Mouse.current.position.ReadValue();
            hits.Clear();
            es.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        private void Apply(Kind kind)
        {
            if (kind == current) return;
            current = kind;
            Texture2D t = textures[(int)kind];
            if (t) Cursor.SetCursor(t, Hotspots[(int)kind], CursorMode.Auto);
        }
    }
}
