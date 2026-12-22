using System.Collections.Generic;
using System.Linq;
using EndlessHallway.Finale;
using EndlessHallway.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// The Poly Haven Lantern_01 FBX imports its brass body as an empty mesh (0 vertices), so every lantern made
    /// from it showed only a floating glass shell; the finale hand lantern was that shell plus a bright cube.
    /// This swaps those lanterns for the wooden carry lantern (which imports cleanly and has a handle strap) and
    /// rebuilds the hand lantern so it is held in the player's left fist by <see cref="HandCarriedLantern"/>.
    /// Safe to run again: it rebuilds the same children each time.
    /// </summary>
    public static class LanternRepairEditor
    {
        private const string WoodenLanternPath = "Assets/_Project/Art/DownloadedAssets/04_Story_Props/Lantern/wooden_lantern_01/wooden_lantern_01_2k.fbx";
        private const string LitGlassPath = "Assets/_Project/Art/Materials/Generated/MAT_LanternGlass_Lit.mat";
        private const string SwapName = "__WoodenLantern";
        private const float TableLanternHeight = 0.34f;
        private const float HandLanternHeight = 0.30f;

        [MenuItem("Tools/The Endless Hallway/Repair Lanterns")]
        public static void RunMenu()
        {
            Debug.Log("[LanternRepair]\n" + Apply());
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        public static string Apply()
        {
            var log = new System.Text.StringBuilder();
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(WoodenLanternPath);
            if (source == null)
            {
                return "Wooden lantern model not found at " + WoodenLanternPath;
            }

            Material litGlass = LitGlass();
            FinaleLantern finaleLantern = Object.FindFirstObjectByType<FinaleLantern>(FindObjectsInactive.Include);
            GameObject finaleTableLantern = null;
            if (finaleLantern != null)
            {
                finaleTableLantern = new SerializedObject(finaleLantern).FindProperty("tableLantern").objectReferenceValue as GameObject;
            }

            // Scene lanterns built from the broken FBX (skip the hand lantern, rebuilt below).
            foreach (Transform t in AllSceneTransforms().Where(t => t.name == "Lantern_01_2k").ToList())
            {
                if (t.GetComponentInParent<FirstPersonController>(true) != null) continue;
                bool lit = finaleTableLantern != null && (t.gameObject == finaleTableLantern || t.IsChildOf(finaleTableLantern.transform) || finaleTableLantern.transform.IsChildOf(t));
                ReplaceBrokenBody(t, source, TableLanternHeight, lit ? litGlass : null);
                log.AppendLine($"{Path(t)}: wooden lantern{(lit ? " (lit glass)" : string.Empty)}");
            }

            log.AppendLine(RebuildHandLantern(source, litGlass));
            return log.ToString();
        }

        private static void ReplaceBrokenBody(Transform root, GameObject source, float height, Material glass)
        {
            foreach (Transform child in root.Cast<Transform>().ToList())
            {
                if (child.name == SwapName)
                {
                    Object.DestroyImmediate(child.gameObject);
                    continue;
                }

                MeshFilter mf = child.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Lantern_01"))
                {
                    child.gameObject.SetActive(false);
                }
            }

            GameObject swap = CreateWoodenLantern(source, root, height, glass);
            swap.transform.position = root.position; // FBX origins sit on the base, so the lantern stands where the old one did.
        }

        private static string RebuildHandLantern(GameObject source, Material glass)
        {
            FirstPersonController controller = Object.FindFirstObjectByType<FirstPersonController>(FindObjectsInactive.Include);
            if (controller == null) return "No player: hand lantern skipped.";
            Transform hand = controller.transform.Find("Finale_HandLantern");
            if (hand == null) return "No Finale_HandLantern under the player: skipped.";

            bool wasActive = hand.gameObject.activeSelf;
            hand.localScale = Vector3.one;
            hand.localRotation = Quaternion.identity;

            foreach (Transform child in hand.Cast<Transform>().ToList())
            {
                MeshFilter mf = child.GetComponent<MeshFilter>();
                bool brokenModel = mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Lantern_01");
                if (brokenModel || child.name == SwapName)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            GameObject lantern = CreateWoodenLantern(source, hand, HandLanternHeight, glass);
            lantern.transform.localPosition = Vector3.zero;
            lantern.transform.localRotation = Quaternion.identity;
            foreach (Renderer r in lantern.GetComponentsInChildren<Renderer>(true))
            {
                // Right next to the camera: never culled, and its shadow would only blot out its own light.
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (r is MeshRenderer mr) mr.receiveGI = ReceiveGI.LightProbes;
            }

            Bounds b = LocalBounds(hand, lantern);
            float centreY = b.center.y;
            Transform light = hand.Find("HandLanternLight");
            if (light != null) light.localPosition = new Vector3(0f, centreY, 0f);
            Transform glow = hand.Find("HandLanternGlow");
            if (glow != null)
            {
                // Was a 22 x 30 cm glowing cube; now a small flame inside the glass.
                glow.localPosition = new Vector3(0f, centreY - 0.02f, 0f);
                glow.localScale = new Vector3(0.035f, 0.07f, 0.035f);
                glow.localRotation = Quaternion.identity;
            }

            HandCarriedLantern carry = hand.GetComponent<HandCarriedLantern>();
            if (carry == null) carry = hand.gameObject.AddComponent<HandCarriedLantern>();
            FirstPersonBody body = controller.GetComponentInChildren<FirstPersonBody>(true);
            // The handle strap runs across the top of the frame.
            carry.Configure(body, controller, new Vector3(0f, b.max.y - 0.015f, 0f));
            EditorUtility.SetDirty(carry);

            foreach (Transform t in hand.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            }

            hand.gameObject.SetActive(wasActive);
            return $"Finale_HandLantern: wooden lantern {b.size.y:F2} m tall, held by the left hand (handle at {b.max.y:F2} m).";
        }

        private static GameObject CreateWoodenLantern(GameObject source, Transform parent, float height, Material glass)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = SwapName;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localPosition = Vector3.zero;

            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true).ToList())
            {
                // The FBX's separate handle also imports empty; the strap on the main body is the handle.
                if (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0) Object.DestroyImmediate(mf.gameObject);
            }

            Bounds b = WorldBounds(go);
            float scale = height / Mathf.Max(0.01f, b.size.y);
            Vector3 parentScale = parent.lossyScale;
            go.transform.localScale = Vector3.one * scale / Mathf.Max(0.0001f, parentScale.y);
            b = WorldBounds(go);
            go.transform.position += new Vector3(parent.position.x - b.center.x, parent.position.y - b.min.y, parent.position.z - b.center.z);

            if (glass != null)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].name.ToLowerInvariant().Contains("glass")) mats[i] = glass;
                    }
                    r.sharedMaterials = mats;
                }
            }

            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            }

            return go;
        }

        private static Material LitGlass()
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(LitGlassPath);
            if (m != null) return m;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return null;
            string folder = System.IO.Path.GetDirectoryName(LitGlassPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));
            m = new Material(lit) { name = "MAT_LanternGlass_Lit" };
            // Smoked glass with the flame's warmth behind it.
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", new Color(1f, 0.78f, 0.45f, 0.38f));
            m.SetFloat("_Smoothness", 0.85f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * 1.6f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            AssetDatabase.CreateAsset(m, LitGlassPath);
            return m;
        }

        private static Bounds WorldBounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static Bounds LocalBounds(Transform space, GameObject go)
        {
            Bounds world = WorldBounds(go);
            Vector3 min = space.InverseTransformPoint(world.min);
            Vector3 max = space.InverseTransformPoint(world.max);
            var b = new Bounds((min + max) * 0.5f, Vector3.zero);
            b.Encapsulate(min);
            b.Encapsulate(max);
            return b;
        }

        private static IEnumerable<Transform> AllSceneTransforms()
        {
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) yield return t;
            }
        }

        private static string Path(Transform t)
        {
            string p = t.name;
            for (Transform c = t.parent; c != null; c = c.parent) p = c.name + "/" + p;
            return p;
        }
    }
}
