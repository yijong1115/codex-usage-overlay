using System;

namespace CodexUsageOverlay
{
    public sealed class DetailsPopupController : IDisposable
    {
        readonly Func<bool, DetailsWindow> create;
        readonly Func<DetailsWindow, Action, IDisposable> listenOutside;
        IDisposable outsideListener;
        public DetailsWindow Current { get; private set; }
        public DetailsPopupController(Func<bool, DetailsWindow> factory) : this(factory, null) { }
        public DetailsPopupController(Func<bool, DetailsWindow> factory, Func<DetailsWindow, Action, IDisposable> listenerFactory)
        { create = factory; listenOutside = listenerFactory; }
        public void Toggle(bool fiveHour)
        {
            if (Current != null)
            {
                bool same = Current.FiveHour == fiveHour; Close(); if (same) return;
            }
            var popup = create(fiveHour); Current = popup;
            if (popup == null) return;
            popup.Closed += delegate { if (object.ReferenceEquals(Current, popup)) { Current = null; StopListening(); } };
            if (listenOutside != null)
            {
                try { outsideListener = listenOutside(popup, delegate { if (object.ReferenceEquals(Current, popup)) Close(); }); }
                catch { Close(); throw; }
            }
        }
        void StopListening() { var listener = outsideListener; outsideListener = null; if (listener != null) listener.Dispose(); }
        public void Close() { var popup = Current; Current = null; StopListening(); if (popup != null) popup.Close(); }
        public void Dispose() { Close(); }
    }
}
