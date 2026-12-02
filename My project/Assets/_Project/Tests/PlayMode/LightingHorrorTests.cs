using System.Collections;
using System.Collections.Generic;
using EndlessHallway.Director;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class LightingHorrorTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null)
            {
                _created.Add(obj);
            }
            return obj;
        }

        private GameObject CreateSandboxRig(
            out LightingController lighting,
            out CameraHorrorController cameraHorror,
            out Light nearLight,
            out Light farLight,
            out Light fillLight,
            out Volume volume)
        {
            GameObject root = Track(new GameObject("LightingSandboxRoot"));

            LightingHorrorConfig lCfg = Track(ScriptableObject.CreateInstance<LightingHorrorConfig>());
            CameraHorrorConfig cCfg = Track(ScriptableObject.CreateInstance<CameraHorrorConfig>());

            GameObject camGo = Track(new GameObject("TestMainCamera"));
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.position = Vector3.zero;
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;

            cameraHorror = camGo.AddComponent<CameraHorrorController>();

            GameObject volGo = Track(new GameObject("TestVolume"));
            volGo.transform.SetParent(root.transform, false);
            volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            VolumeProfile profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            profile.Add<ColorAdjustments>(true).postExposure.Override(0.28f);
            profile.Add<Vignette>(true).intensity.Override(0.26f);
            profile.Add<FilmGrain>(true).intensity.Override(0.20f);
            profile.Add<ChromaticAberration>(true).intensity.Override(0.025f);
            volume.sharedProfile = profile;

            GameObject nearGo = Track(new GameObject("CorridorLight_Near"));
            nearGo.transform.SetParent(root.transform, false);
            nearGo.transform.position = new Vector3(0f, 3f, 2f);
            nearLight = nearGo.AddComponent<Light>();
            nearLight.type = LightType.Point;
            nearLight.intensity = 3.3f;
            nearLight.range = 11f;

            GameObject farGo = Track(new GameObject("CorridorLight_Far"));
            farGo.transform.SetParent(root.transform, false);
            farGo.transform.position = new Vector3(0f, 3f, 42f);
            farLight = farGo.AddComponent<Light>();
            farLight.type = LightType.Point;
            farLight.intensity = 3.3f;
            farLight.range = 11f;

            GameObject fillGo = Track(new GameObject("PlayerFillLight"));
            fillGo.transform.SetParent(camGo.transform, false);
            fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Spot;
            fillLight.intensity = 1.25f;
            fillLight.range = 10f;

            GameObject ctrlGo = Track(new GameObject("LightingController"));
            ctrlGo.transform.SetParent(root.transform, false);
            lighting = ctrlGo.AddComponent<LightingController>();
            lighting.SetDependencies(lCfg, null, null, cameraHorror, camGo.transform, fillLight, volume);
            cameraHorror.SetDependencies(cCfg, cam, volume, null);

            lighting.RegisterLight(nearLight, HotelLightingZone.Corridor);
            lighting.RegisterLight(farLight, HotelLightingZone.Corridor);
            lighting.RegisterLight(fillLight, HotelLightingZone.Player);

            return root;
        }

        [UnityTest]
        public IEnumerator T01_LightingControllerInitializesAndRegistersLights()
        {
            CreateSandboxRig(out LightingController lighting, out CameraHorrorController cameraHorror, out Light nearLight, out Light farLight, out Light fillLight, out _);
            yield return null;

            Assert.GreaterOrEqual(lighting.RegisteredLightCount, 3);
            Assert.IsNotNull(lighting.Config);
            Assert.IsNotNull(cameraHorror.Config);
            Assert.Greater(nearLight.intensity, 2.5f);
            Assert.Greater(farLight.intensity, 2.5f);
            Assert.Greater(fillLight.intensity, 1.0f);
        }

        [UnityTest]
        public IEnumerator T02_FlickerEventExecutesAndChangesAffectedLightIntensity()
        {
            CreateSandboxRig(out LightingController lighting, out _, out Light nearLight, out Light farLight, out _, out _);
            yield return null;

            float nearBefore = nearLight.intensity;
            float farBefore = farLight.intensity;

            LightingEvent evt = LightingEvent.CreateFlicker(
                FlickerProfile.ShortIrregular,
                HotelLightingZone.Corridor,
                nearLight.transform.position,
                6.0f,
                1.0f,
                0.15f);

            bool triggered = lighting.TriggerFlickerEvent(evt, false);
            Assert.IsTrue(triggered);

            yield return null;

            LightFlickerController nearFlicker = nearLight.GetComponent<LightFlickerController>();
            LightFlickerController farFlicker = farLight.GetComponent<LightFlickerController>();

            Assert.IsTrue(nearFlicker.IsFlickering);
            Assert.IsFalse(farFlicker.IsFlickering);
            Assert.Less(nearLight.intensity, nearBefore);
            Assert.AreEqual(farBefore, farLight.intensity, 0.25f);
        }

        [UnityTest]
        public IEnumerator T03_FlickerCooldownEnforcesRateLimit()
        {
            CreateSandboxRig(out LightingController lighting, out _, out Light nearLight, out _, out _, out _);
            yield return null;

            LightingEvent evt = LightingEvent.CreateFlicker(
                FlickerProfile.SubtleInstability,
                HotelLightingZone.Corridor,
                nearLight.transform.position,
                5.0f,
                0.6f,
                0.5f);

            bool first = lighting.TriggerFlickerEvent(evt, false);
            bool secondImmediate = lighting.TriggerFlickerEvent(evt, false);

            Assert.IsTrue(first);
            Assert.IsFalse(secondImmediate);
            Assert.Greater(lighting.GlobalFlickerCooldownRemaining, 1.0f);
        }

        [UnityTest]
        public IEnumerator T04_LocalizedDarknessOnlyDimsLightsWithinRadius()
        {
            CreateSandboxRig(out LightingController lighting, out _, out Light nearLight, out Light farLight, out _, out _);
            yield return null;

            float farBefore = farLight.intensity;
            lighting.TriggerLocalizedDarkness(nearLight.transform.position, 8.0f, 2.5f, 0.08f);

            yield return null;
            yield return null;

            Assert.AreEqual(1, lighting.ActiveLocalizedDarknessCount);
            Assert.Less(nearLight.intensity, farBefore * 0.45f);
            Assert.Greater(farLight.intensity, farBefore * 0.85f);
        }

        [UnityTest]
        public IEnumerator T05_DreadProgressionUpdatesLightingAndCameraUnease()
        {
            CreateSandboxRig(out LightingController lighting, out CameraHorrorController cameraHorror, out Light nearLight, out _, out _, out _);
            yield return null;

            lighting.SetDebugDreadOverride(5f);
            cameraHorror.SetDebugDreadOverride(5f);
            for (int i = 0; i < 6; i++) yield return null;

            float calmIntensity = nearLight.intensity;
            float calmVignette = cameraHorror.CurrentVignetteIntensity;
            Assert.AreEqual(DreadTier.Calm, lighting.CurrentDreadTier);

            lighting.SetDebugDreadOverride(92f);
            cameraHorror.SetDebugDreadOverride(92f);
            float timeout = Time.realtimeSinceStartup + 4.0f;
            while (lighting.CurrentDreadTier != DreadTier.Critical && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.AreEqual(DreadTier.Critical, lighting.CurrentDreadTier);
            Assert.Less(nearLight.intensity, calmIntensity * 0.85f);
            Assert.Greater(cameraHorror.CurrentVignetteIntensity, calmVignette);
        }

        [UnityTest]
        public IEnumerator T06_BlackoutDropsLightsAndGraduallyRecovers()
        {
            CreateSandboxRig(out LightingController lighting, out _, out Light nearLight, out Light farLight, out Light fillLight, out _);
            yield return null;

            float baselineNear = nearLight.intensity;
            bool started = lighting.TriggerBlackout(0.35f, true);
            Assert.IsTrue(started);

            yield return null;

            Assert.IsTrue(lighting.IsBlackoutActive);
            Assert.Less(nearLight.intensity, 0.05f);
            Assert.Less(farLight.intensity, 0.05f);
            Assert.Less(fillLight.intensity, 0.35f);

            // Wait through hold (0.35s) + default recovery (3.2s) cleanly
            float timeout = Time.realtimeSinceStartup + 5.5f;
            while (lighting.IsBlackoutActive && Time.realtimeSinceStartup < timeout)
            {
                yield return null;
            }

            Assert.IsFalse(lighting.IsBlackoutActive);
            Assert.Greater(nearLight.intensity, baselineNear * 0.65f);
        }

        [UnityTest]
        public IEnumerator T07_TensionDirectorIntegrationAndDarknessSampling()
        {
            CreateSandboxRig(out LightingController lighting, out _, out Light nearLight, out _, out _, out _);

            GameObject dirGo = Track(new GameObject("TensionDirector"));
            TensionDirector director = dirGo.AddComponent<TensionDirector>();
            lighting.SetDependencies(null, director, null, null, nearLight.transform, null, null);
            yield return null;

            float litDarkness = lighting.GetNormalizedDarknessAt(nearLight.transform.position);
            Assert.Less(litDarkness, 0.55f);

            ScareEvent flickerEvt = Track(ScriptableObject.CreateInstance<ScareEvent>());
            flickerEvt.Configure("TestFlicker", ScareEventType.LightFlicker, 1, 8, 10f, 5f, 1f);

            bool accepted = ((ILightingDirectorBridge)lighting).TriggerLightingEvent(flickerEvt);
            Assert.IsTrue(accepted);

            ScareEvent blackoutEvt = Track(ScriptableObject.CreateInstance<ScareEvent>());
            blackoutEvt.Configure("TestBlackout", ScareEventType.Blackout, 1, 8, 10f, 5f, 1f, duration: 0.4f);
            bool blackoutAccepted = ((ILightingDirectorBridge)lighting).TriggerLightingEvent(blackoutEvt);
            Assert.IsTrue(blackoutAccepted);

            yield return null;
            Assert.Greater(lighting.GetNormalizedDarknessAt(nearLight.transform.position), 0.85f);
        }

        [UnityTest]
        public IEnumerator T08_ObserverStatesDriveLightingMoodAndVanishPulse()
        {
            CreateSandboxRig(out LightingController lighting, out _, out Light nearLight, out _, out _, out _);

            GameObject obsGo = Track(new GameObject("Observer"));
            obsGo.transform.position = nearLight.transform.position + new Vector3(0f, -3f, 0f);
            ObserverAI observer = obsGo.AddComponent<ObserverAI>();
            ObserverConfig obsCfg = Track(ScriptableObject.CreateInstance<ObserverConfig>());
            observer.Initialize(obsCfg, null, nearLight.transform, null);
            lighting.SetDependencies(null, null, observer, null, nearLight.transform, null, null);
            yield return null;

            float beforeWatch = nearLight.intensity;
            observer.AppearAt(obsGo.transform.position, Vector3.back, ObserverState.Watching, "TestWatch");
            yield return null;

            Assert.AreEqual(ObserverState.Watching, lighting.LastKnownObserverState);
            Assert.Less(nearLight.intensity, beforeWatch);

            observer.TriggerVanish("TestVanish");
            yield return null;
            Assert.AreEqual(ObserverState.Vanish, lighting.LastKnownObserverState);
        }

        [UnityTest]
        public IEnumerator T09_CameraHorrorReturnsToBaselineWhenDisabledOrReset()
        {
            CreateSandboxRig(out _, out CameraHorrorController cameraHorror, out _, out _, out _, out _);
            yield return null;

            float baseFov = cameraHorror.BaselineFieldOfView;
            cameraHorror.SetDebugDreadOverride(95f);
            cameraHorror.TriggerImpact(0.9f);
            for (int i = 0; i < 6; i++) yield return null;

            Assert.Less(cameraHorror.TargetCamera.fieldOfView, baseFov);

            cameraHorror.EffectsEnabled = false;
            cameraHorror.RestoreBaselineImmediate();
            yield return null;

            Assert.AreEqual(baseFov, cameraHorror.TargetCamera.fieldOfView, 0.05f);
            Assert.AreEqual(0f, cameraHorror.CurrentImpactIntensity, 0.001f);
            Assert.Less(cameraHorror.transform.localPosition.magnitude, 0.001f);
        }

        [UnityTest]
        public IEnumerator T10_MissingVolumeProfileHandledSafelyWithoutNullExceptions()
        {
            GameObject root = Track(new GameObject("MissingVolSandbox"));
            GameObject camGo = Track(new GameObject("NoVolCamera"));
            camGo.transform.SetParent(root.transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            CameraHorrorController camHorror = camGo.AddComponent<CameraHorrorController>();
            LightingController lighting = root.AddComponent<LightingController>();

            GameObject emptyVolGo = Track(new GameObject("EmptyVolume"));
            emptyVolGo.transform.SetParent(root.transform, false);
            Volume emptyVol = emptyVolGo.AddComponent<Volume>();
            emptyVol.sharedProfile = null;

            camHorror.SetDependencies(null, cam, emptyVol, null);
            lighting.SetDependencies(null, null, null, camHorror, camGo.transform, null, emptyVol);

            yield return null;
            camHorror.SetDebugDreadOverride(85f);
            camHorror.TriggerImpact(0.6f);
            lighting.TriggerBlackout(0.25f, true);
            yield return null;

            Assert.IsFalse(camHorror.HasVolumeProfile);
            Assert.IsTrue(lighting.IsBlackoutActive);
        }

        [UnityTest]
        public IEnumerator T11_SceneReloadAndResetRestoreCleanLightingBaseline()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;

            LightingController sceneLighting = Object.FindFirstObjectByType<LightingController>();
            CameraHorrorController sceneCamHorror = Object.FindFirstObjectByType<CameraHorrorController>();
            Assert.IsNotNull(sceneLighting, "Hotel_MarrowPoint should contain LightingController.");
            Assert.IsNotNull(sceneCamHorror, "Main Camera should contain CameraHorrorController.");

            sceneLighting.TriggerBlackout(3.0f, true);
            yield return null;
            Assert.IsTrue(sceneLighting.IsBlackoutActive);

            // Reload scene mid-blackout to verify clean reset with zero stuck blackout
            AsyncOperation reload = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!reload.isDone) yield return null;
            yield return null;

            LightingController reloadedLighting = Object.FindFirstObjectByType<LightingController>();
            Assert.IsNotNull(reloadedLighting);
            Assert.IsFalse(reloadedLighting.IsBlackoutActive);
            Assert.Greater(reloadedLighting.RegisteredLightCount, 20);
        }

        [UnityTest]
        public IEnumerator T12_DebugOverlayHiddenByDefaultAndTogglesCleanly()
        {
            CreateSandboxRig(out LightingController lighting, out CameraHorrorController cameraHorror, out _, out _, out _, out _);
            LightingDebugOverlay overlay = lighting.gameObject.AddComponent<LightingDebugOverlay>();
            yield return null;

            Assert.IsFalse(overlay.IsOverlayVisible);
            overlay.ToggleOverlay();
            Assert.IsTrue(overlay.IsOverlayVisible);
            overlay.SetOverlayVisible(false);
            Assert.IsFalse(overlay.IsOverlayVisible);
            Assert.IsNotNull(cameraHorror);
        }
    }
}
