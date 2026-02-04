using System.Collections.Generic;
using Framework.Services;
using UnityEngine;
using UnityEngine.UIElements;

namespace Framework.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class UIService : BaseService
    {
        [SerializeField] private PanelSettings _panelSettings;
        [SerializeField] private StyleSheet _defaultStyleSheet;

        private UIDocument _document;
        private UITooltip _tooltip;
        private readonly Dictionary<string, VisualElement> _elements = new Dictionary<string, VisualElement>();

        public UIDocument Document => _document;
        public VisualElement Root => _document?.rootVisualElement;

        protected override void Awake()
        {
            base.Awake();
            InitializeDocument();
        }

        private void InitializeDocument()
        {
            _document = GetComponent<UIDocument>();

            if (_panelSettings != null)
            {
                _document.panelSettings = _panelSettings;
            }

            if (_defaultStyleSheet != null)
            {
                Root.styleSheets.Add(_defaultStyleSheet);
            }

            Root.style.flexGrow = 1;
            Root.pickingMode = PickingMode.Ignore;

            _tooltip = new UITooltip();
            Root.Add(_tooltip.Element);
        }

        private void Update()
        {
            _tooltip?.Update();
        }

        #region Element Registration

        /// <summary>
        /// Registers an element for management by name.
        /// </summary>
        public void Register(string name, VisualElement element)
        {
            if (string.IsNullOrEmpty(name))
            {
                Debug.LogWarning("[UIService] Cannot register element with null/empty name");
                return;
            }

            _elements[name] = element;
        }

        /// <summary>
        /// Unregisters an element by name.
        /// </summary>
        public void Unregister(string name)
        {
            _elements.Remove(name);
        }

        /// <summary>
        /// Gets a registered element by name.
        /// </summary>
        public VisualElement Get(string name)
        {
            _elements.TryGetValue(name, out var element);
            return element;
        }

        /// <summary>
        /// Gets a registered element by name, cast to the specified type.
        /// </summary>
        public T Get<T>(string name) where T : VisualElement
        {
            return Get(name) as T;
        }

        /// <summary>
        /// Checks if an element is registered.
        /// </summary>
        public bool IsRegistered(string name)
        {
            return _elements.ContainsKey(name);
        }

        #endregion

        #region Visibility

        /// <summary>
        /// Shows an element by name.
        /// </summary>
        public void Show(string name)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                element.style.display = DisplayStyle.Flex;
                element.style.visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// Hides an element by name.
        /// </summary>
        public void Hide(string name)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                element.style.display = DisplayStyle.None;
            }
        }

        /// <summary>
        /// Toggles visibility of an element by name.
        /// </summary>
        public void Toggle(string name)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                if (element.style.display == DisplayStyle.None)
                {
                    Show(name);
                }
                else
                {
                    Hide(name);
                }
            }
        }

        /// <summary>
        /// Checks if an element is visible.
        /// </summary>
        public bool IsVisible(string name)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                return element.style.display != DisplayStyle.None;
            }
            return false;
        }

        #endregion

        #region Interactability

        /// <summary>
        /// Enables interaction on an element.
        /// </summary>
        public void Enable(string name)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                element.SetEnabled(true);
                element.pickingMode = PickingMode.Position;
            }
        }

        /// <summary>
        /// Disables interaction on an element.
        /// </summary>
        public void Disable(string name)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                element.SetEnabled(false);
            }
        }

        /// <summary>
        /// Sets whether an element blocks pointer events.
        /// </summary>
        public void SetPickingMode(string name, PickingMode mode)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                element.pickingMode = mode;
            }
        }

        /// <summary>
        /// Checks if an element is enabled.
        /// </summary>
        public bool IsEnabled(string name)
        {
            if (_elements.TryGetValue(name, out var element))
            {
                return element.enabledSelf;
            }
            return false;
        }

        #endregion

        #region Tooltip

        /// <summary>
        /// Shows a tooltip following the cursor.
        /// </summary>
        public void ShowTooltip(string text)
        {
            _tooltip.Show(text, UITooltipMode.FollowCursor);
        }

        /// <summary>
        /// Shows a tooltip anchored to a world position.
        /// </summary>
        public void ShowTooltipAtWorldPosition(string text, Transform anchor)
        {
            _tooltip.Show(text, UITooltipMode.WorldAnchor, anchor);
        }

        /// <summary>
        /// Hides the tooltip.
        /// </summary>
        public void HideTooltip()
        {
            _tooltip.Hide();
        }

        #endregion
    }
}
