#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FinalCoat.EditorTools{
    public static class GameUIBuilder{
        const string UIFolder = "Assets/FinalCoat/Art/UI/";
        const string LogoPath = UIFolder + "logo_stroke.png";
        const int UILayer = 5;
        static readonly Color Panel = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color Navy = new Color(0.03f, 0.08f, 0.2f, 0.82f);
        static readonly Color Gold = new Color(1f, 0.8f, 0.1f);
        static Font font;
        static Button gear;
        static readonly Color Ink = new Color(0.03f, 0.09f, 0.2f);
        [MenuItem("Final Coat/Build Game UI")]
        static void BuildFromMenu(){
            Apply();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Final Coat: game UI built. Save the scene to keep it.");
        }

        public static void Apply(){
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var old = GameObject.Find("Game UI");
            if (old != null) Undo.DestroyObjectImmediate(old);
            var canvasGo = new GameObject("Game UI", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Game UI");
            canvasGo.layer = UILayer;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var top = canvasGo.transform;
            var gm = Object.FindFirstObjectByType<GameManager>();
            var hud = gm != null ? gm.GetComponent<PrototypeHUD>() : null;
            gear = null;
            if (hud != null) BuildHud(top, hud, gm);
            var menu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (menu != null) BuildMenuSettings(menu, hud);
            if (hud != null){
                var settings = BuildSettings(top, hud, true);
                settings.openButton = gear;
            }
            EnsureEventSystem();
            foreach (var loader in Object.FindObjectsByType<NextLevelLoader>(FindObjectsSortMode.None)){
                Undo.RecordObject(loader, "Game UI");
                loader.countdownText = CenterText(top, "Countdown", "", 30, new Vector2(0f, -150f), false);
            }
            foreach (var guide in Object.FindObjectsByType<TutorialGuide>(FindObjectsSortMode.None)) BuildTutorial(top, guide);
            var layer = UI("Fade Layer", top);
            Stretch(layer);
            var layerCanvas = layer.gameObject.AddComponent<Canvas>();
            layerCanvas.overrideSorting = true;
            layerCanvas.sortingOrder = 100;
            var fade = Box(layer, "Fade", Color.black);
            Stretch(fade.rectTransform);
            fade.gameObject.SetActive(false);
            var fadeTitle = CenterText(layer, "Fade Title", "", 56, Vector2.zero, false);
            if (gm != null){
                var screenFade = gm.GetComponent<ScreenFade>();
                if (screenFade == null) screenFade = Undo.AddComponent<ScreenFade>(gm.gameObject);
                Undo.RecordObject(screenFade, "Game UI");
                screenFade.image = fade;
                Undo.RecordObject(gm, "Game UI");
                gm.dropFade = screenFade;
            }
            foreach (var fall in Object.FindObjectsByType<WindowFall>(FindObjectsSortMode.None)){
                Undo.RecordObject(fall, "Game UI");
                fall.fadeImage = fade;
                fall.titleLabel = fadeTitle;
            }
            foreach (var heli in Object.FindObjectsByType<HelicopterToy>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                Undo.RecordObject(heli, "Game UI");
                heli.stateLabel = WorldLabel(heli.transform, "State Label", "", new Vector3(0f, 0.9f, 0f), 26);
            }
            foreach (var toy in Object.FindObjectsByType<WindUpToy>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                Undo.RecordObject(toy, "Game UI");
                toy.stateLabel = WorldLabel(toy.transform, "State Label", "", new Vector3(0f, 0.9f, 0f), 26);
            }
            foreach (var hint in Object.FindObjectsByType<HintLabel>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                Undo.RecordObject(hint, "Game UI");
                hint.label = WorldLabel(hint.transform, "Hint Label", hint.text, Vector3.zero, 40);
            }
            SwapMenuLogo();
            CalmJiggles();
        }

        static void BuildHud(Transform top, PrototypeHUD hud, GameManager gm){
            var root = UI("HUD", top);
            Stretch(root);
            int count = gm.toys != null ? gm.toys.Length : 2;
            Undo.RecordObject(hud, "Game UI");
            hud.root = root.gameObject;
            hud.scoreTitles = new Text[count];
            hud.stageTexts = new Text[count];
            hud.paintFills = new RectTransform[count];
            hud.paintFillImages = new Image[count];
            hud.snapCharges = new RectTransform[count];
            for (int i = 0; i < count; i++) BuildScorePanel(root, hud, i);
            gear = MenuButton(root, "Settings Gear", "", 72f, 72f, 0);
            Anchor((RectTransform)gear.transform, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(72f, 72f));
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var cog = ToyShape(gear.transform, "Cog", Vector2.zero, new Vector2(46f, 46f), Gold, knob);
            ToyShape(cog.transform, "Hole", Vector2.zero, new Vector2(18f, 18f), Ink, knob);
            Navigation none = gear.navigation;
            none.mode = Navigation.Mode.None;
            gear.navigation = none;
            hud.strandBanner = Box(root, "Strand Banner", hud.joinedColour);
            Anchor(hud.strandBanner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(700f, 46f));
            hud.strandText = Fill(hud.strandBanner.transform, "Text", hud.joinedText, 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            var notice = Box(root, "Notice", new Color(0f, 0f, 0f, 0.6f));
            Anchor(notice.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(800f, 46f));
            hud.noticeBox = notice.gameObject;
            hud.noticeText = Fill(notice.transform, "Text", "", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
            notice.gameObject.SetActive(false);
            var controls = Box(root, "Controls", new Color(0f, 0f, 0f, 0.5f));
            var crt = controls.rectTransform;
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(1f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.offsetMin = new Vector2(24f, 20f);
            crt.offsetMax = new Vector2(-24f, 120f);
            hud.controlsBox = controls.gameObject;
            var help = Fill(controls.transform, "Text",
                "P1: A / D move,  W jump,  S hold on,  Left Shift strand   (or controller 1)\n" +
                "P2: Arrows move,  Up jump,  Down hold on,  Right Shift strand   (or controller 2)\n" +
                "Controller: stick move, A jump, B hold on, X strand.   Esc / Start pause,  F1 hide help",
                19, FontStyle.Normal, TextAnchor.MiddleLeft);
            help.rectTransform.offsetMin = new Vector2(16f, 6f);
            help.rectTransform.offsetMax = new Vector2(-16f, -6f);
            var overlay = Box(root, "Overlay", new Color(0f, 0f, 0f, 0.5f));
            Stretch(overlay.rectTransform);
            hud.overlay = overlay.gameObject;
            hud.overlayTitle = CenterText(overlay.transform, "Title", "", 64, new Vector2(0f, 50f), true);
            hud.overlayBody = CenterText(overlay.transform, "Body", "", 26, new Vector2(0f, -40f), true);
            hud.overlayBody.rectTransform.sizeDelta = new Vector2(1400f, 110f);
            overlay.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        static void EnsureEventSystem(){
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(go, "Game UI");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        static void BuildMenuSettings(MainMenu menu, PrototypeHUD hud){
            var canvas = menu.menuRoot != null ? menu.menuRoot.transform : menu.homePanel.transform.parent;
            var old = canvas.Find("Settings");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var settings = BuildSettings(canvas, hud, false);
            var home = menu.homePanel.transform;
            var oldButton = home.Find("Settings Button");
            if (oldButton != null) Undo.DestroyObjectImmediate(oldButton.gameObject);
            var button = MenuButton(home, "Settings Button", "Settings", 520f, 76f, 34);
            button.transform.SetSiblingIndex(menu.playButton.transform.GetSiblingIndex() + 1);
            Undo.RecordObject(menu, "Game UI");
            menu.settingsButton = button;
            menu.settingsPanel = settings.panel;
            menu.settingsBackButton = settings.closeButton;
            menu.settingsFirst = settings.First;
            settings.closeButton = null;
        }

        static SettingsMenu BuildSettings(Transform parent, PrototypeHUD hud, bool inGame){
            var old = parent.Find("Settings");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var root = UI("Settings", parent);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Game UI");
            Stretch(root);
            var settings = root.gameObject.AddComponent<SettingsMenu>();
            settings.hud = hud;
            settings.pausesGame = inGame;
            var rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var card = Box(root, "Panel", new Color(0.03f, 0.09f, 0.2f, 0.96f));
            card.sprite = rounded;
            card.type = Image.Type.Sliced;
            card.raycastTarget = true;
            Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 920f));
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(60, 60, 36, 36);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            Line(card.transform, "Title", "SETTINGS", 48, Gold, TextAnchor.MiddleCenter, 64f);
            Line(card.transform, "Sound", "Sound", 30, Gold, TextAnchor.MiddleLeft, 44f);
            settings.masterSlider = SliderRow(card.transform, "Master volume");
            settings.musicSlider = SliderRow(card.transform, "Music");
            settings.sfxSlider = SliderRow(card.transform, "Sound effects");
            Line(card.transform, "Display", "Display", 30, Gold, TextAnchor.MiddleLeft, 44f);
            settings.fullscreenToggle = ToggleRow(card.transform, "Fullscreen");
            settings.helpToggle = ToggleRow(card.transform, "Show controls bar in game");
            Line(card.transform, "Controls", "Controls", 30, Gold, TextAnchor.MiddleLeft, 44f);
            Line(card.transform, "Control List",
                "Player 1:  A / D move,  W jump,  S hold on,  Left Shift strand\n" +
                "Player 2:  Arrows move,  Up jump,  Down hold on,  Right Shift strand\n" +
                "Controller:  stick move,  A jump,  B hold on,  X strand\n" +
                "Strand button:  tap = tug,  hold 1s = snap,  tap near partner = rejoin\n" +
                "Esc / Start pause,  F1 hide help", 21, Color.white, TextAnchor.UpperLeft, 140f);
            var close = MenuButton(card.transform, "Close Button", inGame ? "Resume" : "Back", 360f, 70f, 32);
            var closeLe = close.GetComponent<LayoutElement>();
            closeLe.flexibleWidth = 0f;
            settings.closeButton = close;
            settings.panel = card.gameObject;
            card.gameObject.SetActive(false);
            return settings;
        }

        static Text Line(Transform parent, string name, string text, int size, Color colour, TextAnchor align, float height){
            var t = MakeText(parent, name, text, size, size >= 30 ? FontStyle.Bold : FontStyle.Normal, align);
            t.color = colour;
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return t;
        }

        static RectTransform Row(Transform parent, string label){
            var row = UI(label + " Row", parent);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleLeft;
            h.spacing = 20f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            var t = MakeText(row, "Label", label, 26, FontStyle.Normal, TextAnchor.MiddleLeft);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 380f;
            le.preferredHeight = 48f;
            return row;
        }

        static DefaultControls.Resources Skin(){
            return new DefaultControls.Resources{
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd")
            };
        }

        static Slider SliderRow(Transform parent, string label){
            var row = Row(parent, label);
            var go = DefaultControls.CreateSlider(Skin());
            go.transform.SetParent(row, false);
            SetLayer(go);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = 420f;
            le.preferredHeight = 26f;
            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            foreach (var img in go.GetComponentsInChildren<Image>()){
                if (img.name == "Background") img.color = new Color(1f, 1f, 1f, 0.25f);
                else if (img.name == "Fill") img.color = Gold;
            }
            return slider;
        }

        static Toggle ToggleRow(Transform parent, string label){
            var row = Row(parent, label);
            var go = DefaultControls.CreateToggle(Skin());
            go.transform.SetParent(row, false);
            SetLayer(go);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = 44f;
            le.preferredHeight = 44f;
            var labelText = go.transform.Find("Label");
            if (labelText != null) Object.DestroyImmediate(labelText.gameObject);
            var bg = go.transform.Find("Background") as RectTransform;
            if (bg != null){
                bg.anchorMin = Vector2.zero;
                bg.anchorMax = Vector2.one;
                bg.offsetMin = Vector2.zero;
                bg.offsetMax = Vector2.zero;
                var check = bg.Find("Checkmark") as RectTransform;
                if (check != null){
                    check.anchorMin = Vector2.zero;
                    check.anchorMax = Vector2.one;
                    check.offsetMin = new Vector2(4f, 4f);
                    check.offsetMax = new Vector2(-4f, -4f);
                    check.GetComponent<Image>().color = Ink;
                }
            }
            return go.GetComponent<Toggle>();
        }

        static void SetLayer(GameObject go){
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = UILayer;
        }

        static Button MenuButton(Transform parent, string name, string label, float width, float height, int fontSize){
            var rt = UI(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colours = ColorBlock.defaultColorBlock;
            colours.normalColor = Ink;
            colours.highlightedColor = new Color(0.35f, 0f, 0f);
            colours.selectedColor = new Color(0.35f, 0f, 0f);
            colours.pressedColor = new Color(0.22f, 0f, 0f);
            colours.fadeDuration = 0.08f;
            button.colors = colours;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            if (fontSize > 0) Fill(rt, "Label", label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (height > 72f || fontSize > 0){
                var edge = Box(rt, "Gold Edge", Gold);
                edge.rectTransform.anchorMin = new Vector2(0f, 0f);
                edge.rectTransform.anchorMax = new Vector2(1f, 0f);
                edge.rectTransform.pivot = new Vector2(0.5f, 0f);
                edge.rectTransform.sizeDelta = new Vector2(-24f, 5f);
                edge.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            }
            return button;
        }

        static void BuildScorePanel(RectTransform root, PrototypeHUD hud, int i){
            bool left = i % 2 == 0;
            float y = -24f - (i / 2) * 150f;
            var panel = Box(root, $"Player {i + 1} Panel", Panel);
            Anchor(panel.rectTransform, new Vector2(left ? 0f : 1f, 1f), new Vector2(left ? 112f : -24f, y), new Vector2(380f, 112f));
            var title = Fill(panel.transform, "Title", $"Player {i + 1}: 0 paint", 26, FontStyle.Bold, TextAnchor.UpperLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.offsetMin = new Vector2(14f, -46f);
            title.rectTransform.offsetMax = new Vector2(-14f, -8f);
            var barBack = Box(panel.transform, "Bar", new Color(1f, 1f, 1f, 0.2f));
            Strip(barBack.rectTransform, -50f, 16f);
            var fill = Box(barBack.transform, "Fill", Color.white);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            var stage = Fill(panel.transform, "Stage", "Paint stage 1 of 4", 20, FontStyle.Normal, TextAnchor.UpperLeft);
            stage.rectTransform.anchorMin = new Vector2(0f, 1f);
            stage.rectTransform.offsetMin = new Vector2(14f, -104f);
            stage.rectTransform.offsetMax = new Vector2(-14f, -72f);
            var chargeBack = UI("Snap Charge", panel.transform);
            Strip(chargeBack, -120f, 8f);
            var charge = Box(chargeBack, "Fill", Color.white);
            charge.rectTransform.anchorMin = Vector2.zero;
            charge.rectTransform.anchorMax = new Vector2(0f, 1f);
            charge.rectTransform.offsetMin = Vector2.zero;
            charge.rectTransform.offsetMax = Vector2.zero;
            hud.scoreTitles[i] = title;
            hud.stageTexts[i] = stage;
            hud.paintFills[i] = fill.rectTransform;
            hud.paintFillImages[i] = fill;
            hud.snapCharges[i] = charge.rectTransform;
        }

        static void BuildTutorial(Transform top, TutorialGuide guide){
            var box = Box(top, "Tutorial Box", Navy);
            var rt = box.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f);
            rt.sizeDelta = new Vector2(900f, 60f);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 24, 14, 14);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var group = box.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var stripe = Box(box.transform, "Stripe", Gold);
            stripe.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            stripe.rectTransform.anchorMin = Vector2.zero;
            stripe.rectTransform.anchorMax = new Vector2(0f, 1f);
            stripe.rectTransform.pivot = new Vector2(0f, 0.5f);
            stripe.rectTransform.sizeDelta = new Vector2(6f, 0f);
            stripe.rectTransform.anchoredPosition = Vector2.zero;
            var label = MakeText(box.transform, "Text", "", 24, FontStyle.Normal, TextAnchor.MiddleCenter);
            Undo.RecordObject(guide, "Game UI");
            guide.group = group;
            guide.label = label;
        }

        public static Text WorldLabel(Transform parent, string name, string text, Vector3 localPosition, int fontSize){
            var old = parent.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Game UI");
            go.layer = UILayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.localPosition = localPosition;
            rt.sizeDelta = new Vector2(600f, 100f);
            Vector3 s = parent.lossyScale;
            rt.localScale = new Vector3(0.01f / Mathf.Abs(s.x), 0.01f / Mathf.Abs(s.y), 1f);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            var box = Box(rt, "Box", new Color(0f, 0f, 0f, 0.7f));
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return MakeText(box.transform, "Text", text, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        public static void SwapMenuLogo(){
            var full = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            var brushArt = AssetDatabase.LoadAssetAtPath<Sprite>(UIFolder + "logo_part_brush.png");
            var strokeArt = AssetDatabase.LoadAssetAtPath<Sprite>(UIFolder + "logo_part_stroke.png");
            var coatArt = AssetDatabase.LoadAssetAtPath<Sprite>(UIFolder + "logo_part_coat.png");
            if (full == null || brushArt == null || strokeArt == null || coatArt == null) return;
            foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                if (rt.name != "Logo") continue;
                var jiggle = rt.GetComponent<LogoJiggle>();
                var paint = rt.GetComponent<LogoPaint>();
                if (jiggle == null && paint == null) continue;
                if (jiggle != null) Undo.DestroyObjectImmediate(jiggle);
                var img = rt.GetComponent<Image>();
                if (img != null){
                    Undo.RecordObject(img, "Game UI");
                    img.sprite = full;
                    img.color = new Color(1f, 1f, 1f, 0f);
                }
                var le = rt.GetComponent<LayoutElement>();
                if (le != null){
                    Undo.RecordObject(le, "Game UI");
                    le.preferredWidth = 820f;
                    le.preferredHeight = 820f * full.rect.height / full.rect.width;
                }
                if (paint == null) paint = Undo.AddComponent<LogoPaint>(rt.gameObject);
                Undo.RecordObject(paint, "Game UI");
                paint.brushTip = 0.18f;
                var strokeImg = LogoLayer(rt, "Stroke", strokeArt, new Vector2(0.5f, 0.5f), 0);
                strokeImg.type = Image.Type.Filled;
                strokeImg.fillMethod = Image.FillMethod.Horizontal;
                strokeImg.fillOrigin = (int)Image.OriginHorizontal.Right;
                paint.stroke = strokeImg;
                paint.coat = LogoLayer(rt, "Coat", coatArt, new Vector2(0.54f, 0.27f), 1);
                paint.brush = LogoLayer(rt, "Brush", brushArt, new Vector2(0.13f, 0.74f), 2).rectTransform;
                SplashArea(rt, "Brush Splash", Vector2.zero, Vector2.one, paint);
                var bucket = rt.Find("Bucket Splash");
                if (bucket != null) Undo.DestroyObjectImmediate(bucket.gameObject);
                AddSideToys(rt.parent);
                RemovePrank(rt.parent);
            }
        }

        static void AddSideToys(Transform panel){
            if (panel == null) return;
            AddSideToy(panel, "Side Toy Left", -720f, 1, new Color(0.93f, 0.3f, 0.3f), 0f);
            AddSideToy(panel, "Side Toy Right", 720f, -1, new Color(0.25f, 0.5f, 0.95f), 1.3f);
        }

        static void AddSideToy(Transform panel, string name, float x, int facing, Color dot, float phase){
            var old = panel.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var ink = new Color(0.12f, 0.1f, 0.16f);
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var holder = UI(name, panel);
            Undo.RegisterCreatedObjectUndo(holder.gameObject, "Game UI");
            holder.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Anchor(holder, new Vector2(0.5f, 0.5f), new Vector2(x, -516f), new Vector2(260f, 280f));
            holder.pivot = new Vector2(0.5f, 0.08f);
            var hit = holder.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            ToyShape(holder, "Outline", Vector2.zero, new Vector2(212f, 232f), ink, null);
            ToyShape(holder, "Body", Vector2.zero, new Vector2(192f, 212f), Color.white, null);
            ToyShape(holder, "Paint Dot", new Vector2(0f, 136f), new Vector2(36f, 36f), dot, knob);
            var eyeA = ToyShape(holder, "Eye L", new Vector2(18f * facing, 36f), new Vector2(28f, 42f), ink, knob);
            var eyeB = ToyShape(holder, "Eye R", new Vector2(64f * facing, 36f), new Vector2(28f, 42f), ink, knob);
            holder.gameObject.AddComponent<ToyBlink>().eyes = new[]{ eyeA.rectTransform, eyeB.rectTransform };
            var jiggle = holder.gameObject.AddComponent<LogoJiggle>();
            jiggle.autoBoingEvery = 0f;
            jiggle.boingStrength = 0.2f;
            jiggle.phase = phase;
            var splash = holder.gameObject.AddComponent<PaintSplash>();
            splash.dropSprite = knob;
            splash.jiggle = jiggle;
            splash.drops = 10;
            splash.paintColours = new[]{
                new Color(1f, 0.3f, 0.55f), new Color(1f, 0.8f, 0.1f), new Color(0.15f, 0.8f, 0.75f),
                new Color(0.55f, 0.35f, 0.95f), new Color(1f, 0.5f, 0.15f), new Color(0.35f, 0.85f, 0.3f), new Color(0.25f, 0.55f, 1f)
            };
        }

        static readonly Color[] Rainbow = {
            new Color(1f, 0.3f, 0.55f), new Color(1f, 0.8f, 0.1f), new Color(0.15f, 0.8f, 0.75f),
            new Color(0.55f, 0.35f, 0.95f), new Color(1f, 0.5f, 0.15f), new Color(0.35f, 0.85f, 0.3f), new Color(0.25f, 0.55f, 1f)
        };

        static void RemovePrank(Transform panel){
            var old = panel.Find("Prank Button");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var canvas = panel.GetComponentInParent<Canvas>().rootCanvas.transform;
            var splat = canvas.Find("Big Splat");
            if (splat != null) Undo.DestroyObjectImmediate(splat.gameObject);
        }

        static Image ToyShape(Transform parent, string name, Vector2 position, Vector2 size, Color colour, Sprite sprite){
            var img = Box(parent, name, colour);
            img.sprite = sprite;
            Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            return img;
        }

        static void CalmJiggles(){
            foreach (var jiggle in Object.FindObjectsByType<LogoJiggle>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                Undo.RecordObject(jiggle, "Game UI");
                jiggle.autoBoingEvery = 0f;
                jiggle.wobbleAngle = 1.5f;
                jiggle.breathe = 0.01f;
            }
        }

        static Image LogoLayer(RectTransform logo, string name, Sprite art, Vector2 pivot, int order){
            var old = logo.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var rt = UI(name, logo);
            Undo.RegisterCreatedObjectUndo(rt.gameObject, "Game UI");
            Stretch(rt);
            rt.pivot = pivot;
            rt.SetSiblingIndex(order);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = art;
            img.raycastTarget = true;
            return img;
        }

        static void SplashArea(Transform logo, string name, Vector2 min, Vector2 max, LogoPaint paint){
            var rt = logo.Find(name) as RectTransform;
            if (rt == null) return;
            Undo.RecordObject(rt, "Game UI");
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();
            var splash = rt.GetComponent<PaintSplash>();
            if (splash == null) return;
            Undo.RecordObject(splash, "Game UI");
            splash.jiggle = null;
            splash.drops = 10;
            splash.logo = paint;
            splash.paintColours = new[]{
                new Color(1f, 0.3f, 0.55f), new Color(1f, 0.8f, 0.1f), new Color(0.15f, 0.8f, 0.75f),
                new Color(0.55f, 0.35f, 0.95f), new Color(1f, 0.5f, 0.15f), new Color(0.35f, 0.85f, 0.3f), new Color(0.25f, 0.55f, 1f)
            };
        }

        static RectTransform UI(string name, Transform parent){
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static Image Box(Transform parent, string name, Color colour){
            var img = UI(name, parent).gameObject.AddComponent<Image>();
            img.color = colour;
            img.raycastTarget = false;
            return img;
        }

        static Text MakeText(Transform parent, string name, string text, int size, FontStyle style, TextAnchor align){
            var t = UI(name, parent).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Text Fill(Transform parent, string name, string text, int size, FontStyle style, TextAnchor align){
            var t = MakeText(parent, name, text, size, style, align);
            Stretch(t.rectTransform);
            return t;
        }

        static Text CenterText(Transform parent, string name, string text, int size, Vector2 position, bool active){
            var t = MakeText(parent, name, text, size, FontStyle.Bold, TextAnchor.MiddleCenter);
            Anchor(t.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(1400f, size * 1.6f));
            t.gameObject.SetActive(active);
            return t;
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size){
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt){
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Strip(RectTransform rt, float top, float height){
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(14f, top - height);
            rt.offsetMax = new Vector2(-14f, top);
        }
    }
}
#endif
