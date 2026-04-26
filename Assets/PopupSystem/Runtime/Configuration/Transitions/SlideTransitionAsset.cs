using UnityEngine;

namespace PopupSystem
{
    [CreateAssetMenu(menuName = "PopupSystem/Transitions/Slide", fileName = "SlideTransition")]
    public sealed class SlideTransitionAsset : TransitionAsset
    {
        [SerializeField] private SlideEdge _edge = SlideEdge.Bottom;
        [SerializeField] private bool _fade = true;

        public override ITransition CreateTransition() => new SlideTransition(Duration, Curve, _edge, _fade);
    }
}