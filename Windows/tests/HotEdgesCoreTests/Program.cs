using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using HotEdgesCore;

namespace HotEdgesCoreTests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("Assertion failed: " + message);
            }
        }

        private static void RunTest(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static int Main()
        {
            RunTest("Single monitor detects all 8 zones without overlap", () =>
            {
                var primary = new ScreenDescriptor("primary", new RectD(0, 0, 1440, 900));
                var screens = new[] { primary };
                const double corner = 20.0;
                const double edge = 4.0;

                Assert(ScreenGeometry.HitTest(new PointD(0, 0), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.TopLeft, "TopLeft (0,0)");
                Assert(ScreenGeometry.HitTest(new PointD(1439, 0), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.TopRight, "TopRight (1439,0)");
                Assert(ScreenGeometry.HitTest(new PointD(0, 899), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.BottomLeft, "BottomLeft (0,899)");
                Assert(ScreenGeometry.HitTest(new PointD(1439, 899), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.BottomRight, "BottomRight (1439,899)");

                Assert(ScreenGeometry.HitTest(new PointD(15, 1), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.TopLeft, "TopLeft inside band");
                Assert(ScreenGeometry.HitTest(new PointD(1439, 885), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.BottomRight, "BottomRight inside band");

                Assert(ScreenGeometry.HitTest(new PointD(720, 1), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.TopEdge, "TopEdge");
                Assert(ScreenGeometry.HitTest(new PointD(720, 898), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.BottomEdge, "BottomEdge");
                Assert(ScreenGeometry.HitTest(new PointD(2, 450), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.LeftEdge, "LeftEdge");
                Assert(ScreenGeometry.HitTest(new PointD(1438, 450), screens, corner, edge, 0.45, true)?.Zone == ScreenZone.RightEdge, "RightEdge");

                // Deadzone buffers near corners must NOT trigger edges
                Assert(ScreenGeometry.HitTest(new PointD(120, 1), screens, corner, edge, 0.45, true) == null, "Top deadzone");
                Assert(ScreenGeometry.HitTest(new PointD(1350, 899), screens, corner, edge, 0.45, true) == null, "Bottom deadzone");
                Assert(ScreenGeometry.HitTest(new PointD(2, 80), screens, corner, edge, 0.45, true) == null, "Left deadzone");
                Assert(ScreenGeometry.HitTest(new PointD(720, 450), screens, corner, edge, 0.45, true) == null, "Center");
            });

            RunTest("Multi-monitor ignores shared boundary and handles mismatched heights", () =>
            {
                var left = new ScreenDescriptor("left", new RectD(0, 0, 1920, 1080));
                var right = new ScreenDescriptor("right", new RectD(1920, 380, 1440, 700));
                var screens = new[] { left, right };

                // Bridge between left and right at y=700 (inside both monitors' vertical ranges)
                var suppressedAtBridge = ScreenGeometry.HitTest(new PointD(1921, 700), screens, 20, 4, 0.45, true);
                Assert(suppressedAtBridge == null, "Shared boundary should be suppressed");

                var allowedWhenDisabled = ScreenGeometry.HitTest(new PointD(1921, 700), screens, 20, 4, 0.45, false);
                Assert(Equals(allowedWhenDisabled, new ZoneHit("right", ScreenZone.LeftEdge)), "Should hit right.LeftEdge when ignoreSharedMonitorEdges=false");

                // y=340 is within left screen's centered rightEdge [297, 783] and ABOVE right screen's top (380)
                var upperRightEdge = ScreenGeometry.HitTest(new PointD(1919, 340), screens, 20, 4, 0.45, true);
                Assert(Equals(upperRightEdge, new ZoneHit("left", ScreenZone.RightEdge)), "Exposed portion of shared edge should trigger");

                var rightOuter = ScreenGeometry.HitTest(new PointD(3359, 730), screens, 20, 4, 0.45, true);
                Assert(Equals(rightOuter, new ZoneHit("right", ScreenZone.RightEdge)), "Right outer edge should trigger");
            });

            RunTest("DPI scaling scales corner and edge thresholds cleanly", () =>
            {
                // 3840x2160 at 1.5x DPI -> 60pt corner = 90px physical
                var uhd = new ScreenDescriptor("uhd", new RectD(0, 0, 3840, 2160), 1.5);
                var screens = new[] { uhd };
                Assert(ScreenGeometry.HitTest(new PointD(85, 85), screens, 60, 3, 0.45, true)?.Zone == ScreenZone.TopLeft, "Scaled 60pt*1.5=90px should include (85,85)");
                Assert(ScreenGeometry.HitTest(new PointD(95, 95), screens, 60, 3, 0.45, true) == null, "(95,95) should be outside 90px corner");
            });

            RunTest("ZoneTriggerEngine triggers once per visit and resets upon leaving", () =>
            {
                var screens = new[] { new ScreenDescriptor("main", new RectD(0, 0, 1440, 900)) };
                var triggered = new List<string>();
                var engine = new ZoneTriggerEngine((rule, _) => triggered.Add(rule.Id));

                var rule = new ZoneRule(ScreenZone.TopEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.TaskView));
                var settings = new AppSettings { DwellTimeMs = 0, Rules = new List<ZoneRule> { rule } };

                engine.HandlePointerUpdate(new PointD(700, 1), ModifierSet.Ctrl, screens, settings);
                Assert(triggered.Count == 1 && triggered[0] == rule.Id, "First entry triggers");

                engine.HandlePointerUpdate(new PointD(710, 2), ModifierSet.Ctrl, screens, settings);
                Assert(triggered.Count == 1, "Staying in zone does not re-trigger");

                engine.HandlePointerUpdate(new PointD(710, 500), ModifierSet.Ctrl, screens, settings);
                Assert(triggered.Count == 1, "Leaving does not trigger");

                engine.HandlePointerUpdate(new PointD(710, 1), ModifierSet.Ctrl, screens, settings);
                Assert(triggered.Count == 2, "Re-entering triggers again");
            });

            RunTest("ZoneTriggerEngine respects RequireEntryWithModifiers setting", () =>
            {
                var screens = new[] { new ScreenDescriptor("main", new RectD(0, 0, 1440, 900)) };
                int count = 0;
                var engine = new ZoneTriggerEngine((_, _) => count++);

                var rule = new ZoneRule(ScreenZone.LeftEdge, ModifierSet.Alt, ZoneAction.System(SystemAction.ShowDesktop));
                var settings = new AppSettings { DwellTimeMs = 0, RequireEntryWithModifiers = true, Rules = new List<ZoneRule> { rule } };

                engine.HandlePointerUpdate(new PointD(1, 400), ModifierSet.None, screens, settings);
                engine.HandlePointerUpdate(new PointD(1, 400), ModifierSet.Alt, screens, settings);
                Assert(count == 0, "Should not trigger if modifier pressed after entering");

                engine.Reset();
                settings.RequireEntryWithModifiers = false;
                engine.HandlePointerUpdate(new PointD(1, 400), ModifierSet.None, screens, settings);
                engine.HandlePointerUpdate(new PointD(1, 400), ModifierSet.Alt, screens, settings);
                Assert(count == 1, "Should trigger when RequireEntryWithModifiers=false");
            });

            RunTest("ZoneTriggerEngine dwell timer cancels on early exit and fires on stay", () =>
            {
                var screens = new[] { new ScreenDescriptor("main", new RectD(0, 0, 1440, 900)) };
                int count = 0;
                var engine = new ZoneTriggerEngine((_, _) => Interlocked.Increment(ref count));

                var rule = new ZoneRule(ScreenZone.BottomEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.StartMenu));
                var settings = new AppSettings { DwellTimeMs = 80, Rules = new List<ZoneRule> { rule } };

                engine.HandlePointerUpdate(new PointD(700, 899), ModifierSet.Ctrl, screens, settings);
                Thread.Sleep(30);
                engine.HandlePointerUpdate(new PointD(700, 500), ModifierSet.Ctrl, screens, settings);
                Thread.Sleep(110);
                Assert(Volatile.Read(ref count) == 0, "Dwell timer should cancel on exit");

                engine.HandlePointerUpdate(new PointD(700, 899), ModifierSet.Ctrl, screens, settings);
                Thread.Sleep(150);
                Assert(Volatile.Read(ref count) == 1, "Dwell timer should fire after staying");
            });

            RunTest("ZoneTriggerEngine selects exact modifier rule among multiple on same zone", () =>
            {
                var screens = new[] { new ScreenDescriptor("main", new RectD(0, 0, 1440, 900)) };
                var fired = new List<SystemAction>();
                var engine = new ZoneTriggerEngine((rule, _) =>
                {
                    if (rule.Action.Kind == ZoneActionKind.System)
                        fired.Add(rule.Action.SystemActionValue);
                });

                var r1 = new ZoneRule(ScreenZone.RightEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.NotificationCenter));
                var r2 = new ZoneRule(ScreenZone.RightEdge, ModifierSet.Ctrl | ModifierSet.Shift, ZoneAction.System(SystemAction.ToggleDarkMode));
                var settings = new AppSettings { DwellTimeMs = 0, Rules = new List<ZoneRule> { r1, r2 } };

                engine.HandlePointerUpdate(new PointD(1439, 400), ModifierSet.Ctrl | ModifierSet.Shift, screens, settings);
                Assert(fired.Count == 1 && fired[0] == SystemAction.ToggleDarkMode, "Exact match Ctrl+Shift selected");
            });

            RunTest("Rapid consecutive triggers across zones execute immediately", () =>
            {
                var screens = new[] { new ScreenDescriptor("main", new RectD(0, 0, 1440, 900)) };
                var fired = new List<SystemAction>();
                var engine = new ZoneTriggerEngine((rule, _) =>
                {
                    if (rule.Action.Kind == ZoneActionKind.System)
                        fired.Add(rule.Action.SystemActionValue);
                });

                var settings = new AppSettings
                {
                    DwellTimeMs = 0,
                    Rules = new List<ZoneRule>
                    {
                        new ZoneRule(ScreenZone.LeftEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.VolumeDown)),
                        new ZoneRule(ScreenZone.RightEdge, ModifierSet.Ctrl, ZoneAction.System(SystemAction.VolumeUp))
                    }
                };

                engine.HandlePointerUpdate(new PointD(1, 450), ModifierSet.Ctrl, screens, settings);
                engine.HandlePointerUpdate(new PointD(1439, 450), ModifierSet.Ctrl, screens, settings);
                engine.HandlePointerUpdate(new PointD(700, 450), ModifierSet.Ctrl, screens, settings);
                engine.HandlePointerUpdate(new PointD(1439, 450), ModifierSet.Ctrl, screens, settings);

                Assert(fired.Count == 3 &&
                       fired[0] == SystemAction.VolumeDown &&
                       fired[1] == SystemAction.VolumeUp &&
                       fired[2] == SystemAction.VolumeUp, "Zero cooldown consecutive triggers");
            });

            RunTest("ConfigStore round-trips all action types through JSON", () =>
            {
                string tmpDir = Path.Combine(Path.GetTempPath(), "HotEdgesTests_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmpDir);
                try
                {
                    var store = new ConfigStore(Path.Combine(tmpDir, "config.json"));
                    var original = new AppSettings
                    {
                        IsEnabled = true,
                        CornerSize = 24,
                        EdgeThickness = 3,
                        EdgeLengthRatio = 0.45,
                        DwellTimeMs = 120,
                        RequireEntryWithModifiers = false,
                        IgnoreSharedMonitorEdges = true,
                        ShowToastFeedback = true,
                        LaunchAtLogin = false,
                        Rules = new List<ZoneRule>
                        {
                            new ZoneRule(ScreenZone.TopLeft, ModifierSet.Ctrl, ZoneAction.System(SystemAction.TaskView)),
                            new ZoneRule(ScreenZone.TopEdge, ModifierSet.Ctrl | ModifierSet.Alt, ZoneAction.KeyShortcutAction(new KeyShortcut(0x25, ModifierSet.Ctrl | ModifierSet.Alt, "←"))),
                            new ZoneRule(ScreenZone.RightEdge, ModifierSet.Shift, ZoneAction.ShellScript("Write-Output 'hello'", runInBackground: true)),
                            new ZoneRule(ScreenZone.BottomEdge, ModifierSet.Ctrl, ZoneAction.OpenApp(@"C:\Windows\System32\notepad.exe", "메모장")),
                            new ZoneRule(ScreenZone.BottomRight, ModifierSet.Ctrl | ModifierSet.Shift, ZoneAction.OpenURL("https://example.com"))
                        }
                    };

                    store.Save(original);
                    var loaded = store.Load();
                    Assert(Equals(loaded, original), "Round-trip settings must match original");
                }
                finally
                {
                    try { Directory.Delete(tmpDir, recursive: true); } catch { }
                }
            });

            RunTest("Default settings and ZoneRects match geometry", () =>
            {
                var defaults = new AppSettings();
                Assert(defaults.CornerSize == 60, "Default CornerSize=60");
                Assert(defaults.EdgeThickness == 3, "Default EdgeThickness=3");
                Assert(Math.Abs(defaults.EdgeLengthRatio - 0.45) < 1e-6, "Default EdgeLengthRatio=0.45");
                Assert(defaults.DwellTimeMs == 0, "Default DwellTimeMs=0");

                var frame = new RectD(0, 0, 1440, 900);
                var rects = ScreenGeometry.ZoneRects(frame, defaults.CornerSize, defaults.EdgeThickness, defaults.EdgeLengthRatio);
                Assert(rects.Count == 8, "All 8 zone rects returned");
                Assert(rects[ScreenZone.TopLeft] == new RectD(0, 0, 60, 60), "TopLeft rect");
                Assert(rects[ScreenZone.BottomRight] == new RectD(1380, 840, 60, 60), "BottomRight rect");
                Assert(Math.Abs(rects[ScreenZone.TopEdge].Width - 648) < 1e-6, "TopEdge width 648");
                Assert(Math.Abs(rects[ScreenZone.TopEdge].Height - 3) < 1e-6, "TopEdge height 3");
                Assert(Math.Abs(rects[ScreenZone.LeftEdge].Height - 405) < 1e-6, "LeftEdge height 405");
            });

            RunTest("Win32 INPUT struct size matches SendInput ABI", () =>
            {
                int size = Marshal.SizeOf(typeof(NativeMethods.INPUT));
                int expected = IntPtr.Size == 8 ? 40 : 28;
                Assert(size == expected, $"Expected INPUT size {expected}, got {size}");
            });

            RunTest("KeyCodeMapper maps standard and special virtual keys", () =>
            {
                Assert(KeyCodeMapper.DisplayName(0x41) == "A", "VK_A");
                Assert(KeyCodeMapper.DisplayName(0x20) == "Space", "VK_SPACE");
                Assert(KeyCodeMapper.DisplayName(0x25) == "←", "VK_LEFT");
                Assert(KeyCodeMapper.DisplayName(0x74) == "F5", "VK_F5");
            });

            Console.WriteLine($"\nTest Summary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }
    }
}
