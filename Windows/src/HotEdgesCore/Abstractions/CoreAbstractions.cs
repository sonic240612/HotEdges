using System;
using System.Threading.Tasks;

namespace HotEdgesCore
{
    public sealed class ActionExecutionResult
    {
        public bool Success { get; }
        public string Message { get; }

        public ActionExecutionResult(bool success, string message = null)
        {
            Success = success;
            Message = message;
        }

        public static ActionExecutionResult Ok() => new ActionExecutionResult(true);
        public static ActionExecutionResult Fail(string message) => new ActionExecutionResult(false, message);
    }

    public interface IActionExecutor
    {
        Task<ActionExecutionResult> ExecuteAsync(ZoneAction action);
    }

    public interface IConfigStore
    {
        string ConfigPath { get; }
        AppSettings Load();
        void Save(AppSettings settings);
    }

    public interface IKeyInputSender
    {
        ActionExecutionResult SendKeyCombo(int virtualKey, ModifierSet targetModifiers);
    }

    public interface ILaunchAtLoginService
    {
        bool IsEnabled();
        void SetEnabled(bool enabled, string executablePath);
    }

    public interface IScreenProvider
    {
        System.Collections.Generic.IReadOnlyList<ScreenDescriptor> GetScreens();
    }

    public interface IThemePreferenceReader
    {
        bool IsDarkMode();
    }

    public interface IInputStateReader
    {
        bool TryGetCursorPosition(out PointD point);
        ModifierSet GetCurrentModifiers();
        bool IsAnyMouseButtonPressed();
    }
}
