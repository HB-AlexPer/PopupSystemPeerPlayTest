using UnityEngine;

namespace PopupSystem
{
    public abstract class PopupConfig : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private int _priority;
        [SerializeField] private InterruptBehavior _interrupt = InterruptBehavior.WaitInQueue;
        [SerializeField] private PopupLayer _layer = PopupLayer.Modal;
        [SerializeField] private bool _tapOutsideToClose = true;
        [SerializeField] private bool _cancellable = true;
        [SerializeField, Min(0)] private int _maxPooled = 1;
        [SerializeField] private TransitionAsset _openTransition;
        [SerializeField] private TransitionAsset _closeTransition;
        [SerializeField] private PopupSourceDescriptor _source;

        public string Id => string.IsNullOrEmpty(_id) ? name : _id;
        public int Priority => _priority;
        public InterruptBehavior Interrupt => _interrupt;
        public PopupLayer Layer => _layer;
        public bool TapOutsideToClose => _tapOutsideToClose;
        public bool Cancellable => _cancellable;
        public int MaxPooled => _maxPooled;
        public TransitionAsset OpenTransition => _openTransition;
        public TransitionAsset CloseTransition => _closeTransition;
        public PopupSourceDescriptor Source => _source;
    }
}