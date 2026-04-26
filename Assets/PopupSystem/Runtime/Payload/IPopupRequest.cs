namespace PopupSystem
{
    public interface IPopupRequest
    {
        PopupConfig Config { get; }
        ShowOptions Options { get; }
    }

    public interface IPopupRequest<TPayload> : IPopupRequest where TPayload : IPopupPayload
    {
        TPayload Payload { get; }
    }
}