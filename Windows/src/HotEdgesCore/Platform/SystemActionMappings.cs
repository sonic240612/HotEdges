using System.Collections.Generic;

namespace HotEdgesCore
{
    /// <summary>
    /// Declarative mapping from SystemAction enum values to their synthetic key combinations.
    /// Separates shortcut mapping data from action dispatch logic.
    /// </summary>
    internal static class SystemActionMappings
    {
        public static readonly IReadOnlyDictionary<SystemAction, (int VirtualKey, ModifierSet Modifiers)> KeyCombos =
            new Dictionary<SystemAction, (int VirtualKey, ModifierSet Modifiers)>
            {
                [SystemAction.TaskView] = (NativeMethods.VK_TAB, ModifierSet.Win),
                [SystemAction.WindowSwitcher] = (NativeMethods.VK_TAB, ModifierSet.Ctrl | ModifierSet.Alt),
                [SystemAction.ShowDesktop] = ('D', ModifierSet.Win),
                [SystemAction.MoveLeftDesktop] = (NativeMethods.VK_LEFT, ModifierSet.Ctrl | ModifierSet.Win),
                [SystemAction.MoveRightDesktop] = (NativeMethods.VK_RIGHT, ModifierSet.Ctrl | ModifierSet.Win),
                [SystemAction.StartMenu] = (NativeMethods.VK_ESCAPE, ModifierSet.Ctrl),
                [SystemAction.QuickSettings] = ('A', ModifierSet.Win),
                [SystemAction.NotificationCenter] = ('N', ModifierSet.Win),
                [SystemAction.ScreenshotInteractive] = ('S', ModifierSet.Win | ModifierSet.Shift),
                [SystemAction.MediaPlayPause] = (NativeMethods.VK_MEDIA_PLAY_PAUSE, ModifierSet.None),
                [SystemAction.MediaNext] = (NativeMethods.VK_MEDIA_NEXT_TRACK, ModifierSet.None),
                [SystemAction.MediaPrevious] = (NativeMethods.VK_MEDIA_PREV_TRACK, ModifierSet.None),
                [SystemAction.VolumeMute] = (NativeMethods.VK_VOLUME_MUTE, ModifierSet.None),
                [SystemAction.VolumeUp] = (NativeMethods.VK_VOLUME_UP, ModifierSet.None),
                [SystemAction.VolumeDown] = (NativeMethods.VK_VOLUME_DOWN, ModifierSet.None)
            };
    }
}
