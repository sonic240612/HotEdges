using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using HotEdgesCore;

namespace HotEdgesApp
{
    public sealed class TrayIconManager : IDisposable
    {
        private readonly AppState _appState;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private Icon _enabledIcon;
        private Icon _disabledIcon;
        private readonly Action _onQuit;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public TrayIconManager(AppState appState, Action onQuit)
        {
            _appState = appState;
            _onQuit = onQuit;

            _enabledIcon = CreateTrayIcon(enabled: true);
            _disabledIcon = CreateTrayIcon(enabled: false);

            _menu = new ContextMenuStrip();
            _menu.Opening += (_, _) => RebuildMenu();

            _notifyIcon = new NotifyIcon
            {
                Text = "HotEdges",
                Icon = _appState.Settings.IsEnabled ? _enabledIcon : _disabledIcon,
                ContextMenuStrip = _menu,
                Visible = true
            };

            _notifyIcon.MouseClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    _appState.RequestOpenSettings();
                }
            };
            _notifyIcon.DoubleClick += (_, _) => _appState.RequestOpenSettings();

            _appState.SettingsChanged += UpdateTrayVisuals;
        }

        private void UpdateTrayVisuals()
        {
            bool enabled = _appState.Settings.IsEnabled;
            _notifyIcon.Icon = enabled ? _enabledIcon : _disabledIcon;
            _notifyIcon.Text = enabled ? "HotEdges (활성화됨)" : "HotEdges (일시 중지됨)";
        }

        private void RebuildMenu()
        {
            _menu.Items.Clear();

            var enableItem = new ToolStripMenuItem("HotEdges 활성화")
            {
                Checked = _appState.Settings.IsEnabled,
                CheckOnClick = false
            };
            enableItem.Click += (_, _) => _appState.SetEnabled(!_appState.Settings.IsEnabled);
            _menu.Items.Add(enableItem);

            _menu.Items.Add(new ToolStripSeparator());

            var activeRules = _appState.Settings.Rules.Where(r => r.IsEnabled).ToList();
            if (activeRules.Count == 0)
            {
                var emptyItem = new ToolStripMenuItem("활성화된 규칙 없음") { Enabled = false };
                _menu.Items.Add(emptyItem);

                var presetItem = new ToolStripMenuItem("추천 프리셋 적용");
                presetItem.Click += (_, _) => _appState.ApplyRecommendedPreset();
                _menu.Items.Add(presetItem);
            }
            else
            {
                foreach (var zone in ScreenZoneExtensions.All)
                {
                    var zoneRules = activeRules.Where(r => r.Zone == zone).ToList();
                    if (zoneRules.Count == 0) continue;

                    var zoneMenu = new ToolStripMenuItem($"{zone.ShortTitle()} ({zoneRules.Count})");
                    foreach (var rule in zoneRules)
                    {
                        var captured = rule;
                        string modPrefix = captured.Modifiers == ModifierSet.None ? "항상" : captured.Modifiers.Symbols();
                        var ruleItem = new ToolStripMenuItem($"{modPrefix} → {captured.DisplayLabel}");
                        ruleItem.Click += (_, _) => _appState.TestRule(captured);
                        zoneMenu.DropDownItems.Add(ruleItem);
                    }
                    zoneMenu.DropDownItems.Add(new ToolStripSeparator());

                    var editZoneItem = new ToolStripMenuItem("이 영역 편집...");
                    var capturedZone = zone;
                    editZoneItem.Click += (_, _) => _appState.RequestOpenSettings(capturedZone);
                    zoneMenu.DropDownItems.Add(editZoneItem);

                    _menu.Items.Add(zoneMenu);
                }
            }

            _menu.Items.Add(new ToolStripSeparator());

            var openSettingsItem = new ToolStripMenuItem("설정 열기...")
            {
                Font = new Font(_menu.Font, FontStyle.Bold)
            };
            openSettingsItem.Click += (_, _) => _appState.RequestOpenSettings();
            _menu.Items.Add(openSettingsItem);

            _menu.Items.Add(new ToolStripSeparator());

            var quitItem = new ToolStripMenuItem("종료");
            quitItem.Click += (_, _) => _onQuit?.Invoke();
            _menu.Items.Add(quitItem);
        }

        private static Icon CreateTrayIcon(bool enabled)
        {
            const int size = 32;
            using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color frameColor = enabled ? Color.FromArgb(245, 59, 130, 246) : Color.FromArgb(165, 148, 163, 184);
                Color edgeColor = enabled ? Color.FromArgb(255, 20, 212, 168) : Color.FromArgb(150, 148, 163, 184);
                Color cursorFill = enabled ? Color.White : Color.FromArgb(200, 203, 213, 225);
                Color cursorBorder = Color.FromArgb(220, 15, 23, 42);

                using (var bgBrush = new SolidBrush(Color.FromArgb(230, 18, 25, 48)))
                using (var bgPen = new Pen(frameColor, 2.2f))
                {
                    var rect = new RectangleF(2.5f, 3.5f, 27f, 25f);
                    using var path = RoundedRect(rect, 5f);
                    g.FillPath(bgBrush, path);
                    g.DrawPath(bgPen, path);
                }

                // Active edge highlights
                using (var edgePen = new Pen(edgeColor, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(edgePen, 11, 5.5f, 21, 5.5f);
                    g.DrawLine(edgePen, 11, 26.5f, 21, 26.5f);
                    g.DrawLine(edgePen, 4.5f, 11, 4.5f, 21);
                    g.DrawLine(edgePen, 27.5f, 11, 27.5f, 21);
                }

                // Crisp arrow cursor
                var cursorPts = new[]
                {
                    new PointF(14f, 10f),
                    new PointF(14f, 24f),
                    new PointF(17.5f, 20.5f),
                    new PointF(20.5f, 25.5f),
                    new PointF(22.5f, 24.5f),
                    new PointF(19.5f, 19.5f),
                    new PointF(24f, 19.5f)
                };
                using (var cBrush = new SolidBrush(cursorFill))
                using (var cPen = new Pen(cursorBorder, 1.4f) { LineJoin = LineJoin.Round })
                {
                    g.FillPolygon(cBrush, cursorPts);
                    g.DrawPolygon(cPen, cursorPts);
                }
            }

            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using var temp = Icon.FromHandle(hIcon);
                return (Icon)temp.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        private static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public void Dispose()
        {
            _appState.SettingsChanged -= UpdateTrayVisuals;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
            _enabledIcon?.Dispose();
            _disabledIcon?.Dispose();
        }
    }
}
