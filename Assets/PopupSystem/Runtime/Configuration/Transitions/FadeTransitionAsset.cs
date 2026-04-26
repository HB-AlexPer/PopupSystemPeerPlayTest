using UnityEngine;

namespace PopupSystem
{
    [CreateAssetMenu(menuName = "Popup System/Transitions/Fade", fileName = "FadeTransition")]
    public sealed class FadeTransitionAsset : TransitionAsset
    {
        public override ITransition CreateTransition() => new FadeTransition(Duration, Curve);
    }
}