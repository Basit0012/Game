using UnityEngine;
using EndlessHallway.Observer;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// ANOM_08: Existing ObserverAI appears silently as a distant corridor silhouette without duplicating Observers.
    /// </summary>
    public sealed class DistantFigureAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly08_DistantFigure;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            if (context?.ObserverAI == null) return false;

            if (context.ObserverAI.CurrentState == ObserverState.Dormant)
            {
                context.ObserverAI.AppearAt(
                    new Vector3(0f, 0.08f, 56.5f),
                    Vector3.forward,
                    ObserverState.Watching,
                    "Anomaly08_DistantFigure");
            }
            return true;
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            if (context?.ObserverAI != null && context.ObserverAI.CurrentState != ObserverState.Dormant)
            {
                context.ObserverAI.TriggerVanish("Anomaly08_LoopReset");
            }
        }
    }

    /// <summary>
    /// ANOM_13: Replaces one pinned corridor memo on the Lobby Cork Noticeboard cleanly without z-fighting.
    /// </summary>
    public sealed class NoticeboardChangeAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly13_NoticeboardChange;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            if (context?.NoticeboardSystem == null) return false;
            context.NoticeboardSystem.SetAlteredNoticeState(true);
            return true;
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            context?.NoticeboardSystem?.SetAlteredNoticeState(false);
        }
    }

    /// <summary>
    /// ANOM_14: One of the 11 original noticeboard push pins is missing (pin count becomes 10).
    /// </summary>
    public sealed class MissingPinAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly14_MissingPin;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            if (context?.NoticeboardSystem == null) return false;
            context.NoticeboardSystem.SetMissingPinState(true, 10);
            return true;
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            context?.NoticeboardSystem?.SetMissingPinState(false);
        }
    }

    /// <summary>
    /// ANOM_15: An anomalous twelfth push pin appears on the Lobby Noticeboard without creating duplicate pin slots.
    /// </summary>
    public sealed class ExtraPinAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly15_ExtraPin;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            if (context?.NoticeboardSystem == null) return false;
            context.NoticeboardSystem.SetExtraPinAnomalyState(true);
            return true;
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            context?.NoticeboardSystem?.SetExtraPinAnomalyState(false);
        }
    }

    /// <summary>
    /// ANOM_18: Corridor loses lighting through LightingController and AudioManager silence drop.
    /// </summary>
    public sealed class BlackoutAnomalyHandler : AnomalyHandlerBase
    {
        private bool _triggeredByPlayerEntry;

        public override AnomalyId Id => AnomalyId.Anomaly18_Blackout;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            if (context?.LightingController == null) return false;

            _triggeredByPlayerEntry = false;
            if (context.PlayerTransform == null || context.PlayerTransform.position.z >= 10f)
            {
                TriggerBlackoutSequence(context);
            }
            return true;
        }

        public override void Tick(AnomalyExecutionContext context, float deltaTime)
        {
            if (_triggeredByPlayerEntry || context?.PlayerTransform == null) return;
            if (context.PlayerTransform.position.z >= 12f)
            {
                TriggerBlackoutSequence(context);
            }
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            context?.LightingController?.ResetAllLighting();
            _triggeredByPlayerEntry = false;
        }

        private void TriggerBlackoutSequence(AnomalyExecutionContext context)
        {
            _triggeredByPlayerEntry = true;
            context.AudioManager?.DropToSilence(1.2f);
            context.LightingController?.TriggerBlackout(6.0f, true);
        }
    }

    /// <summary>
    /// ANOM_20: Incident Report on Reception Desk rewrites to add "Second subject: I. Hale".
    /// </summary>
    public sealed class IncidentReportRewriteAnomalyHandler : AnomalyHandlerBase
    {
        public override AnomalyId Id => AnomalyId.Anomaly20_IncidentReportRewrite;

        protected override bool OnActivate(AnomalyExecutionContext context)
        {
            if (context?.NoticeboardSystem == null) return false;
            context.NoticeboardSystem.SetIncidentReportRewriteState(true);
            return true;
        }

        protected override void OnRestore(AnomalyExecutionContext context)
        {
            context?.NoticeboardSystem?.SetIncidentReportRewriteState(false);
        }
    }
}
