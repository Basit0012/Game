using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EndlessHallway.Editor
{
    public static class SceneRepairInspector
    {
        public static void CaptureMilestone3()
        {
            InspectAndCapture("milestone3");
        }

        public static void InspectAndCapture(string phaseTag)
        {
            string outDir = $@"C:\Users\BASIT\.gemini\antigravity\brain\583a4576-0ac7-4836-93f0-bdfaa97817ce\scratch\screenshots_{phaseTag}";
            Directory.CreateDirectory(outDir);

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/_Project/Scenes/Hotel_MarrowPoint.unity")
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hotel_MarrowPoint.unity");
            }

            // 1. Capture 10 viewpoints using an explicit URP camera matching Player camera settings
            var camGo = new GameObject("_TempInspectorCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var urp = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;

            var shots = new (string name, Vector3 pos, Vector3 lookAt)[]
            {
                ("01_Entrance", new Vector3(0f, 1.62f, -12.5f), new Vector3(0f, 1.4f, -4f)),
                ("02_Reception", new Vector3(0.5f, 1.62f, -10.5f), new Vector3(4.5f, 1.1f, -8.5f)),
                ("03_ElevatorLobby", new Vector3(-1.5f, 1.62f, -1.0f), new Vector3(-6.0f, 1.4f, -1.0f)),
                ("04_Corridor", new Vector3(0f, 1.62f, 4.0f), new Vector3(0f, 1.5f, 30.0f)),
                ("05_Room210", new Vector3(3.0f, 1.62f, 17.0f), new Vector3(6.5f, 1.0f, 17.0f)),
                ("06_Room212", new Vector3(-3.0f, 1.62f, 29.0f), new Vector3(-6.5f, 1.0f, 29.0f)),
                ("07_Room214", new Vector3(3.0f, 1.62f, 41.0f), new Vector3(6.5f, 1.0f, 41.0f)),
                ("08_Room216", new Vector3(-3.0f, 1.62f, 53.0f), new Vector3(-6.5f, 1.0f, 53.0f)),
                ("09_Staircase", new Vector3(0f, 1.62f, 60.5f), new Vector3(0f, 3.6f, 69.0f)),
                ("10_Attic", new Vector3(0f, 5.22f, 70.5f), new Vector3(0f, 5.0f, 78.0f)),
            };

            int w = 960, h = 540;
            RenderTexture rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            foreach (var s in shots)
            {
                camGo.transform.position = s.pos;
                camGo.transform.LookAt(s.lookAt);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, s.name + ".png"), tex.EncodeToPNG());
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);

            // 2. Audit every prop & architectural piece in the scene
            var sb = new StringBuilder();
            sb.AppendLine($"=== SCENE AUDIT ({phaseTag}) ===");
            foreach (string rootName in new[] { "--- ENVIRONMENT ---", "--- ROOMS ---", "--- ELEVATOR ---", "--- PROPS ---" })
            {
                GameObject root = GameObject.Find(rootName);
                if (root == null) continue;
                sb.AppendLine($"\n[{rootName}]");
                foreach (Transform child in root.transform)
                {
                    DumpHierarchy(child, sb, 1);
                }
            }
            File.WriteAllText(Path.Combine(outDir, $"audit_{phaseTag}.txt"), sb.ToString());
            Debug.Log($"[SceneRepairInspector] Captured 10 shots and wrote audit_{phaseTag}.txt to {outDir}");
        }

        private static void DumpHierarchy(Transform t, StringBuilder sb, int depth)
        {
            if (depth > 3) return;
            var rends = t.GetComponentsInChildren<Renderer>();
            string boundsStr = "";
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                boundsStr = $" | bCenter=({b.center.x:F2},{b.center.y:F2},{b.center.z:F2}) bSize=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) minY={b.min.y:F2}";
            }
            string colStr = t.GetComponent<Collider>() != null ? " [COL]" : "";
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name} pos=({t.position.x:F2},{t.position.y:F2},{t.position.z:F2}) rot=({t.eulerAngles.x:F0},{t.eulerAngles.y:F0},{t.eulerAngles.z:F0}) scale=({t.localScale.x:F2},{t.localScale.y:F2},{t.localScale.z:F2}){colStr}{boundsStr}");
            if (t.name.StartsWith("Room_") || t.name.StartsWith("CorridorSegment") || t.name == "Entrance_Reception_Lobby" || t.name == "Staircase_16Steps" || t.name == "Attic_ClimaxRoom" || t.name == "VintageSovietElevator")
            {
                foreach (Transform c in t)
                {
                    DumpHierarchy(c, sb, depth + 1);
                }
            }
        }
    }
}
