using UnityEngine;
using UnityEngine.UIElements;

namespace Framework.UI
{
    public enum UITooltipMode
    {
        FollowCursor,
        WorldAnchor
    }

    /// <summary>
    /// Manages a tooltip element that can follow the cursor or anchor to a world position.
    /// </summary>
    public class UITooltip
    {
        private const string TooltipClass = "tooltip";
        private const string TooltipVisibleClass = "tooltip--visible";

        private readonly VisualElement _container;
        private readonly Label _label;

        private UITooltipMode _mode;
        private Transform _worldAnchor;
        private Camera _camera;
        private Vector2 _offset = new Vector2(15, 15);

        public VisualElement Element => _container;
        public bool IsVisible => _container.ClassListContains(TooltipVisibleClass);

        public UITooltip()
        {
            _container = new VisualElement();
            _container.name = "tooltip";
            _container.AddToClassList(TooltipClass);
            _container.pickingMode = PickingMode.Ignore;
            _container.style.position = Position.Absolute;
            _container.style.display = DisplayStyle.None;

            _label = new Label();
            _label.name = "tooltip-text";
            _label.AddToClassList("tooltip__text");
            _label.pickingMode = PickingMode.Ignore;
            _container.Add(_label);
        }

        /// <summary>
        /// Shows the tooltip with the specified text and mode.
        /// </summary>
        public void Show(string text, UITooltipMode mode, Transform worldAnchor = null)
        {
            _label.text = text;
            _mode = mode;
            _worldAnchor = worldAnchor;
            _camera = Camera.main;

            _container.style.display = DisplayStyle.Flex;
            _container.AddToClassList(TooltipVisibleClass);

            // Position immediately
            UpdatePosition();
        }

        /// <summary>
        /// Hides the tooltip.
        /// </summary>
        public void Hide()
        {
            _container.style.display = DisplayStyle.None;
            _container.RemoveFromClassList(TooltipVisibleClass);
            _worldAnchor = null;
        }

        /// <summary>
        /// Updates the tooltip position. Call this every frame when visible.
        /// </summary>
        public void Update()
        {
            if (!IsVisible) return;

            UpdatePosition();
        }

        private void UpdatePosition()
        {
            Vector2 position;

            switch (_mode)
            {
                case UITooltipMode.FollowCursor:
                    position = GetCursorPosition();
                    break;

                case UITooltipMode.WorldAnchor:
                    if (_worldAnchor == null || _camera == null)
                    {
                        Hide();
                        return;
                    }
                    position = GetWorldAnchorScreenPosition();
                    break;

                default:
                    return;
            }

            // Apply offset and clamp to screen bounds
            position += _offset;
            position = ClampToScreen(position);

            _container.style.left = position.x;
            _container.style.top = position.y;
        }

        private Vector2 GetCursorPosition()
        {
            // UI Toolkit uses top-left origin, same as Input.mousePosition after conversion
            var mousePos = Input.mousePosition;
            return new Vector2(mousePos.x, Screen.height - mousePos.y);
        }

        private Vector2 GetWorldAnchorScreenPosition()
        {
            var screenPos = _camera.WorldToScreenPoint(_worldAnchor.position);

            // Check if behind camera
            if (screenPos.z < 0)
            {
                Hide();
                return Vector2.zero;
            }

            // Convert to UI Toolkit coordinates (top-left origin)
            return new Vector2(screenPos.x, Screen.height - screenPos.y);
        }

        private Vector2 ClampToScreen(Vector2 position)
        {
            var panel = _container.panel;
            if (panel == null) return position;

            // Get container size (may need to wait a frame for layout)
            var width = _container.resolvedStyle.width;
            var height = _container.resolvedStyle.height;

            if (float.IsNaN(width)) width = 100;
            if (float.IsNaN(height)) height = 30;

            // Clamp to screen bounds
            position.x = Mathf.Clamp(position.x, 0, Screen.width - width);
            position.y = Mathf.Clamp(position.y, 0, Screen.height - height);

            return position;
        }

        /// <summary>
        /// Sets the offset from the cursor/anchor position.
        /// </summary>
        public void SetOffset(Vector2 offset)
        {
            _offset = offset;
        }
    }
}
