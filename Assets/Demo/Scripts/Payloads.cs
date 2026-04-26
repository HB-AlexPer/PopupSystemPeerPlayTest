using PopupSystem;

namespace PopupSystem.Demo
{
    public readonly struct AlertPayload : IPopupPayload
    {
        public readonly string Title;
        public readonly string Body;
        public readonly string ConfirmLabel;
        public readonly string CancelLabel;

        public AlertPayload(string title, string body, string confirmLabel = "OK", string cancelLabel = null)
        {
            Title = title;
            Body = body;
            ConfirmLabel = confirmLabel;
            CancelLabel = cancelLabel;
        }
    }

    public readonly struct ToastPayload : IPopupPayload
    {
        public readonly string Message;
        public readonly float DurationSeconds;

        public ToastPayload(string message, float durationSeconds = 2f)
        {
            Message = message;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct RemoteContentPayload : IPopupPayload
    {
        public readonly string TitleKey;
        public readonly string BodyKey;
        public readonly int SimulatedLatencyMs;
        public readonly bool ShouldFail;

        public RemoteContentPayload(string titleKey, string bodyKey, int latencyMs, bool shouldFail = false)
        {
            TitleKey = titleKey;
            BodyKey = bodyKey;
            SimulatedLatencyMs = latencyMs;
            ShouldFail = shouldFail;
        }
    }
}
