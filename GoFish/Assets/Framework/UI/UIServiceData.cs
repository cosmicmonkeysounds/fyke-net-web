using Framework.Data;
using Framework.Services;
using UnityEngine;
using UnityEngine.UIElements;

namespace Framework.UI
{
    [CreateAssetMenu(fileName = "New UI Service Data", menuName = "Framework/UI Service Data", order = 0)]
    public class UIServiceData : ServiceData
    {
        public new UIService Instance { get; protected set;  }
        public UIDocument Document => Instance?.Document;
        public VisualElement Root => Instance?.Root;

        #region Element Registration

        public void Register(string name, VisualElement element)
        {
            Instance?.Register(name, element);
        }

        public void Unregister(string name)
        {
            Instance?.Unregister(name);
        }

        public VisualElement Get(string name)
        {
            return Instance?.Get(name);
        }

        public T Get<T>(string name) where T : VisualElement
        {
            return Instance?.Get<T>(name);
        }

        public bool IsRegistered(string name)
        {
            return Instance?.IsRegistered(name) ?? false;
        }

        #endregion

        #region Visibility

        public void Show(string name)
        {
            Instance?.Show(name);
        }

        public void Hide(string name)
        {
            Instance?.Hide(name);
        }

        public void Toggle(string name)
        {
            Instance?.Toggle(name);
        }

        public bool IsVisible(string name)
        {
            return Instance?.IsVisible(name) ?? false;
        }

        #endregion

        #region Interactability

        public void Enable(string name)
        {
            Instance?.Enable(name);
        }

        public void Disable(string name)
        {
            Instance?.Disable(name);
        }

        public void SetPickingMode(string name, PickingMode mode)
        {
            Instance?.SetPickingMode(name, mode);
        }

        public bool IsEnabled(string name)
        {
            return Instance?.IsEnabled(name) ?? false;
        }

        #endregion

        #region Tooltip

        public void ShowTooltip(string text)
        {
            Instance?.ShowTooltip(text);
        }

        public void ShowTooltipAtWorldPosition(string text, Transform anchor)
        {
            Instance?.ShowTooltipAtWorldPosition(text, anchor);
        }

        public void HideTooltip()
        {
            Instance?.HideTooltip();
        }

        #endregion
    }
}
