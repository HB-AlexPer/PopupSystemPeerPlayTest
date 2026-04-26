using UnityEngine;

namespace PopupSystem
{
    [CreateAssetMenu(menuName = "Popup System/Transitions/Scale", fileName = "ScaleTransition")]
    public sealed class ScaleTransitionAsset : TransitionAsset
    {
        [SerializeField, Range(0.1f, 1f)] private float _fromScale = 0.85f;

        public override ITransition CreateTransition() => new ScaleTransition(Duration, Curve, _fromScale);
    }
}