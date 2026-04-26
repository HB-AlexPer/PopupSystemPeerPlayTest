namespace PopupSystem
{
    public interface IPopupRequest
    {
        PopupConfig Config { get; }
        IPopupPayload Payload { get; }
        ShowOptions Options { get; }
    }

    public interface IPopupRequest<TPayload> : IPopupRequest where TPayload : IPopupPayload
    {
        new TPayload Payload { get; }
    }
}