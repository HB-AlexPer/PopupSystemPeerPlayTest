using UnityEngine;

namespace PopupSystem
{
    public abstract class TransitionAsset : ScriptableObject
    {
        public abstract ITransition CreateTransition();
    }
}