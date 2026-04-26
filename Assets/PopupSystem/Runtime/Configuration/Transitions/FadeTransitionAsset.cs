using UnityEngine;

namespace PopupSystem
{
    [CreateAssetMenu(menuName = "PopupSystem/Transitions/Fade", fileName = "FadeTransition")]
    public sealed class FadeTransitionAsset : TransitionAsset
    {
        public override ITransition CreateTransition() => new FadeTransition(Duration, Curve);
    }
}