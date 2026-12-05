using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace CodexUsageOverlay.Tests
{
    public static class OutsideClickTests
    {
        sealed class Listener : IDisposable
        {
            public Action Outside;
            public bool Disposed;
            public void Dispose() { Disposed = true; }
        }
        static DetailsPopupController Controller(List<Listener> listeners)
        {
            Func<bool, DetailsWindow> create = five => new DetailsWindow(five);
            Func<DetailsWindow, Action, IDisposable> listen = (popup, outside) =>
            {
                var listener = new Listener { Outside = outside }; listeners.Add(listener); return listener;
            };
            return new DetailsPopupController(create, listen);
        }
        [Case("Interaction")] public static void OutsideClickClosesTheCurrentDetailsAndStopsListening()
        {
            var listeners = new List<Listener>();
            using (var popups = Controller(listeners))
            {
                popups.Toggle(true); bool closed = false; popups.Current.Closed += delegate { closed = true; };
                listeners[0].Outside();
                Assert.True(closed && popups.Current == null, "Clicking outside left the usage details open");
                Assert.True(listeners[0].Disposed, "Closed details kept the desktop click listener");
            }
        }
        [Case("Interaction")] public static void ClosingDetailsDirectlyStopsTheDesktopClickListener()
        {
            var listeners = new List<Listener>();
            using (var popups = Controller(listeners))
            {
                popups.Toggle(false); popups.Current.Close();
                Assert.True(popups.Current == null, "Closed details remained current");
                Assert.True(listeners.Count == 1 && listeners[0].Disposed, "Esc or window closure left the click listener active");
            }
        }
        [Case("Interaction")] public static void OldOutsideClickCannotCloseDetailsAfterSwitchingRings()
        {
            var listeners = new List<Listener>();
            using (var popups = Controller(listeners))
            {
                popups.Toggle(true); popups.Toggle(false);
                listeners[0].Outside();
                Assert.True(popups.Current != null && !popups.Current.FiveHour, "An old dismissal closed the newly selected ring");
                Assert.True(listeners.Count == 2 && listeners[0].Disposed && !listeners[1].Disposed, "The listener did not follow the active popup");
                popups.Toggle(false); Assert.True(popups.Current == null && listeners[1].Disposed, "Same-ring toggle did not release its listener");
            }
        }
        [Case("Interaction")] public static void DisposingPopupControllerClosesDetailsAndStopsListening()
        {
            var listeners = new List<Listener>(); var popups = Controller(listeners);
            popups.Toggle(true); popups.Dispose();
            Assert.True(popups.Current == null, "Application shutdown left usage details open");
            Assert.True(listeners.Count == 1 && listeners[0].Disposed, "Application shutdown left a desktop click listener active");
        }
        [Case("Interaction")] public static void OutsideMouseButtonsDismissWhileContentAndLeftRingClicksRemainUsable()
        {
            Assert.True(OutsideClickMonitor.ShouldDismiss(MouseButton.Left, false, false), "A normal click outside did not dismiss");
            Assert.True(OutsideClickMonitor.ShouldDismiss(MouseButton.Right, false, false), "A right-click outside did not dismiss");
            Assert.True(OutsideClickMonitor.ShouldDismiss(MouseButton.Middle, false, false), "A middle-click outside did not dismiss");
            Assert.True(OutsideClickMonitor.ShouldDismiss(MouseButton.XButton1, false, false), "A side-button click outside did not dismiss");
            Assert.True(!OutsideClickMonitor.ShouldDismiss(MouseButton.Left, true, false), "Clicking within details closed them");
            Assert.True(!OutsideClickMonitor.ShouldDismiss(MouseButton.Right, true, false), "The details context click was dismissed");
            Assert.True(!OutsideClickMonitor.ShouldDismiss(MouseButton.Left, false, true), "A ring click was dismissed before its toggle handler");
            Assert.True(OutsideClickMonitor.ShouldDismiss(MouseButton.Right, false, true), "Opening the card context menu did not dismiss details");
        }
        static void DrainInput()
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { frame.Continue = false; }));
            Dispatcher.PushFrame(frame);
        }
        [Case("Interaction")] public static void NativePopupKeepsInsideClicksAndCancelsQueuedDismissalAfterSwitching()
        {
            OutsideClickMonitor monitor = null; var triggerPoint = new Point(-20000, -20000);
            using (var popups = new DetailsPopupController(five =>
            {
                var popup = new DetailsWindow(five) { Left = -10000, Top = -10000, ShowActivated = false };
                popup.Show(); return popup;
            }, (popup, outside) => monitor = new OutsideClickMonitor(popup, point => point == triggerPoint, outside)))
            {
                popups.Toggle(true); var current = popups.Current;
                monitor.ObserveMouseDown(MouseButton.Left, current.PointToScreen(new Point(20, 20))); DrainInput();
                Assert.True(object.ReferenceEquals(current, popups.Current), "A click within the native details bounds dismissed it");
                monitor.ObserveMouseDown(MouseButton.Left, triggerPoint); DrainInput();
                Assert.True(object.ReferenceEquals(current, popups.Current), "A ring click was dismissed before the toggle handler");
                monitor.ObserveMouseDown(MouseButton.Right, triggerPoint);
                Assert.True(popups.Current != null, "The click hook closed a window synchronously");
                DrainInput(); Assert.True(popups.Current == null, "The native popup did not close for a right-click outside");
                popups.Toggle(false); monitor.ObserveMouseDown(MouseButton.Middle, new Point(-30000, -30000));
                popups.Toggle(true); DrainInput();
                Assert.True(popups.Current != null && popups.Current.FiveHour, "Queued input from a closed popup dismissed its replacement");
            }
        }
    }
}
