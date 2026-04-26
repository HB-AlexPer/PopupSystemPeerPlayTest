using Cysharp.Threading.Tasks;
using PopupSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopupSystem.Demo
{
    public sealed class AlertPopupView : PopupView<PopupConfig, AlertPayload>
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private TMP_Text _confirmLabel;
        [SerializeField] private TMP_Text _cancelLabel;

        protected override UniTask OnPayloadAppliedAsync()
        {
            if (_title != null) _title.text = Payload.Title;
            if (_body != null) _body.text = Payload.Body;
            if (_confirmLabel != null) _confirmLabel.text = string.IsNullOrEmpty(Payload.ConfirmLabel) ? "OK" : Payload.ConfirmLabel;

            bool hasCancel = !string.IsNullOrEmpty(Payload.CancelLabel);
            if (_cancelButton != null) _cancelButton.gameObject.SetActive(hasCancel);
            if (hasCancel && _cancelLabel != null) _cancelLabel.text = Payload.CancelLabel;
            return UniTask.CompletedTask;
        }

        protected override UniTask OnOpenedAsync()
        {
            if (_confirmButton != null) _confirmButton.onClick.AddListener(OnConfirmClicked);
            if (_cancelButton != null) _cancelButton.onClick.AddListener(OnCancelClicked);
            return UniTask.CompletedTask;
        }

        protected override UniTask OnClosingAsync()
        {
            if (_confirmButton != null) _confirmButton.onClick.RemoveListener(OnConfirmClicked);
            if (_cancelButton != null) _cancelButton.onClick.RemoveListener(OnCancelClicked);
            return UniTask.CompletedTask;
        }

        private void OnConfirmClicked() => Handle?.Close();
        private void OnCancelClicked() => Handle?.Close();
    }
}
