using System.Threading;
using Cysharp.Threading.Tasks;
using PopupSystem;
using TMPro;
using UnityEngine;

namespace PopupSystem.Demo
{
    public sealed class ToastPopupView : PopupView<PopupConfig, ToastPayload>
    {
        [SerializeField] private TMP_Text _message;

        protected override UniTask OnPayloadAppliedAsync()
        {
            if (_message != null) _message.text = Payload.Message;
            return UniTask.CompletedTask;
        }

        protected override UniTask OnOpenedAsync()
        {
            // Auto-dismiss after duration.
            AutoDismissAsync(this.GetCancellationTokenOnDestroy()).Forget();
            return UniTask.CompletedTask;
        }

        private async UniTaskVoid AutoDismissAsync(CancellationToken ct)
        {
            try
            {
                await UniTask.Delay(
                    System.TimeSpan.FromSeconds(Payload.DurationSeconds),
                    DelayType.Realtime, PlayerLoopTiming.Update, ct);
                Handle?.Close();
            }
            catch (System.OperationCanceledException) { }
        }
    }
}