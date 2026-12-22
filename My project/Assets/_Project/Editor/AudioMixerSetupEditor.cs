using System;
using System.IO;
using System.Reflection;
using EndlessHallway.Horror;
using EndlessHallway.Settings;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Builds the game's AudioMixer: Master with Ambience, Effects and Voice groups, each with an
    /// exposed volume parameter that the settings screen drives. Unity has no public API for
    /// authoring mixers, so this uses the editor's own AudioMixerController through reflection.
    /// Safe to run again: an existing mixer with all groups is left alone.
    /// </summary>
    public static class AudioMixerSetupEditor
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        [MenuItem("Endless Hallway/Setup Audio Mixer")]
        public static void CreateOrRepairMixer()
        {
            string path = "Assets/_Project/Resources/" + SettingsManager.MixerResourcePath + ".mixer";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();

            Assembly editorAssembly = typeof(UnityEditor.Editor).Assembly;
            Type controllerType = editorAssembly.GetType("UnityEditor.Audio.AudioMixerController");
            Type groupType = editorAssembly.GetType("UnityEditor.Audio.AudioMixerGroupController");
            Type pathType = editorAssembly.GetType("UnityEditor.Audio.AudioGroupParameterPath");
            Type exposedType = editorAssembly.GetType("UnityEditor.Audio.ExposedAudioParameter");
            if (controllerType == null || groupType == null || pathType == null || exposedType == null)
            {
                Debug.LogError("[AudioMixerSetup] This Unity version does not expose the mixer authoring types. Create the mixer by hand (see SettingsManager for group and parameter names).");
                return;
            }

            UnityEngine.Object controller = AssetDatabase.LoadAssetAtPath(path, controllerType);
            if (controller == null)
            {
                controller = (UnityEngine.Object)controllerType.GetMethod("CreateMixerControllerAtPath", Any).Invoke(null, new object[] { path });
            }

            object master = controllerType.GetProperty("masterGroup", Any).GetValue(controller);
            AudioMixer mixer = (AudioMixer)controller;

            EnsureGroup(mixer, controller, controllerType, groupType, master, SettingsManager.AmbienceGroupName);
            EnsureGroup(mixer, controller, controllerType, groupType, master, SettingsManager.EffectsGroupName);
            EnsureGroup(mixer, controller, controllerType, groupType, master, SettingsManager.VoiceGroupName);

            // Horror layer: stingers get their own child of Effects (so the Effects slider still governs
            // them), and the ambience bed gets a child of Ambience with a separate duck parameter so
            // scare ducking never fights the Ambience slider.
            EnsureGroup(mixer, controller, controllerType, groupType, FindGroup(mixer, SettingsManager.EffectsGroupName), HorrorAudioController.HorrorGroupName);
            EnsureGroup(mixer, controller, controllerType, groupType, FindGroup(mixer, SettingsManager.AmbienceGroupName), HorrorAudioController.AmbienceBedGroupName);

            Expose(controller, controllerType, groupType, pathType, exposedType, mixer, SettingsManager.AmbienceGroupName, SettingsManager.AmbienceVolumeParam);
            Expose(controller, controllerType, groupType, pathType, exposedType, mixer, SettingsManager.EffectsGroupName, SettingsManager.EffectsVolumeParam);
            Expose(controller, controllerType, groupType, pathType, exposedType, mixer, SettingsManager.VoiceGroupName, SettingsManager.VoiceVolumeParam);
            Expose(controller, controllerType, groupType, pathType, exposedType, mixer, HorrorAudioController.AmbienceBedGroupName, HorrorAudioController.AmbienceBedDuckParam);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);
            Debug.Log($"[AudioMixerSetup] Mixer ready at {path}.");
        }

        private static void EnsureGroup(AudioMixer mixer, UnityEngine.Object controller, Type controllerType, Type groupType, object master, string name)
        {
            if (FindGroup(mixer, name) != null || master == null)
            {
                return;
            }

            object group = controllerType.GetMethod("CreateNewGroup", Any).Invoke(controller, new object[] { name, false });
            controllerType.GetMethod("AddChildToParent", Any).Invoke(controller, new[] { group, master });
            // Views only affect what the Audio Mixer window lists; a fresh mixer may have none yet.
            try
            {
                controllerType.GetMethod("AddGroupToCurrentView", Any)?.Invoke(controller, new[] { group });
            }
            catch (TargetInvocationException)
            {
            }
        }

        private static void Expose(
            UnityEngine.Object controller,
            Type controllerType,
            Type groupType,
            Type pathType,
            Type exposedType,
            AudioMixer mixer,
            string groupName,
            string parameterName)
        {
            if (mixer.GetFloat(parameterName, out _))
            {
                return;
            }

            AudioMixerGroup group = FindGroup(mixer, groupName);
            object volumeGuid = groupType.GetMethod("GetGUIDForVolume", Any).Invoke(group, null);
            object parameterPath = Activator.CreateInstance(pathType, Any, null, new[] { (object)group, volumeGuid }, null);
            controllerType.GetMethod("AddExposedParameter", Any).Invoke(controller, new[] { parameterPath });

            PropertyInfo exposedProp = controllerType.GetProperty("exposedParameters", Any);
            Array exposed = (Array)exposedProp.GetValue(controller);
            FieldInfo guidField = exposedType.GetField("guid");
            FieldInfo nameField = exposedType.GetField("name");
            for (int i = 0; i < exposed.Length; i++)
            {
                object entry = exposed.GetValue(i);
                if (guidField.GetValue(entry).Equals(volumeGuid))
                {
                    nameField.SetValue(entry, parameterName);
                    exposed.SetValue(entry, i);
                }
            }

            exposedProp.SetValue(controller, exposed);
            controllerType.GetMethod("OnChangedExposedParameter", Any)?.Invoke(controller, null);
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(name);
            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i].name == name) return groups[i];
            }

            return null;
        }
    }
}
