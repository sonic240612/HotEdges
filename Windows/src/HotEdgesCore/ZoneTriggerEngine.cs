using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace HotEdgesCore
{
    public sealed class ZoneTriggerEngine
    {
        private readonly object _gate = new object();
        private readonly Action<ZoneRule, ZoneHit> _onTrigger;
        private readonly Action<Action> _dispatch;

        private ZoneHit _currentHit;
        private ModifierSet? _entryModifiers;
        private ZoneHit _lastTriggeredHit;
        private string _lastTriggeredRuleId;
        private CancellationTokenSource _pendingCts;
        private ZoneHit _pendingHit;
        private string _pendingRuleId;

        public ZoneHit CurrentHit
        {
            get
            {
                lock (_gate)
                {
                    return _currentHit;
                }
            }
        }

        public ZoneTriggerEngine(Action<ZoneRule, ZoneHit> onTrigger, Action<Action> dispatch = null)
        {
            _onTrigger = onTrigger ?? throw new ArgumentNullException(nameof(onTrigger));
            _dispatch = dispatch;
        }

        public void Reset()
        {
            lock (_gate)
            {
                CancelPendingLocked();
                _currentHit = null;
                _entryModifiers = null;
                _lastTriggeredHit = null;
                _lastTriggeredRuleId = null;
            }
        }

        public void HandlePointerUpdate(
            PointD point,
            ModifierSet modifiers,
            IReadOnlyList<ScreenDescriptor> screens,
            AppSettings settings)
        {
            if (settings == null || !settings.IsEnabled)
            {
                Reset();
                return;
            }

            var hit = ScreenGeometry.HitTest(
                point,
                screens,
                settings.CornerSize,
                settings.EdgeThickness,
                settings.EdgeLengthRatio,
                settings.IgnoreSharedMonitorEdges);

            if (hit == null)
            {
                Reset();
                return;
            }

            ZoneRule ruleToFireNow = null;

            lock (_gate)
            {
                bool didEnterNewZone = !Equals(_currentHit, hit);
                if (didEnterNewZone)
                {
                    CancelPendingLocked();
                    _currentHit = hit;
                    _entryModifiers = modifiers;
                    _lastTriggeredHit = null;
                    _lastTriggeredRuleId = null;
                }

                if (settings.RequireEntryWithModifiers && _entryModifiers.HasValue && modifiers != _entryModifiers.Value)
                {
                    CancelPendingLocked();
                    return;
                }

                var rule = ScreenGeometry.MatchingRule(hit.Zone, modifiers, settings.Rules);
                if (rule == null)
                {
                    CancelPendingLocked();
                    return;
                }

                if (Equals(_lastTriggeredHit, hit) && string.Equals(_lastTriggeredRuleId, rule.Id, StringComparison.Ordinal))
                {
                    return;
                }

                if (Equals(_pendingHit, hit) && string.Equals(_pendingRuleId, rule.Id, StringComparison.Ordinal))
                {
                    return;
                }

                CancelPendingLocked();

                int dwellMs = Math.Max(0, settings.DwellTimeMs);
                if (dwellMs == 0)
                {
                    _lastTriggeredHit = hit;
                    _lastTriggeredRuleId = rule.Id;
                    ruleToFireNow = rule;
                }
                else
                {
                    var cts = new CancellationTokenSource();
                    _pendingCts = cts;
                    _pendingHit = hit;
                    _pendingRuleId = rule.Id;
                    var capturedRule = rule;
                    var capturedHit = hit;

                    Task.Run(async () =>
                    {
                        try
                        {
                            await Task.Delay(dwellMs, cts.Token).ConfigureAwait(false);
                        }
                        catch (TaskCanceledException)
                        {
                            return;
                        }

                        Action fireAction = () =>
                        {
                            ZoneRule toFire = null;
                            lock (_gate)
                            {
                                if (cts.IsCancellationRequested) return;
                                if (!Equals(_currentHit, capturedHit)) return;
                                _pendingCts = null;
                                _pendingHit = null;
                                _pendingRuleId = null;
                                _lastTriggeredHit = capturedHit;
                                _lastTriggeredRuleId = capturedRule.Id;
                                toFire = capturedRule;
                            }
                            if (toFire != null)
                            {
                                _onTrigger(toFire, capturedHit);
                            }
                        };

                        if (_dispatch != null)
                        {
                            _dispatch(fireAction);
                        }
                        else
                        {
                            fireAction();
                        }
                    });
                }
            }

            if (ruleToFireNow != null)
            {
                _onTrigger(ruleToFireNow, hit);
            }
        }

        private void CancelPendingLocked()
        {
            if (_pendingCts != null)
            {
                try { _pendingCts.Cancel(); } catch { }
                try { _pendingCts.Dispose(); } catch { }
                _pendingCts = null;
            }
            _pendingHit = null;
            _pendingRuleId = null;
        }
    }
}
