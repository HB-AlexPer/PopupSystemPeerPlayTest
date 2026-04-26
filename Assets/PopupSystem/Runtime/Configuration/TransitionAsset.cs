using UnityEngine;

namespace PopupSystem
{
    public abstract class TransitionAsset : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _duration = 0.25f;
        [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public float Duration => _duration;
        public AnimationCurve Curve => _curve;

        public abstract ITransition CreateTransition();
    }
}