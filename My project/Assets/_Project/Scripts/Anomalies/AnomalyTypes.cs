using System.Collections.Generic;
using UnityEngine;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Canonical identifiers for the 20 Phase 5 anomalies plus None.
    /// </summary>
    public enum AnomalyId
    {
        None = 0,
        Anomaly01_PaintingEyes = 1,
        Anomaly02_PaintingDisappearance = 2,
        Anomaly03_WrongPainting = 3,
        Anomaly04_ElevatorOpen = 4,
        Anomaly05_ElevatorLight = 5,
        Anomaly06_OpenRoomDoor = 6,
        Anomaly07_WrongRoomNumber = 7,
        Anomaly08_DistantFigure = 8,
        Anomaly09_MovingChair = 9,
        Anomaly10_MissingFurniture = 10,
        Anomaly11_WrongWallpaper = 11,
        Anomaly12_BloodMark = 12,
        Anomaly13_NoticeboardChange = 13,
        Anomaly14_MissingPin = 14,
        Anomaly15_ExtraPin = 15,
        Anomaly16_Wheelchair = 16,
        Anomaly17_RollingCan = 17,
        Anomaly18_Blackout = 18,
        Anomaly19_Arachnid = 19,
        Anomaly20_IncidentReportRewrite = 20
    }

    public enum AnomalyDifficulty
    {
        Subtle = 0,
        Moderate = 1,
        Severe = 2
    }

    public enum LoopDecision
    {
        None = 0,
        GoOn = 1,
        GoBack = 2
    }

    public enum LoopState
    {
        Exploring = 0,
        DecisionPending = 1,
        Transitioning = 2,
        FailedResetting = 3,
        AtticReady = 4
    }

    public enum FailureConsequenceTier
    {
        EarlySubtle = 0,
        MidEscalation = 1,
        SevereFold = 2
    }

    /// <summary>
    /// Interface implemented by each reversible anomaly module managed by AnomalyManager.
    /// </summary>
    public interface IAnomalyHandler
    {
        AnomalyId Id { get; }
        bool IsActive { get; }
        bool Activate(AnomalyExecutionContext context);
        void Tick(AnomalyExecutionContext context, float deltaTime);
        void Restore(AnomalyExecutionContext context);
    }

    /// <summary>
    /// Shared runtime context passed to anomaly handlers so anomalies stay decoupled from direct global singletons.
    /// </summary>
    public sealed class AnomalyExecutionContext
    {
        public SceneSnapshotRestorer SnapshotRestorer;
        public NoticeboardPinSystem NoticeboardSystem;
        public Transform PlayerTransform;
        public Camera PlayerCamera;
        public EndlessHallway.Observer.ObserverAI ObserverAI;
        public EndlessHallway.Audio.AudioManager AudioManager;
        public EndlessHallway.Lighting.LightingController LightingController;
        public EndlessHallway.Lighting.CameraHorrorController CameraHorrorController;
        public Material AlternatePortraitMaterial;
        public Material WrongPlaque241Material;
        public Material WrongWallpaperMaterial;
        public Material BloodMarkMaterial;
        public Material AlteredNoticeMaterial;
        public Material RewrittenReportMaterial;
        public Material ArachnidMaterial;
        public GameObject PushPinPrefab;
        public Material PushPinRedMaterial;
        public Material PushPinSteelMaterial;
        public AudioClip CanRollClip;
        public AudioClip ArachnidRustleClip;
        public readonly List<string> RuntimeNotes = new List<string>();
    }
}
