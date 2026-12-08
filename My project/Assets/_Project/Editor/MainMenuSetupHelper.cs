using System.Collections.Generic;
using EndlessHallway.Cinematics;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Builds and wires the psychological horror Main Menu uGUI Canvas, single EventSystem
    /// (InputSystemUIInputModule), procedural sprite assets, OFL fonts, button navigation,
    /// hover/click audio, and MainMenuController references in Hotel_MarrowPoint.unity.
    /// </summary>
    public static class MainMenuSetupHelper
    {
        private const string UiDir = "Assets/_Project/Art/Cinematics/Opening/UI";
        private const string FontsDir = "Assets/_Project/Fonts";
        private const string AudioUiBase = "Assets/_Project/Art/DownloadedAssets/08_Audio/Elevator/Kenney_Interface_Sounds/Audio";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        [MenuItem("Endless Hallway/Setup Main Menu UI")]
        public static void RebuildMainMenuInActiveScene()
        {
            GameObject systemsRoot = GameObject.Find("--- SYSTEMS ---");
            if (systemsRoot == null)
            {
                Debug.LogError("[MainMenuSetup] '--- SYSTEMS ---' root object not found.");
                return;
            }

            Transform cinematicRoot = systemsRoot.transform.Find("OpeningCinematic");
            if (cinematicRoot == null)
            {
                Debug.LogError("[MainMenuSetup] 'OpeningCinematic' not found under '--- SYSTEMS ---'. It holds the MainMenuController and the story CinematicIntroDirector.");
                return;
            }

            MainMenuController controller = cinematicRoot.GetComponent<MainMenuController>();
            if (controller == null)
            {
                controller = cinematicRoot.gameObject.AddComponent<MainMenuController>();
            }

            BuildAndBindMainMenu(systemsRoot.transform, cinematicRoot, controller);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[MainMenuSetup] Main Menu Canvas, EventSystem, and button wiring updated and saved.");
        }

        public static void BuildAndBindMainMenu(
            Transform systemsRoot,
            Transform cinematicRoot,
            MainMenuController controller)
        {
            EnsureFolder(UiDir);

            Sprite vignetteSprite = CreateOrUpdateVignetteSprite(UiDir + "/UI_MenuVignette.png");
            Sprite panelFillSprite = CreateOrUpdateNineSlicePlateSprite(
                UiDir + "/UI_MenuPanelPlate.png", 64, 8, false);
            Sprite frameBorderSprite = CreateOrUpdateNineSliceBorderSprite(
                UiDir + "/UI_MenuBrassBorder.png", 64, 8, 2);

            Font displayFont = LoadFont(FontsDir + "/Marcellus-Regular.ttf");
            Font subtitleFont = LoadFont(FontsDir + "/CrimsonText-Regular.ttf");
            Font uiFont = LoadFont(FontsDir + "/Lato-SemiBold.ttf");
            Font uiRegularFont = LoadFont(FontsDir + "/Lato-Regular.ttf");

            EventSystem evSystem = EnsureSingleEventSystem(systemsRoot);

            Transform uiRoot = GetOrCreateTopLevelRoot("--- UI ---");
            // The canvas is usually inactive between sessions, so GameObject.Find would miss it and
            // leave a stale copy behind. Remove every scene copy, active or not.
            Canvas[] existingCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existingCanvases.Length; i++)
            {
                if (existingCanvases[i] != null && existingCanvases[i].name == "MainMenuCanvas")
                {
                    Object.DestroyImmediate(existingCanvases[i].gameObject);
                }
            }

            GameObject canvasGo = new GameObject(
                "MainMenuCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(CanvasGroup));
            canvasGo.transform.SetParent(uiRoot, false);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            canvas.pixelPerfect = false;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GraphicRaycaster raycaster = canvasGo.GetComponent<GraphicRaycaster>();
            raycaster.enabled = true;
            raycaster.ignoreReversedGraphics = true;
            raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

            CanvasGroup canvasGroup = canvasGo.GetComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.ignoreParentGroups = false;

            // Vignette overlay around screen perimeter keeping building center clear
            GameObject vignetteGo = CreateUiElement("MenuVignette", canvasGo.transform, typeof(Image));
            RectTransform vignetteRt = vignetteGo.GetComponent<RectTransform>();
            vignetteRt.anchorMin = Vector2.zero;
            vignetteRt.anchorMax = Vector2.one;
            vignetteRt.offsetMin = Vector2.zero;
            vignetteRt.offsetMax = Vector2.zero;
            Image vignetteImg = vignetteGo.GetComponent<Image>();
            vignetteImg.sprite = vignetteSprite;
            vignetteImg.color = Color.white;
            vignetteImg.raycastTarget = false;

            // Centered Menu Card (660 x 476 at 1920x1080, scaled proportionally at all 16:9 resolutions)
            GameObject panelGo = CreateUiElement("MenuPanel", canvasGo.transform, typeof(Image), typeof(Shadow));
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(660f, 544f);

            Image panelBg = panelGo.GetComponent<Image>();
            panelBg.sprite = panelFillSprite;
            panelBg.type = Image.Type.Sliced;
            panelBg.color = new Color(0.052f, 0.048f, 0.046f, 0.91f);
            panelBg.raycastTarget = false;

            Shadow panelShadow = panelGo.GetComponent<Shadow>();
            panelShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            panelShadow.effectDistance = new Vector2(0f, -6f);

            // Outer brass border
            GameObject borderGo = CreateUiElement("PanelBrassBorder", panelGo.transform, typeof(Image));
            StretchFull(borderGo.GetComponent<RectTransform>(), 0f);
            Image borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = frameBorderSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(0.60f, 0.49f, 0.30f, 0.56f);
            borderImg.raycastTarget = false;

            // Subtle inner hairline frame
            GameObject innerBorderGo = CreateUiElement("PanelInnerHairline", panelGo.transform, typeof(Image));
            StretchFull(innerBorderGo.GetComponent<RectTransform>(), 11f);
            Image innerBorderImg = innerBorderGo.GetComponent<Image>();
            innerBorderImg.sprite = frameBorderSprite;
            innerBorderImg.type = Image.Type.Sliced;
            innerBorderImg.color = new Color(0.45f, 0.37f, 0.24f, 0.28f);
            innerBorderImg.raycastTarget = false;

            // Eyebrow archival mark
            CreateCenteredLabel(
                "EyebrowLabel",
                panelGo.transform,
                "MARROW POINT ARCHIVE",
                uiFont,
                13,
                FontStyle.Normal,
                new Color(0.75f, 0.62f, 0.40f, 0.92f),
                new Vector2(0f, 218f),
                new Vector2(540f, 24f),
                false);

            // Main Title
            CreateCenteredLabel(
                "TitleText",
                panelGo.transform,
                "THE ENDLESS HALLWAY",
                displayFont,
                40,
                FontStyle.Normal,
                new Color(0.94f, 0.90f, 0.81f, 1f),
                new Vector2(0f, 174f),
                new Vector2(580f, 54f),
                true);

            // Thin brass hairline divider
            GameObject dividerGo = CreateUiElement("TitleDivider", panelGo.transform, typeof(Image));
            RectTransform divRt = dividerGo.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0.5f, 0.5f);
            divRt.anchorMax = new Vector2(0.5f, 0.5f);
            divRt.pivot = new Vector2(0.5f, 0.5f);
            divRt.anchoredPosition = new Vector2(0f, 136f);
            divRt.sizeDelta = new Vector2(310f, 1.5f);
            Image divImg = dividerGo.GetComponent<Image>();
            divImg.color = new Color(0.60f, 0.49f, 0.30f, 0.58f);
            divImg.raycastTarget = false;

            // Subtitle
            CreateCenteredLabel(
                "SubtitleText",
                panelGo.transform,
                "Marrow Point Residences | October 1974",
                subtitleFont,
                21,
                FontStyle.Normal,
                new Color(0.75f, 0.68f, 0.55f, 0.95f),
                new Vector2(0f, 104f),
                new Vector2(540f, 30f),
                true);

            // Buttons (consistent 460 x 54, vertical spacing 14px -> pitch 68px)
            Button btnNewGame = CreateMenuButton(
                "Btn_NewGame",
                "NEW GAME",
                panelGo.transform,
                new Vector2(0f, 32f),
                new Vector2(460f, 54f),
                panelFillSprite,
                frameBorderSprite,
                uiFont,
                18);

            Button btnEnterLobby = CreateMenuButton(
                "Btn_EnterLobby",
                "ENTER LOBBY",
                panelGo.transform,
                new Vector2(0f, -36f),
                new Vector2(460f, 54f),
                panelFillSprite,
                frameBorderSprite,
                uiFont,
                18);

            Button btnSettings = CreateMenuButton(
                "Btn_Settings",
                "SETTINGS",
                panelGo.transform,
                new Vector2(0f, -104f),
                new Vector2(460f, 54f),
                panelFillSprite,
                frameBorderSprite,
                uiFont,
                18);

            Button btnQuit = CreateMenuButton(
                "Btn_Quit",
                "QUIT",
                panelGo.transform,
                new Vector2(0f, -172f),
                new Vector2(460f, 54f),
                panelFillSprite,
                frameBorderSprite,
                uiFont,
                18);

            ConfigureVerticalNavigation(btnNewGame, btnEnterLobby, btnSettings, btnQuit);

            // Restrained footer hint
            CreateCenteredLabel(
                "FooterHint",
                panelGo.transform,
                "Escape skips the opening sequence",
                uiRegularFont,
                15,
                FontStyle.Normal,
                new Color(0.63f, 0.59f, 0.52f, 0.92f),
                new Vector2(0f, -232f),
                new Vector2(460f, 24f),
                false);

            // Persistent click events on Buttons pointing straight to MainMenuController
            UnityEventTools.AddPersistentListener(btnNewGame.onClick, controller.StartNewGame);
            UnityEventTools.AddPersistentListener(btnEnterLobby.onClick, controller.ContinueOrEnterLobby);
            UnityEventTools.AddPersistentListener(btnQuit.onClick, controller.QuitGame);
            UnityEventTools.AddPersistentListener(btnSettings.onClick, controller.OpenSettings);

            // Dedicated 2D UI AudioSource under OpeningCinematic so it never collides with narrative audio pitch
            Transform uiAudioTr = cinematicRoot.Find("MainMenu_UIAudio");
            if (uiAudioTr == null)
            {
                GameObject uiAudioGo = new GameObject("MainMenu_UIAudio");
                uiAudioGo.transform.SetParent(cinematicRoot, false);
                uiAudioTr = uiAudioGo.transform;
            }
            AudioSource uiAudio = uiAudioTr.TryGetComponent(out AudioSource existingSrc)
                ? existingSrc
                : uiAudioTr.gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.loop = false;
            uiAudio.spatialBlend = 0f;
            uiAudio.ignoreListenerPause = true;

            AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioUiBase}/tick_002.ogg");
            AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioUiBase}/click_003.ogg");

            controller.ConfigureUiRuntime(
                canvas,
                canvasGroup,
                panelRt,
                btnNewGame,
                btnEnterLobby,
                btnQuit,
                evSystem,
                uiAudio,
                hoverClip,
                clickClip);

            // Start inactive until MainMenuController.OpenMenu() shows it cleanly in Start()
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            canvasGo.SetActive(false);

            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(canvasGo);
            EditorUtility.SetDirty(evSystem.gameObject);
        }

        private static EventSystem EnsureSingleEventSystem(Transform systemsRoot)
        {
            EventSystem[] allSystems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            EventSystem primary = null;
            for (int i = 0; i < allSystems.Length; i++)
            {
                if (allSystems[i] == null) continue;
                if (primary == null)
                {
                    primary = allSystems[i];
                }
                else
                {
                    Object.DestroyImmediate(allSystems[i].gameObject);
                }
            }

            if (primary == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                esGo.transform.SetParent(systemsRoot, false);
                primary = esGo.GetComponent<EventSystem>();
            }
            else if (primary.transform.parent == null)
            {
                primary.transform.SetParent(systemsRoot, false);
            }

            primary.gameObject.SetActive(true);
            primary.sendNavigationEvents = true;
            primary.pixelDragThreshold = 10;

            InputSystemUIInputModule uiModule = primary.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null)
            {
                uiModule = primary.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            uiModule.enabled = true;

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset != null)
            {
                uiModule.actionsAsset = inputAsset;
                Dictionary<string, InputActionReference> refs = LoadUiActionReferences();
                if (refs.TryGetValue("UI/Point", out var rPoint)) uiModule.point = rPoint;
                if (refs.TryGetValue("UI/Click", out var rClick)) uiModule.leftClick = rClick;
                if (refs.TryGetValue("UI/RightClick", out var rRight)) uiModule.rightClick = rRight;
                if (refs.TryGetValue("UI/MiddleClick", out var rMid)) uiModule.middleClick = rMid;
                if (refs.TryGetValue("UI/ScrollWheel", out var rScroll)) uiModule.scrollWheel = rScroll;
                if (refs.TryGetValue("UI/Navigate", out var rNav)) uiModule.move = rNav;
                if (refs.TryGetValue("UI/Submit", out var rSub)) uiModule.submit = rSub;
                if (refs.TryGetValue("UI/Cancel", out var rCancel)) uiModule.cancel = rCancel;
            }

            return primary;
        }

        private static Dictionary<string, InputActionReference> LoadUiActionReferences()
        {
            Dictionary<string, InputActionReference> map = new Dictionary<string, InputActionReference>();
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is InputActionReference r && r.action != null)
                {
                    string full = $"{r.action.actionMap?.name}/{r.action.name}";
                    map[full] = r;
                }
            }
            return map;
        }

        private static Button CreateMenuButton(
            string name,
            string label,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite fillSprite,
            Sprite borderSprite,
            Font font,
            int fontSize)
        {
            GameObject go = CreateUiElement(name, parent, typeof(Image), typeof(Button), typeof(MenuButtonVisual));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image fill = go.GetComponent<Image>();
            fill.sprite = fillSprite;
            fill.type = Image.Type.Sliced;
            fill.color = new Color(0.082f, 0.076f, 0.072f, 0.94f);
            fill.raycastTarget = true;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = fill;
            btn.transition = Selectable.Transition.None;
            btn.interactable = true;

            GameObject borderGo = CreateUiElement("Border", go.transform, typeof(Image));
            StretchFull(borderGo.GetComponent<RectTransform>(), 0f);
            Image borderImg = borderGo.GetComponent<Image>();
            borderImg.sprite = borderSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(0.56f, 0.45f, 0.27f, 0.56f);
            borderImg.raycastTarget = false;

            Image leftTick = CreateTick("LeftTick", go.transform, -size.x * 0.5f + 16f);
            Image rightTick = CreateTick("RightTick", go.transform, size.x * 0.5f - 16f);

            GameObject labelGo = CreateUiElement("Label", go.transform, typeof(Text));
            StretchFull(labelGo.GetComponent<RectTransform>(), 0f);
            Text txt = labelGo.GetComponent<Text>();
            txt.text = label;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Normal;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.90f, 0.86f, 0.76f, 1f);
            txt.raycastTarget = false;

            MenuButtonVisual visual = go.GetComponent<MenuButtonVisual>();
            visual.ConfigureReferences(btn, fill, borderImg, txt, leftTick, rightTick);
            return btn;
        }

        private static Image CreateTick(string name, Transform parent, float xPos)
        {
            GameObject tickGo = CreateUiElement(name, parent, typeof(Image));
            RectTransform rt = tickGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xPos, 0f);
            rt.sizeDelta = new Vector2(10f, 2f);
            Image img = tickGo.GetComponent<Image>();
            img.color = new Color(0.84f, 0.69f, 0.41f, 0f);
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        private static void ConfigureVerticalNavigation(params Button[] buttons)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Navigation nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = buttons[(i - 1 + buttons.Length) % buttons.Length],
                    selectOnDown = buttons[(i + 1) % buttons.Length]
                };
                buttons[i].navigation = nav;
            }
        }

        private static Text CreateCenteredLabel(
            string name,
            Transform parent,
            string content,
            Font font,
            int fontSize,
            FontStyle style,
            Color color,
            Vector2 anchoredPos,
            Vector2 size,
            bool addShadow)
        {
            GameObject go = CreateUiElement(name, parent, typeof(Text));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.GetComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.color = color;
            txt.raycastTarget = false;

            if (addShadow)
            {
                Shadow s = go.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.78f);
                s.effectDistance = new Vector2(1.5f, -2f);
            }

            return txt;
        }

        private static Sprite CreateOrUpdateVignetteSprite(string assetPath)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx * 0.72f + ny * ny * 1.1f);
                    float edge = Mathf.SmoothStep(0.32f, 1.32f, dist);
                    float alpha = Mathf.Clamp01(0.06f + edge * 0.58f);
                    tex.SetPixel(x, y, new Color(0.012f, 0.013f, 0.018f, alpha));
                }
            }
            tex.Apply();
            return WritePngAndImportSprite(tex, assetPath, Vector4.zero);
        }

        private static Sprite CreateOrUpdateNineSlicePlateSprite(string assetPath, int size, int border, bool outlineOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            return WritePngAndImportSprite(tex, assetPath, new Vector4(border, border, border, border));
        }

        private static Sprite CreateOrUpdateNineSliceBorderSprite(string assetPath, int size, int border, int thickness)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                bool edgeY = y < thickness || y >= size - thickness;
                for (int x = 0; x < size; x++)
                {
                    bool edgeX = x < thickness || x >= size - thickness;
                    tex.SetPixel(x, y, (edgeX || edgeY) ? Color.white : new Color(1f, 1f, 1f, 0f));
                }
            }
            tex.Apply();
            return WritePngAndImportSprite(tex, assetPath, new Vector4(border, border, border, border));
        }

        private static Sprite WritePngAndImportSprite(Texture2D tex, string assetPath, Vector4 border)
        {
            string fullPath = System.IO.Path.GetFullPath(assetPath);
            System.IO.File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Font LoadFont(string assetPath)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(assetPath);
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }

        private static GameObject CreateUiElement(string name, Transform parent, params System.Type[] components)
        {
            List<System.Type> types = new List<System.Type> { typeof(RectTransform) };
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != typeof(RectTransform)) types.Add(components[i]);
            }

            GameObject go = new GameObject(name, types.ToArray());
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static Transform GetOrCreateTopLevelRoot(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
            {
                go = new GameObject(name);
            }
            return go.transform;
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
