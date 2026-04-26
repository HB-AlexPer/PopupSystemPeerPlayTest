using System;
using UnityEngine;

namespace PopupSystem
{
    [Serializable]
    public struct PopupSourceDescriptor
    {
        [SerializeField] private string _localKey;
        [SerializeField] private string _remoteKey;
        [SerializeField] private string _providerTag;

        public string LocalKey => _localKey;
        public string RemoteKey => _remoteKey;
        public string ProviderTag => _providerTag;

        public bool HasLocal => !string.IsNullOrEmpty(_localKey);
        public bool HasRemote => !string.IsNullOrEmpty(_remoteKey);

        public PopupSourceDescriptor(string localKey, string remoteKey = null, string providerTag = null)
        {
            _localKey = localKey;
            _remoteKey = remoteKey;
            _providerTag = providerTag;
        }
    }
}