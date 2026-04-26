namespace PopupSystem
{
    public static class PopupServiceLocator
    {
        private static IPopupService _service;

        public static IPopupService Service => _service;
        public static bool IsAvailable => _service != null;

        public static void Register(IPopupService service) => _service = service;

        public static void Unregister(IPopupService service)
        {
            if (ReferenceEquals(_service, service)) _service = null;
        }
    }
}
