using UnityEngine;

namespace PopupSystem
{
    public static class Easing
    {
        public static float Evaluate(AnimationCurve curve, float t)
        {
            if (curve == null || curve.length == 0) return Mathf.Clamp01(t);
            return curve.Evaluate(Mathf.Clamp01(t));
        }
    }
}