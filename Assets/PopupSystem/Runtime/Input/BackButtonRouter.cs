using UnityEngine;
using UnityEngine.InputSystem;

namespace PopupSystem
{
    [DisallowMultipleComponent]
    public sealed class BackButtonRouter : MonoBehaviour
    {
        [SerializeField] private bool _listenToEscape = true;

        private IPopupService _service;

        public void Initialize(IPopupService service) => _service = service;

        private void Update()
        {
            if (_service == null || !_listenToEscape) return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                _service.TryRequestBack();
        }
    }
}
