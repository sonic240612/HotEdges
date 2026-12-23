using System;
using HotEdgesCore;

namespace HotEdgesApp
{
    public interface IPointerMonitor
    {
        event Action<ZoneRule, ZoneHit> RuleTriggered;
        event Action<ZoneHit> ActiveHitChanged;

        void Start(AppSettings settings);
        void UpdateSettings(AppSettings settings);
        void Stop();
    }

    public interface IToastPresenter
    {
        void ShowToast(string title, string subtitle, string glyph, bool isError);
        void CloseSafe();
    }

    public interface IZoneOverlayPresenter
    {
        void Update(bool visible, AppSettings settings);
        void HideAll();
    }
}
