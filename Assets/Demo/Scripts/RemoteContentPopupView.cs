using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopupSystem.Demo
{
    public sealed class RemoteContentPopupView : PopupView<PopupConfig, RemoteContentPayload>
    {
        public static FakeRemoteBackend Backend; // injected by demo bootstrap before showing

        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _loadingLabel;
        [SerializeField] private Button _confirmButton;

        protected override async UniTask OnPayloadAppliedAsync()
        {
            // Show loading state immediately, then resolve content.
            if (_title != null) _title.text = "";
            if (_body != null) _body.text = "";
            if (_loadingLabel != null) _loadingLabel.gameObject.SetActive(true);

            var ct = this.GetCancellationTokenOnDestroy();
            try
            {
                if (Payload.ShouldFail)
                {
                    await UniTask.Delay(Payload.SimulatedLatencyMs, DelayType.Realtime, PlayerLoopTiming.Update, ct);
                    throw new System.IO.IOException("Simulated remote-content fetch failure");
                }

                var titleTask = Backend != null ? Backend.FetchAsync(Payload.TitleKey, Payload.SimulatedLatencyMs, ct) : UniTask.FromResult(Payload.TitleKey);
                var bodyTask = Backend != null ? Backend.FetchAsync(Payload.BodyKey, Payload.SimulatedLatencyMs, ct) : UniTask.FromResult(Payload.BodyKey);

                var (titleText, bodyText) = await UniTask.WhenAll(titleTask, bodyTask);

                if (_title != null) _title.text = titleText;
                if (_body != null) _body.text = bodyText;
            }
            finally
            {
                if (_loadingLabel != null) _loadingLabel.gameObject.SetActive(false);
            }
        }

        protected override UniTask OnOpenedAsync()
        {
            if (_confirmButton != null) _confirmButton.onClick.AddListener(OnConfirm);
            return UniTask.CompletedTask;
        }

        protected override UniTask OnClosingAsync()
        {
            if (_confirmButton != null) _confirmButton.onClick.RemoveListener(OnConfirm);
            return UniTask.CompletedTask;
        }

        private void OnConfirm() => Handle?.Close();
    }
}