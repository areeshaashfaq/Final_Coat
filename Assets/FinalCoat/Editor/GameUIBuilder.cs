#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FinalCoat.EditorTools{
    public static class GameUIBuilder{
        const string UIFolder = "Assets/FinalCoat/Art/UI/";
        const string LogoPath = UIFolder + "logo_stroke.png";
        const int UILayer = 5;
        static readonly Color Gold = new Color(0.9f, 0.69f, 0.24f);
        static Font font;
        static Button gear;
        static readonly Color Ink = new Color(0.27f, 0.07f, 0.12f);
        static readonly Color Cream = new Color(0.95f, 0.91f, 0.84f);
        static readonly Color Wine = new Color(0.6f, 0.2f, 0.28f);
        static readonly Color PlumPanel = new Color(0.27f, 0.07f, 0.12f, 0.96f);
        const string ThemeFolder = "Assets/FinalCoat/Art/UI/Theme/";
        const string KeyFolder = ThemeFolder + "Prompts/Keyboard/";
        const string PadFolder = ThemeFolder + "Prompts/Xbox/";
        static Sprite splatP1;
        static Sprite splatP2;
        static Sprite splatAccent;
        static Sprite splatKnot;
        static Sprite chevron;
        static Sprite gearIcon;
        static Sprite rounded;
        static PromptIcons icons;
        static bool tutorialScene;
        [MenuItem("Final Coat/Build Game UI")]
        static void BuildFromMenu(){
            Apply();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Final Coat: game UI built. Save the scene to keep it.");
        }

        public static void Apply(){
            RemoveMissingScripts();
            LoadArt();
            tutorialScene = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include) != null;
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
            canvasGo.AddComponent<GraphicRaycaster>();
            var top = canvasGo.transform;
            var gm = Object.FindFirstObjectByType<GameManager>();
            var hud = gm != null ? gm.GetComponent<PrototypeHUD>() : null;
            gear = null;
            if (hud != null){
                BuildHud(top, hud, gm);
                hud.controlsOnStart = SceneManager.GetActiveScene().name == "Prototype" ? 12f : 0f;
            }
            var menu = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
            if (menu != null){
                BuildMenuSettings(menu, hud);
                UpdateCredits(menu);
                SwapMenuFonts(menu);
            }
            if (hud != null){
                BuildPauseMenu(top, hud, gear);
            }
            EnsureEventSystem();
            EnsurePostFx();
            EnsureWallpaperFill();
            EnsureWindowLight();
            EnsureSceneAnimators();
            EnsureSceneFX();
            EnsureStrandSplash();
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
            foreach (var boss in Object.FindObjectsByType<RoombaBoss>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                Undo.RecordObject(boss, "Game UI");
                boss.stateLabel = WorldLabel(boss.transform, "State Label", "", new Vector3(0f, 1.6f, 0f), 26);
            }
            foreach (var gate in Object.FindObjectsByType<PuzzleGate>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                if (gate.platesRequired <= 1 && gate.latchSeconds <= 0f) continue;
                Undo.RecordObject(gate, "Game UI");
                gate.statusLabel = WorldLabel(gate.transform, "Gate Status", "", new Vector3(0f, 3.85f, 0f), 30, true);
            }
            foreach (var plate in Object.FindObjectsByType<PressurePlate>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                if (plate.gates == null || !plate.gates.Any(g => g != null && g.platesRequired > 1)) continue;
                Undo.RecordObject(plate, "Game UI");
                plate.hintLabel = WorldLabel(plate.transform, "Plate Hint", "", new Vector3(0f, 1.35f, 0f), 24, true);
            }
            foreach (var hint in Object.FindObjectsByType<HintLabel>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                Undo.RecordObject(hint, "Game UI");
                bool jump = hint.text.ToUpper().Contains("JUMP");
                hint.label = WorldLabel(hint.transform, "Hint Label", hint.text, Vector3.zero, jump ? 56 : 40, true);
                hint.pulse = jump;
                if (jump) AddJumpKeys(hint.label);
            }
            SwapMenuLogo();
            CalmJiggles();
        }

        static void LoadArt(){
            font = AssetDatabase.LoadAssetAtPath<Font>(ThemeFolder + "Fonts/Chewy-Regular.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            splatP1 = LoadSprite(ThemeFolder + "Splats/splat07.png", 512f);
            splatP2 = LoadSprite(ThemeFolder + "Splats/splat04.png", 512f);
            splatAccent = LoadSprite(ThemeFolder + "Splats/splat12.png", 512f);
            splatKnot = LoadSprite(ThemeFolder + "Splats/splat02.png", 512f);
            chevron = LoadSprite(ThemeFolder + "Icons/chevron_down.png", 256f);
            gearIcon = LoadSprite(ThemeFolder + "Icons/gear.png", 256f);
            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            icons = BuildPromptIcons();
        }

        static Sprite LoadSprite(string path, float ppu){
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled || Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f){
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static PromptIcons BuildPromptIcons(){
            const string folder = "Assets/FinalCoat/Resources";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/FinalCoat", "Resources");
            string path = folder + "/PromptIcons.asset";
            var set = AssetDatabase.LoadAssetAtPath<PromptIcons>(path);
            if (set == null){
                set = ScriptableObject.CreateInstance<PromptIcons>();
                AssetDatabase.CreateAsset(set, path);
            }
            var names = new List<string>();
            var sprites = new List<Sprite>();
            foreach (Key key in Enum.GetValues(typeof(Key))){
                string file = KeyFile(key);
                if (file == null || names.Contains(key.ToString())) continue;
                var sprite = LoadSprite(KeyFolder + "keyboard_" + file + ".png", 100f);
                if (sprite == null) continue;
                names.Add(key.ToString());
                sprites.Add(sprite);
            }
            set.keyNames = names.ToArray();
            set.keySprites = sprites.ToArray();
            set.padSprites = new[]{
                LoadSprite(PadFolder + "xbox_button_color_a.png", 100f), LoadSprite(PadFolder + "xbox_button_color_b.png", 100f),
                LoadSprite(PadFolder + "xbox_button_color_x.png", 100f), LoadSprite(PadFolder + "xbox_button_color_y.png", 100f),
                LoadSprite(PadFolder + "xbox_lb.png", 100f), LoadSprite(PadFolder + "xbox_rb.png", 100f),
                LoadSprite(PadFolder + "xbox_lt.png", 100f), LoadSprite(PadFolder + "xbox_rt.png", 100f)
            };
            set.stick = LoadSprite(PadFolder + "xbox_stick_l.png", 100f);
            set.start = LoadSprite(PadFolder + "xbox_button_start.png", 100f);
            set.escape = LoadSprite(KeyFolder + "keyboard_escape.png", 100f);
            set.f1 = LoadSprite(KeyFolder + "keyboard_f1.png", 100f);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            return set;
        }

        static string KeyFile(Key key){
            switch (key){
                case Key.None: return null;
                case Key.LeftArrow: return "arrow_left";
                case Key.RightArrow: return "arrow_right";
                case Key.UpArrow: return "arrow_up";
                case Key.DownArrow: return "arrow_down";
                case Key.LeftShift: case Key.RightShift: return "shift";
                case Key.LeftCtrl: case Key.RightCtrl: return "ctrl";
                case Key.LeftAlt: case Key.RightAlt: return "alt";
                case Key.LeftMeta: case Key.RightMeta: return "win";
                case Key.Space: return "space";
                case Key.Enter: return "enter";
                case Key.NumpadEnter: return "numpad_enter";
                case Key.NumpadPlus: return "numpad_plus";
                case Key.Tab: return "tab";
                case Key.Backspace: return "backspace";
                case Key.Escape: return "escape";
                case Key.CapsLock: return "capslock";
                case Key.Backquote: return "tilde";
                case Key.Quote: return "apostrophe";
                case Key.Semicolon: return "semicolon";
                case Key.Comma: return "comma";
                case Key.Period: return "period";
                case Key.Slash: return "slash_forward";
                case Key.Backslash: return "slash_back";
                case Key.LeftBracket: return "bracket_open";
                case Key.RightBracket: return "bracket_close";
                case Key.Minus: return "minus";
                case Key.Equals: return "equals";
                case Key.Delete: return "delete";
                case Key.Insert: return "insert";
                case Key.Home: return "home";
                case Key.End: return "end";
                case Key.PageUp: return "page_up";
                case Key.PageDown: return "page_down";
                case Key.PrintScreen: return "printscreen";
                case Key.NumLock: return "numlock";
            }
            string n = key.ToString();
            if (n.Length == 1) return n.ToLower();
            if (n.StartsWith("Digit") && n.Length == 6) return n.Substring(5);
            if (n.StartsWith("Numpad") && n.Length == 7 && char.IsDigit(n[6])) return n.Substring(6);
            if (n.Length <= 3 && n[0] == 'F' && int.TryParse(n.Substring(1), out _)) return n.ToLower();
            return null;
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
            hud.badges = new Image[count];
            for (int i = 0; i < count; i++) BuildScorePanel(root, hud, i);
            gear = MenuButton(root, "Settings Gear", "", 72f, 72f, 0);
            Anchor((RectTransform)gear.transform, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(72f, 72f));
            var cog = Box(gear.transform, "Cog", Gold);
            cog.sprite = gearIcon;
            cog.preserveAspect = true;
            Place(cog.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));
            Navigation none = gear.navigation;
            none.mode = Navigation.Mode.None;
            gear.navigation = none;
            hud.strandBanner = null;
            hud.strandText = null;
            BuildStrandBadge(root);
            var notice = Box(root, "Notice", PlumPanel);
            notice.sprite = rounded;
            notice.type = Image.Type.Sliced;
            Anchor(notice.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(860f, 60f));
            hud.noticeBox = notice.gameObject;
            hud.noticeText = Fill(notice.transform, "Text", "", 28, FontStyle.Normal, TextAnchor.MiddleCenter);
            hud.noticeText.color = Cream;
            Inset(hud.noticeText.rectTransform, 24f, 4f);
            notice.gameObject.SetActive(false);
            foreach (var gate in Object.FindObjectsByType<PuzzleGate>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                if (gate.platesRequired <= 1 && gate.latchSeconds <= 0f) continue;
                BuildGateTimerHud(root, gate);
                break;
            }
            foreach (var boss in Object.FindObjectsByType<RoombaBoss>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                BuildBossHud(root, boss);
                break;
            }
            var overlay = Box(root, "Overlay", new Color(0.12f, 0.03f, 0.06f, 0.65f));
            Stretch(overlay.rectTransform);
            hud.overlay = overlay.gameObject;
            hud.overlayTitle = Outlined(CenterText(overlay.transform, "Title", "", 110, new Vector2(0f, 60f), true), Ink, 4f);
            hud.overlayTitle.color = Gold;
            hud.overlayBody = Outlined(CenterText(overlay.transform, "Body", "", 36, new Vector2(0f, -50f), true), Ink, 2f);
            hud.overlayBody.color = Cream;
            hud.overlayBody.rectTransform.sizeDelta = new Vector2(1400f, 120f);
            overlay.gameObject.SetActive(false);
            hud.controlsBox = null;
            hud.controlsTag = null;
            root.gameObject.SetActive(false);
        }

        static void BuildScorePanel(RectTransform root, PrototypeHUD hud, int i){
            bool left = i % 2 == 0;
            float side = left ? 1f : -1f;
            float ax = left ? 0f : 1f;
            float y = -10f - (i / 2) * 110f;
            var panel = UI($"Player {i + 1} Panel", root);
            Anchor(panel, new Vector2(ax, 1f), new Vector2(left ? 120f : -30f, y), new Vector2(500f, 110f));
            var frame = Box(panel, "Frame", Ink);
            frame.sprite = rounded;
            frame.type = Image.Type.Sliced;
            Place(frame.rectTransform, new Vector2(ax, 1f), new Vector2(side * 290f, -44f), new Vector2(372f, 56f));
            var track = Box(frame.transform, "Track", new Color(0.17f, 0.05f, 0.09f));
            track.sprite = rounded;
            track.type = Image.Type.Sliced;
            Stretch(track.rectTransform);
            Inset(track.rectTransform, 6f, 6f);
            var fill = Box(track.transform, "Fill", GameSettings.GetColour(i));
            fill.sprite = rounded;
            fill.type = Image.Type.Sliced;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0.4f, 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            if (!left) track.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            foreach (var (pos, len) in new[]{ (0.22f, 18f), (0.58f, 26f), (0.92f, 14f) }){
                var drip = Box(fill.transform, "Drip", Color.white);
                drip.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                drip.rectTransform.anchorMin = drip.rectTransform.anchorMax = new Vector2(pos, 0f);
                drip.rectTransform.pivot = new Vector2(0.5f, 1f);
                drip.rectTransform.anchoredPosition = new Vector2(0f, 8f);
                drip.rectTransform.sizeDelta = new Vector2(12f, len);
                drip.gameObject.AddComponent<FillColourCopy>().source = fill;
            }
            var shine = Box(fill.transform, "Shine", new Color(1f, 1f, 1f, 0.16f));
            shine.rectTransform.anchorMin = new Vector2(0f, 1f);
            shine.rectTransform.anchorMax = new Vector2(1f, 1f);
            shine.rectTransform.pivot = new Vector2(0.5f, 1f);
            shine.rectTransform.offsetMin = new Vector2(10f, -10f);
            shine.rectTransform.offsetMax = new Vector2(-10f, -5f);
            var score = Outlined(MakeText(frame.transform, "Score", "0", 36, FontStyle.Normal, left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft), Ink, 2f);
            score.color = Cream;
            Stretch(score.rectTransform);
            Inset(score.rectTransform, 18f, 0f);
            var charge = Box(frame.transform, "Snap Charge", Gold);
            charge.rectTransform.anchorMin = new Vector2(0f, 0f);
            charge.rectTransform.anchorMax = new Vector2(0f, 0f);
            charge.rectTransform.pivot = new Vector2(0f, 0f);
            var chargeBack = UI("Snap Charge Back", frame.transform);
            chargeBack.anchorMin = new Vector2(0f, 0f);
            chargeBack.anchorMax = new Vector2(1f, 0f);
            chargeBack.pivot = new Vector2(0.5f, 0f);
            chargeBack.offsetMin = new Vector2(14f, -2f);
            chargeBack.offsetMax = new Vector2(-14f, 4f);
            charge.transform.SetParent(chargeBack, false);
            charge.rectTransform.anchorMin = Vector2.zero;
            charge.rectTransform.anchorMax = new Vector2(0f, 1f);
            charge.rectTransform.offsetMin = Vector2.zero;
            charge.rectTransform.offsetMax = Vector2.zero;
            var badge = Box(panel, "Badge", GameSettings.GetColour(i));
            badge.sprite = left ? splatP1 : splatP2;
            badge.preserveAspect = true;
            Place(badge.rectTransform, new Vector2(ax, 1f), new Vector2(side * 86f, -44f), new Vector2(118f, 118f));
            badge.rectTransform.localEulerAngles = new Vector3(0f, 0f, left ? -12f : 12f);
            var tag = Outlined(Fill(badge.transform, "P", "P" + (i + 1), 46, FontStyle.Normal, TextAnchor.MiddleCenter), Ink, 3f);
            tag.color = Cream;
            tag.rectTransform.localEulerAngles = new Vector3(0f, 0f, left ? 12f : -12f);
            var stage = Outlined(MakeText(panel, "Stage", "Stage 1/4", 24, FontStyle.Normal, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight), Ink, 2f);
            stage.color = Gold;
            Place(stage.rectTransform, new Vector2(ax, 1f), new Vector2(side * 290f, -92f), new Vector2(360f, 30f));
            hud.scoreTitles[i] = score;
            hud.stageTexts[i] = stage;
            hud.paintFills[i] = fill.rectTransform;
            hud.paintFillImages[i] = fill;
            hud.snapCharges[i] = charge.rectTransform;
            hud.badges[i] = badge;
        }

        static void BuildGateTimerHud(RectTransform root, PuzzleGate gate){
            var panel = Box(root, "Gate Timer HUD", PlumPanel);
            panel.sprite = rounded;
            panel.type = Image.Type.Sliced;
            Anchor(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(780f, 82f));
            var tracker = panel.gameObject.AddComponent<GateTimerHUD>();
            tracker.gate = gate;
            tracker.panel = panel.gameObject;
            int pipCount = Mathf.Max(2, gate.platesRequired);
            tracker.pips = new Image[pipCount];
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            for (int i = 0; i < pipCount; i++){
                var pip = Box(panel.transform, "Pip " + (i + 1), new Color(0.75f, 0.28f, 0.28f));
                pip.sprite = knob;
                Place(pip.rectTransform, new Vector2(0f, 0.5f), new Vector2(36f + i * 36f, 10f), new Vector2(24f, 24f));
                tracker.pips[i] = pip;
            }
            var label = Outlined(MakeText(panel.transform, "Label", "", 24, FontStyle.Normal, TextAnchor.MiddleLeft), Ink, 2f);
            label.color = Cream;
            Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(46f, 10f), new Vector2(640f, 34f));
            tracker.label = label;
            var track = Box(panel.transform, "Timer Track", new Color(0.14f, 0.04f, 0.07f));
            track.sprite = rounded;
            track.type = Image.Type.Sliced;
            Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(736f, 14f));
            var fill = Box(track.transform, "Timer Fill", new Color(0.35f, 0.88f, 0.45f));
            fill.sprite = rounded;
            fill.type = Image.Type.Sliced;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            tracker.timerFill = fill.rectTransform;
            tracker.timerFillImage = fill;
            panel.gameObject.SetActive(false);
        }

        static void BuildBossHud(RectTransform root, RoombaBoss boss){
            var panel = Box(root, "Boss HUD", PlumPanel);
            panel.sprite = rounded;
            panel.type = Image.Type.Sliced;
            Anchor(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(540f, 68f));
            var title = Outlined(MakeText(panel.transform, "Title", "ROOMBA BOSS", 28, FontStyle.Normal, TextAnchor.MiddleLeft), Ink, 2f);
            title.color = Gold;
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(118f, 12f), new Vector2(200f, 32f));
            var phase = Outlined(MakeText(panel.transform, "Phase", "CHASING", 22, FontStyle.Normal, TextAnchor.MiddleLeft), Ink, 2f);
            phase.color = Cream;
            Place(phase.rectTransform, new Vector2(0f, 0.5f), new Vector2(118f, -14f), new Vector2(200f, 26f));
            int count = Mathf.Max(1, boss.maxHealth);
            var pips = new Image[count];
            for (int i = 0; i < count; i++){
                var back = Box(panel.transform, "HP Back " + (i + 1), new Color(0.15f, 0.04f, 0.07f));
                back.sprite = rounded;
                back.type = Image.Type.Sliced;
                Place(back.rectTransform, new Vector2(1f, 0.5f), new Vector2(-240f + i * 96f, 0f), new Vector2(86f, 28f));
                var pip = Box(back.transform, "Fill", new Color(0.9f, 0.3f, 0.3f));
                pip.sprite = rounded;
                pip.type = Image.Type.Sliced;
                Stretch(pip.rectTransform);
                Inset(pip.rectTransform, 4f, 4f);
                pips[i] = pip;
            }
            Undo.RecordObject(boss, "Game UI");
            boss.bossHudRoot = panel.gameObject;
            boss.healthPips = pips;
            boss.phaseHudText = phase;
            panel.gameObject.SetActive(false);
        }

        static void BuildStrandBadge(RectTransform root){
            var holder = UI("Strand Badge", root);
            Anchor(holder, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(400f, 64f));
            holder.pivot = new Vector2(0.5f, 1f);
            var badge = holder.gameObject.AddComponent<StrandBadge>();
            var halves = new RectTransform[2];
            var gradients = new GradientEffect[2];
            for (int h = 0; h < 2; h++){
                var half = Box(holder, h == 0 ? "Left Half" : "Right Half", Color.white);
                half.sprite = rounded;
                half.type = Image.Type.Sliced;
                half.rectTransform.anchorMin = half.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                half.rectTransform.pivot = new Vector2(h == 0 ? 1f : 0f, 0.5f);
                half.rectTransform.anchoredPosition = new Vector2(h == 0 ? 6f : -6f, 0f);
                half.rectTransform.sizeDelta = new Vector2(206f, 56f);
                AddOutline(half.gameObject, Ink);
                var effect = half.gameObject.AddComponent<GradientEffect>();
                halves[h] = half.rectTransform;
                gradients[h] = effect;
            }
            var knot = Box(holder, "Knot", Color.white);
            knot.sprite = splatKnot;
            knot.preserveAspect = true;
            Place(knot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            var label = Outlined(Fill(holder, "Text", "JOINED!", 34, FontStyle.Normal, TextAnchor.MiddleCenter), Ink, 3f);
            label.color = Cream;
            badge.leftHalf = halves[0];
            badge.rightHalf = halves[1];
            badge.leftGradient = gradients[0];
            badge.rightGradient = gradients[1];
            badge.knot = knot.rectTransform;
            badge.knotImage = knot;
            badge.label = label;
        }

        static RectTransform HRow(Transform parent, string name, float height, float spacing){
            var row = UI(name, parent);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return row;
        }

        static Text Word(Transform parent, string text, float width){
            var t = MakeText(parent, text, text, 30, FontStyle.Normal, TextAnchor.MiddleLeft);
            t.color = Ink;
            Size(t.gameObject, width, 56f);
            return t;
        }

        static Image Icon(Transform parent, Sprite sprite, float size){
            var img = Box(parent, "Icon", Color.white);
            img.sprite = sprite;
            img.preserveAspect = true;
            img.enabled = sprite != null;
            Size(img.gameObject, size, size);
            return img;
        }

        static KeyPrompt Prompt(Transform parent, int player, GameKey key, bool pad, float size){
            var img = Icon(parent, null, size);
            img.name = (pad ? "Pad " : "Key ") + key;
            var fallback = MakeText(img.transform, "Label", "", 20, FontStyle.Normal, TextAnchor.MiddleCenter);
            fallback.color = Ink;
            Stretch(fallback.rectTransform);
            var prompt = img.gameObject.AddComponent<KeyPrompt>();
            prompt.player = player;
            prompt.key = key;
            prompt.pad = pad;
            prompt.icon = img;
            prompt.fallback = fallback;
            prompt.Refresh();
            return prompt;
        }

        static void Size(GameObject go, float width, float height){
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            le.minWidth = width;
        }

        static Image Splat(Transform parent, string name, Sprite sprite, Color colour){
            var img = Box(parent, name, colour);
            img.sprite = sprite;
            return img;
        }

        static Text Outlined(Text t, Color colour, float distance){
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = colour;
            o.effectDistance = new Vector2(distance, -distance);
            return t;
        }

        static void Inset(RectTransform rt, float x, float y){
            rt.offsetMin = new Vector2(x, y);
            rt.offsetMax = new Vector2(-x, -y);
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size){
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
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
            menu.controlsMenu = settings.controls;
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
            var card = Box(root, "Panel", Cream);
            card.sprite = rounded;
            card.type = Image.Type.Sliced;
            card.raycastTarget = true;
            Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 760f));
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(70, 70, 30, 36);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var splash = Splat(card.transform, "Splash", splatAccent, Wine);
            splash.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(splash.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(150f, 150f));
            splash.rectTransform.localEulerAngles = new Vector3(0f, 0f, -15f);
            Line(card.transform, "Title", "SETTINGS", 70, Ink, TextAnchor.MiddleCenter, 86f);
            Line(card.transform, "Sound", "SOUND", 36, Wine, TextAnchor.MiddleLeft, 48f);
            settings.masterSlider = SliderRow(card.transform, "Master volume");
            settings.musicSlider = SliderRow(card.transform, "Music");
            settings.sfxSlider = SliderRow(card.transform, "Sound effects");
            Line(card.transform, "Display", "DISPLAY", 36, Wine, TextAnchor.MiddleLeft, 48f);
            settings.fullscreenToggle = ToggleRow(card.transform, "Fullscreen");
            Line(card.transform, "Controls", "CONTROLS", 36, Wine, TextAnchor.MiddleLeft, 48f);
            settings.controlsButton = MenuButton(card.transform, "Controls Button", "CHANGE CONTROLS", 560f, 74f, 32);
            var close = MenuButton(card.transform, "Close Button", "BACK", 360f, 74f, 32);
            close.GetComponent<LayoutElement>().flexibleWidth = 0f;
            settings.closeButton = close;
            settings.panel = card.gameObject;
            card.gameObject.SetActive(false);
            settings.controls = BuildControlsPanel(root, inGame);
            return settings;
        }

        static PauseMenu BuildPauseMenu(Transform parent, PrototypeHUD hud, Button gear){
            var old = parent.Find("Settings");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var root = UI("Settings", parent);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Game UI");
            Stretch(root);
            var sound = root.gameObject.AddComponent<SettingsMenu>();
            sound.hud = hud;
            sound.pausesGame = true;
            var controls = BuildControlsPanel(root, true);
            var pause = root.gameObject.AddComponent<PauseMenu>();
            pause.controls = controls;
            pause.sound = sound;
            pause.openButton = gear;
            var card = Box(root, "Pause Panel", Cream);
            card.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            card.type = Image.Type.Sliced;
            card.raycastTarget = true;
            card.transform.SetSiblingIndex(0);
            Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 650f));
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(60, 60, 30, 40);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var splash = Splat(card.transform, "Splash", splatAccent, Wine);
            splash.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(splash.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(150f, 150f));
            splash.rectTransform.localEulerAngles = new Vector3(0f, 0f, -15f);
            Line(card.transform, "Title", "PAUSED", 76, Ink, TextAnchor.MiddleCenter, 100f);
            var columns = UI("Columns", card.transform);
            var h = columns.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 60f;
            h.childAlignment = TextAnchor.UpperCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = false;
            var left = Column(columns, "Buttons", 14f);
            pause.resumeButton = MenuButton(left, "Resume Button", "RESUME", 530f, 74f, 32);
            pause.restartButton = MenuButton(left, "Restart Button", "RESTART LEVEL", 530f, 74f, 32);
            pause.controlsButton = MenuButton(left, "Controls Button", "CONTROLS", 530f, 74f, 32);
            pause.menuButton = MenuButton(left, "Menu Button", "MAIN MENU", 530f, 74f, 32);
            pause.quitButton = MenuButton(left, "Quit Button", "QUIT GAME", 530f, 74f, 32);
            var right = Column(columns, "Options", 8f);
            Line(right, "Sound", "SOUND", 36, Wine, TextAnchor.MiddleLeft, 48f);
            sound.masterSlider = SliderRow(right, "Master volume", 260f, 250f, 28);
            sound.musicSlider = SliderRow(right, "Music", 260f, 250f, 28);
            sound.sfxSlider = SliderRow(right, "Sound effects", 260f, 250f, 28);
            Line(right, "Display", "DISPLAY", 36, Wine, TextAnchor.MiddleLeft, 48f);
            sound.fullscreenToggle = ToggleRow(right, "Fullscreen", 260f, 28);
            pause.panel = card.gameObject;
            card.gameObject.SetActive(false);
            return pause;
        }

        static RectTransform Column(Transform parent, string name, float spacing){
            var col = UI(name, parent);
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return col;
        }

        static ControlsMenu BuildControlsPanel(RectTransform root, bool inGame){
            var controls = root.gameObject.AddComponent<ControlsMenu>();
            controls.pausesGame = inGame;
            var card = Box(root, "Controls Panel", Cream);
            card.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            card.type = Image.Type.Sliced;
            card.raycastTarget = true;
            Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 960f));
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(60, 60, 26, 30);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            Line(card.transform, "Title", "CONTROLS", 66, Ink, TextAnchor.MiddleCenter, 80f);
            var header = HRow(card.transform, "Header", 46f, 16f);
            Head(header, "", 300f);
            Head(header, "P1 KEYBOARD", 250f);
            Head(header, "P1 CONTROLLER", 250f);
            Head(header, "P2 KEYBOARD", 250f);
            Head(header, "P2 CONTROLLER", 250f);
            var cells = new List<Button>();
            var prompts = new List<KeyPrompt>();
            foreach (var key in ToyInput.Actions){
                var row = HRow(card.transform, key.ToString(), 104f, 16f);
                var label = MakeText(row, "Action", ToyInput.ActionName(key).ToUpper(), 34, FontStyle.Normal, TextAnchor.MiddleLeft);
                label.color = Ink;
                Size(label.gameObject, 300f, 96f);
                for (int p = 0; p < 2; p++){
                    for (int d = 0; d < 2; d++){
                        bool pad = d == 1;
                        var cell = Cell(row, out var prompt, p, key, pad);
                        if (pad && (key == GameKey.Left || key == GameKey.Right)){
                            cell.interactable = false;
                            continue;
                        }
                        cells.Add(cell);
                        prompts.Add(prompt);
                    }
                }
            }
            var status = MakeText(card.transform, "Status", controls.idleText, 26, FontStyle.Normal, TextAnchor.MiddleCenter);
            status.color = Wine;
            status.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
            var buttons = HRow(card.transform, "Buttons", 80f, 30f);
            controls.resetButton = MenuButton(buttons, "Reset Button", "RESET", 300f, 74f, 32);
            controls.backButton = MenuButton(buttons, "Back Button", "BACK", 300f, 74f, 32);
            controls.cells = cells.ToArray();
            controls.prompts = prompts.ToArray();
            controls.status = status;
            controls.panel = card.gameObject;
            card.gameObject.SetActive(false);
            return controls;
        }

        static void Head(Transform row, string text, float width){
            var t = MakeText(row, text == "" ? "Blank" : text, text, 24, FontStyle.Normal, TextAnchor.MiddleCenter);
            t.color = Wine;
            Size(t.gameObject, width, 40f);
        }

        static Button Cell(Transform row, out KeyPrompt prompt, int player, GameKey key, bool pad){
            var rt = UI((pad ? "Pad P" : "Key P") + (player + 1), row);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colours = ColorBlock.defaultColorBlock;
            colours.normalColor = new Color(1f, 1f, 1f, 0.9f);
            colours.highlightedColor = Gold;
            colours.selectedColor = Gold;
            colours.pressedColor = new Color(1f, 0.6f, 0.2f);
            colours.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            colours.fadeDuration = 0.08f;
            button.colors = colours;
            Size(rt.gameObject, 250f, 96f);
            var icon = Box(rt, "Icon", Color.white);
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            var fallback = MakeText(rt, "Label", "", 26, FontStyle.Normal, TextAnchor.MiddleCenter);
            fallback.color = Ink;
            Stretch(fallback.rectTransform);
            prompt = rt.gameObject.AddComponent<KeyPrompt>();
            prompt.player = player;
            prompt.key = key;
            prompt.pad = pad;
            prompt.icon = icon;
            prompt.fallback = fallback;
            prompt.Refresh();
            return button;
        }

        static Text Line(Transform parent, string name, string text, int size, Color colour, TextAnchor align, float height){
            var t = MakeText(parent, name, text, size, FontStyle.Normal, align);
            t.color = colour;
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            return t;
        }

        static RectTransform Row(Transform parent, string label) => Row(parent, label, 420f, 30);
        static RectTransform Row(Transform parent, string label, float labelWidth, int fontSize){
            var row = UI(label + " Row", parent);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleLeft;
            h.spacing = 20f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
            var t = MakeText(row, "Label", label.ToUpper(), fontSize, FontStyle.Normal, TextAnchor.MiddleLeft);
            t.color = Ink;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = labelWidth;
            le.preferredHeight = 52f;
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

        static Slider SliderRow(Transform parent, string label) => SliderRow(parent, label, 420f, 420f, 30);
        static Slider SliderRow(Transform parent, string label, float labelWidth, float sliderWidth, int fontSize){
            var row = Row(parent, label, labelWidth, fontSize);
            var go = DefaultControls.CreateSlider(Skin());
            go.transform.SetParent(row, false);
            SetLayer(go);
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = sliderWidth;
            le.preferredHeight = 26f;
            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            foreach (var img in go.GetComponentsInChildren<Image>()){
                if (img.name == "Background") img.color = new Color(Ink.r, Ink.g, Ink.b, 0.2f);
                else if (img.name == "Fill") img.color = Wine;
                else if (img.name == "Handle") img.color = Ink;
            }
            return slider;
        }

        static Toggle ToggleRow(Transform parent, string label) => ToggleRow(parent, label, 420f, 30);
        static Toggle ToggleRow(Transform parent, string label, float labelWidth, int fontSize){
            var row = Row(parent, label, labelWidth, fontSize);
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
                    check.GetComponent<Image>().color = Wine;
                }
                var bgImage = bg.GetComponent<Image>();
                if (bgImage != null) AddOutline(bgImage.gameObject, Ink);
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
            colours.highlightedColor = Wine;
            colours.selectedColor = Wine;
            colours.pressedColor = new Color(0.18f, 0.04f, 0.08f);
            colours.fadeDuration = 0.08f;
            button.colors = colours;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            if (fontSize > 0) Fill(rt, "Label", label, fontSize, FontStyle.Normal, TextAnchor.MiddleCenter);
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

        static void BuildTutorial(Transform top, TutorialGuide guide){
            var holder = UI("Tutorial Box", top);
            holder.anchorMin = holder.anchorMax = new Vector2(0f, 0f);
            holder.pivot = new Vector2(0f, 0f);
            holder.anchoredPosition = new Vector2(46f, 40f);
            holder.sizeDelta = new Vector2(780f, 220f);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var back = Box(holder, "Sign", PlumPanel);
            back.sprite = rounded;
            back.type = Image.Type.Sliced;
            Stretch(back.rectTransform);
            var layout = holder.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(80, 40, 22, 24);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = holder.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var accent = Box(holder, "Accent", Wine);
            accent.sprite = splatAccent;
            accent.preserveAspect = true;
            accent.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(accent.rectTransform, new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(124f, 124f));
            var title = MakeText(holder, "Title", "", 46, FontStyle.Normal, TextAnchor.MiddleCenter);
            title.color = Gold;
            title.supportRichText = true;
            var body = MakeText(holder, "Body", "", 30, FontStyle.Normal, TextAnchor.MiddleCenter);
            body.color = Cream;
            body.supportRichText = true;
            var keyRow = HRow(holder, "Keys", 58f, 10f);
            var prompts = new List<KeyPrompt>();
            for (int p = 0; p < 2; p++){
                var who = MakeText(keyRow, "Who", "P" + (p + 1), 32, FontStyle.Normal, TextAnchor.MiddleCenter);
                who.color = Gold;
                Size(who.gameObject, 50f, 52f);
                var key = Prompt(keyRow, p, GameKey.Jump, false, 52f);
                key.keyColour = Cream;
                key.Refresh();
                prompts.Add(key);
                var orText = MakeText(keyRow, "Or", "or", 26, FontStyle.Normal, TextAnchor.MiddleCenter);
                orText.color = Cream;
                Size(orText.gameObject, 34f, 52f);
                prompts.Add(Prompt(keyRow, p, GameKey.Jump, true, 50f));
                if (p == 0) Size(UI("Gap", keyRow).gameObject, 40f, 10f);
            }
            Undo.RecordObject(guide, "Game UI");
            guide.group = group;
            guide.title = title;
            guide.label = body;
            guide.keyRow = keyRow.gameObject;
            guide.keyPrompts = prompts.ToArray();
            guide.onlyCritical = !tutorialScene;
            var oldPointer = GameObject.Find("Tutorial Pointer");
            if (oldPointer != null) Undo.DestroyObjectImmediate(oldPointer);
            guide.pointer = BuildPointer();
            AssignTargets();
        }

        static TutorialPointer BuildPointer(){
            var go = new GameObject("Tutorial Pointer");
            Undo.RegisterCreatedObjectUndo(go, "Game UI");
            go.transform.localScale = Vector3.one * 0.6f;
            var outline = new GameObject("Outline");
            outline.transform.SetParent(go.transform, false);
            outline.transform.localScale = Vector3.one * 1.3f;
            var outlineSr = outline.AddComponent<SpriteRenderer>();
            outlineSr.sprite = chevron;
            outlineSr.color = Ink;
            outlineSr.sortingOrder = 60;
            var front = new GameObject("Chevron");
            front.transform.SetParent(go.transform, false);
            var frontSr = front.AddComponent<SpriteRenderer>();
            frontSr.sprite = chevron;
            frontSr.color = Gold;
            frontSr.sortingOrder = 61;
            var pointer = go.AddComponent<TutorialPointer>();
            pointer.height = 1.3f;
            pointer.bob = 0.18f;
            return pointer;
        }

        static void AssignTargets(){
            var rules = new[]{
                ("jump with", "Jump Ledge"), ("brushes", "Large Blob"), ("gap", "Gap Shadow"), ("high ledge", "High Ledge (tug up)"),
                ("buckets", "Solo Paint Pot"), ("wind-up", "Wind-up Toy"), ("checkpoints", "Flag"), ("mouse trap", "Mouse Trap")
            };
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var sign in Object.FindObjectsByType<TutorialSign>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                Undo.RecordObject(sign, "Game UI");
                string text = (sign.text ?? "").ToLower();
                float x = sign.transform.position.x;
                sign.pointAt = null;
                sign.critical = text.Contains("clog it") || text.Contains("both plates") || text.Contains("rejoin") || text.Contains("split up") || text.Contains("high route");
                sign.showKeys = true;
                if (text.Contains("jump")) sign.action = GameKey.Jump;
                else if (text.Contains("hold on") || text.Contains("hold <b>s")) sign.action = GameKey.Hold;
                else if (text.Contains("tug") || text.Contains("snap") || text.Contains("strand button") || text.Contains("rejoin")) sign.action = GameKey.Tug;
                else sign.showKeys = false;
                if (tutorialScene){
                    foreach (var (word, target) in rules){
                        if (!text.Contains(word)) continue;
                        sign.pointAt = all.Where(t => t.name == target && t.position.x >= x - 3f).OrderBy(t => Mathf.Abs(t.position.x - x)).FirstOrDefault();
                        break;
                    }
                }
                else if (text.Contains("clog it")){
                    var block = Object.FindFirstObjectByType<ClogBlock>();
                    if (block != null) sign.pointAt = block.transform;
                }
                else if (text.Contains("both plates")){
                    var plate = Object.FindObjectsByType<PressurePlate>(FindObjectsSortMode.None).OrderBy(p => Mathf.Abs(p.transform.position.x - x)).FirstOrDefault();
                    if (plate != null) sign.pointAt = plate.transform;
                }
            }
        }

        static void AddJumpKeys(Text label){
            var box = label.transform.parent;
            var p1 = Prompt(box, 0, GameKey.Jump, false, 72f);
            p1.keyColour = Gold;
            p1.Refresh();
            p1.transform.SetSiblingIndex(0);
            var plus = MakeText(box, "Plus", "+", 56, FontStyle.Normal, TextAnchor.MiddleCenter);
            plus.color = Gold;
            plus.transform.SetSiblingIndex(1);
            var p2 = Prompt(box, 1, GameKey.Jump, false, 72f);
            p2.keyColour = Gold;
            p2.Refresh();
            p2.transform.SetSiblingIndex(2);
        }

        static void UpdateCredits(MainMenu menu){
            if (menu.creditsPanel == null) return;
            const string extra = "UI font: Chewy by Sideshow (Apache 2.0)\nSplats, key and controller icons: Kenney.nl (CC0)\nSettings gear: Cog by Lorc, game-icons.net (CC BY 3.0)";
            foreach (var t in menu.creditsPanel.GetComponentsInChildren<Text>(true)){
                if (t.name != "Assets") continue;
                Undo.RecordObject(t, "Game UI");
                var kept = t.text.Replace("\r", "").Split('\n').Where(l => l.Length > 0 && !l.StartsWith("Made with Unity") && !l.StartsWith("UI font") && !l.StartsWith("Paint splats") && !l.StartsWith("Splats") && !l.StartsWith("Key and controller") && !l.StartsWith("Settings gear"));
                t.text = string.Join("\n", kept) + "\n" + extra;
                t.fontSize = Mathf.Min(t.fontSize, 22);
                var le = t.GetComponent<LayoutElement>();
                if (le != null){
                    Undo.RecordObject(le, "Game UI");
                    le.preferredHeight = Mathf.Max(le.preferredHeight, 260f);
                }
            }
        }

        static void SwapMenuFonts(MainMenu menu){
            var panels = new[]{ menu.homePanel, menu.pickPanel, menu.creditsPanel };
            foreach (var panel in panels){
                if (panel == null) continue;
                foreach (var t in panel.GetComponentsInChildren<Text>(true)){
                    Undo.RecordObject(t, "Game UI");
                    t.font = font;
                    t.fontStyle = FontStyle.Normal;
                    if (IsNavy(t.color)) t.color = Ink;
                    MenuTextSize(menu, panel, t);
                }
                foreach (var b in panel.GetComponentsInChildren<Button>(true)){
                    Undo.RecordObject(b, "Game UI");
                    b.colors = PlumColours(b.colors);
                    var edge = b.transform.Find("Gold Edge");
                    if (edge != null && edge.TryGetComponent(out Image img)){
                        Undo.RecordObject(img, "Game UI");
                        img.color = Gold;
                    }
                }
                foreach (var img in panel.GetComponentsInChildren<Image>(true)){
                    if (!IsNavy(img.color)) continue;
                    Undo.RecordObject(img, "Game UI");
                    img.color = new Color(Ink.r, Ink.g, Ink.b, img.color.a);
                }
            }
        }

        static void MenuTextSize(MainMenu menu, GameObject panel, Text t){
            int size = 0;
            float height = 0f;
            if (panel == menu.homePanel){
                if (t.name == "Hint"){
                    Undo.RecordObject(t.gameObject, "Game UI");
                    t.gameObject.SetActive(false);
                    return;
                }
                if (t.name == "Tagline"){ size = 34; t.color = Wine; }
            }
            else if (panel == menu.pickPanel){
                if (t.name == "Hint"){ size = 30; height = 46f; t.color = Wine; }
                else if (t.name == "Title"){ size = 46; height = 56f; }
                else if (t.name == "Keys"){ size = 24; height = 34f; t.color = Wine; }
                else if (t.name == "Colour"){ size = 40; }
            }
            else if (panel == menu.creditsPanel){
                var panelRt = (RectTransform)panel.transform;
                Undo.RecordObject(panelRt, "Game UI");
                panelRt.sizeDelta = new Vector2(1600f, 980f);
                if (t.name == "Heading"){ size = 88; height = 110f; }
                else if (t.name == "Team"){
                    size = 50;
                    height = 220f;
                    t.text = string.Join("\n", t.text.Replace("\r", "").Split('\n').Where(l => l.Trim().Length > 0 && !l.StartsWith("CS 319")));
                }
                else if (t.name == "Assets"){ size = 34; height = 290f; t.color = Wine; }
                if (t.TryGetComponent(out LayoutElement wide) && (t.name == "Team" || t.name == "Assets")){
                    Undo.RecordObject(wide, "Game UI");
                    wide.preferredWidth = 1500f;
                }
            }
            if (size > 0) t.fontSize = size;
            if (height > 0f && t.TryGetComponent(out LayoutElement le)){
                Undo.RecordObject(le, "Game UI");
                le.preferredHeight = height;
            }
        }

        static bool IsNavy(Color c) => c.b > c.r + 0.08f && c.r < 0.2f && c.g < 0.2f;
        static ColorBlock PlumColours(ColorBlock colours){
            colours.normalColor = Ink;
            colours.highlightedColor = Wine;
            colours.selectedColor = Wine;
            colours.pressedColor = new Color(0.18f, 0.04f, 0.08f);
            colours.fadeDuration = 0.08f;
            return colours;
        }

        static void EnsureWindowLight(){
            if (SceneManager.GetActiveScene().name != "Level2") return;
            foreach (var fall in Object.FindObjectsByType<WindowFall>(FindObjectsSortMode.None)){
                Undo.RecordObject(fall, "Game UI");
                fall.fallDuration = 0.75f;
                fall.fadeDuration = 0.6f;
                fall.blackDuration = 0.2f;
            }
            var window = GameObject.Find("Window 1");
            if (window == null) return;
            var windowRenderer = window.GetComponent<SpriteRenderer>();
            Undo.RecordObject(window.transform, "Game UI");
            window.transform.position = new Vector3(98.5f, 5.9f, 0f);
            window.transform.localScale = new Vector3(7.5f, 6f, 1f);
            var ledge = GameObject.Find("Window Ledge");
            if (ledge != null){
                Undo.RecordObject(ledge.transform, "Game UI");
                ledge.transform.position = new Vector3(98.5f, 1.3f, 0f);
                ledge.transform.localScale = new Vector3(12f, 0.4f, 1f);
                foreach (var c in ledge.GetComponents<Collider2D>()){
                    Undo.RecordObject(c, "Game UI");
                    c.enabled = false;
                }
            }
            var plank = GameObject.Find("Window Ledge Plank");
            if (plank != null){
                Undo.RecordObject(plank.transform, "Game UI");
                plank.transform.position = new Vector3(98.5f, 1.25f, 0f);
                plank.transform.localScale = new Vector3(12f / 7.5f, 1.15f, 1f);
            }
            Bounds glass = windowRenderer != null ? windowRenderer.bounds : new Bounds(window.transform.position, new Vector3(10f, 8f, 0f));
            if (windowRenderer != null && windowRenderer.sprite != null){
                var sprite = windowRenderer.sprite;
                float ppu = sprite.pixelsPerUnit;
                Vector2 pivot = sprite.pivot;
                Vector3 lossy = window.transform.lossyScale;
                Vector2 minPx = new Vector2(55f, 55f) + new Vector2(8f, 8f);
                Vector2 maxPx = new Vector2(201f, 201f) - new Vector2(8f, 8f);
                Vector3 p = window.transform.position;
                Vector2 lo = new Vector2(p.x + (minPx.x - pivot.x) / ppu * lossy.x, p.y + (minPx.y - pivot.y) / ppu * lossy.y);
                Vector2 hi = new Vector2(p.x + (maxPx.x - pivot.x) / ppu * lossy.x, p.y + (maxPx.y - pivot.y) / ppu * lossy.y);
                glass = new Bounds((lo + hi) * 0.5f, hi - lo);
            }
            var old = GameObject.Find("Window Sunlight");
            if (old != null) Undo.DestroyObjectImmediate(old);
            var oldZone = GameObject.Find("Window Camera Zone");
            if (oldZone != null) Undo.DestroyObjectImmediate(oldZone);
            var sun = new GameObject("Window Sunlight");
            Undo.RegisterCreatedObjectUndo(sun, "Game UI");
            var warm = new Color(1f, 0.83f, 0.56f);
            MakeLight(sun.transform, "Global Light", Light2D.LightType.Global, 0, Color.white, 1f);
            const float sunAngle = 35f;
            var dir = new Vector2(-Mathf.Cos(sunAngle * Mathf.Deg2Rad), -Mathf.Sin(sunAngle * Mathf.Deg2Rad));
            var surface = new[]{ new Vector2(40f, 0f), new Vector2(86f, 0f), new Vector2(86f, -8f), new Vector2(160f, -8f) };
            var cone = MakeLight(sun.transform, "Room Scatter", Light2D.LightType.Point, 1, warm, 0.08f);
            cone.transform.position = new Vector3(glass.center.x - 2f, glass.center.y - 1f, 0f);
            cone.pointLightOuterRadius = 11f;
            cone.pointLightInnerRadius = 0f;
            cone.falloffIntensity = 0.85f;
            var glow = MakeLight(sun.transform, "Glass Glow", Light2D.LightType.Freeform, 1, new Color(1f, 0.96f, 0.86f), 0.3f);
            glow.SetShapePath(new[]{ new Vector3(glass.min.x, glass.min.y), new Vector3(glass.max.x, glass.min.y), new Vector3(glass.max.x, glass.max.y), new Vector3(glass.min.x, glass.max.y) });
            glow.shapeLightFalloffSize = 0.35f;
            var rays = new List<Light2D>();
            const float mullion = 0.2f;
            float midX = glass.center.x;
            float midY = glass.center.y;
            var panes = new[]{
                Rect.MinMaxRect(glass.min.x, midY + mullion, midX - mullion, glass.max.y),
                Rect.MinMaxRect(midX + mullion, midY + mullion, glass.max.x, glass.max.y),
                Rect.MinMaxRect(glass.min.x, glass.min.y, midX - mullion, midY - mullion),
                Rect.MinMaxRect(midX + mullion, glass.min.y, glass.max.x, midY - mullion)
            };
            for (int i = 0; i < panes.Length; i++){
                var shaft = MakeLight(sun.transform, "Sun Shaft " + (i + 1), Light2D.LightType.Freeform, 1, warm, 0.09f);
                shaft.SetShapePath(PaneShaft(panes[i], dir, surface, out var hitA, out int segA, out var hitB, out int segB));
                shaft.shapeLightFalloffSize = 0.18f;
                if (segA == 0){
                    float xEnd = segB == 0 ? hitB.x : surface[1].x;
                    var pool = MakeLight(sun.transform, "Sun Patch Top " + (i + 1), Light2D.LightType.Freeform, 1, warm, 0.2f);
                    pool.SetShapePath(new[]{ new Vector3(hitA.x, 0.08f), new Vector3(xEnd, 0.08f), new Vector3(xEnd, -0.45f), new Vector3(hitA.x, -0.45f) });
                    pool.shapeLightFalloffSize = 0.35f;
                }
                if (segB == 1 || (segA <= 1 && segB >= 2)){
                    float yTop = segA == 1 ? hitA.y : surface[1].y;
                    float yBottom = segB == 1 ? hitB.y : surface[2].y;
                    var side = MakeLight(sun.transform, "Sun Patch Side " + (i + 1), Light2D.LightType.Freeform, 1, warm, 0.13f);
                    side.SetShapePath(new[]{ new Vector3(surface[1].x - 0.45f, yTop), new Vector3(surface[1].x + 0.05f, yTop), new Vector3(surface[1].x + 0.05f, yBottom), new Vector3(surface[1].x - 0.45f, yBottom) });
                    side.shapeLightFalloffSize = 0.35f;
                }
            }
            var glint = Stripe(sun.transform, "Glint", glass.size.y, 0.9f);
            var glintThin = Stripe(sun.transform, "Glint Thin", glass.size.y, 0.35f);
            glint.transform.position = new Vector3(glass.min.x - 1f, glass.center.y, 0f);
            glintThin.transform.position = new Vector3(glass.min.x - 1f, glass.center.y, 0f);
            var shine = ShineClip(glass, rays, cone);
            var shineAnimator = sun.AddComponent<Animator>();
            shineAnimator.runtimeAnimatorController = ShineController(shine);
            var dust = new GameObject("Window Dust");
            dust.transform.SetParent(sun.transform, false);
            Vector2 mid = new Vector2(glass.min.x, glass.center.y) + dir * 6.5f;
            dust.transform.position = new Vector3(mid.x, mid.y, 0f);
            dust.transform.rotation = Quaternion.Euler(0f, 0f, sunAngle);
            var ps = dust.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.99f, 0.93f, 1f), new Color(1f, 0.92f, 0.7f, 0.7f));
            main.maxParticles = 240;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 18f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(13f, 5f, 0.1f);
            shape.randomDirectionAmount = 1f;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.22f;
            noise.frequency = 0.3f;
            noise.scrollSpeed = 0.12f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[]{ new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[]{ new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var r = dust.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/FinalCoat/Resources/ParticleSprite.mat");
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"));
            var twinkle = ps.sizeOverLifetime;
            twinkle.enabled = true;
            twinkle.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(0.55f, 0.7f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0.5f)));
            r.sortingOrder = 50;
            foreach (var follow in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)){
                Undo.RecordObject(follow, "Game UI");
                follow.useZone = true;
                follow.zoneMinX = 76f;
                follow.zoneMaxX = 115f;
                follow.zoneFade = 6f;
                follow.zoneOffset = new Vector2(4.5f, 1.8f);
                follow.zoneExtraSize = 1.6f;
            }
        }

        static AnimationClip ShineClip(Bounds glass, List<Light2D> rays, Light2D cone){
            const string path = "Assets/FinalCoat/Animations/WindowShine.anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip{ name = "WindowShine" };
            const float loop = 3.5f;
            float from = glass.min.x - 1f;
            float to = glass.max.x + 1f;
            void Sweep(string target, float delay, float peak){
                var x = new AnimationCurve(new Keyframe(0f, from), new Keyframe(delay, from), new Keyframe(delay + 1f, to), new Keyframe(loop, to));
                for (int i = 0; i < x.length; i++){
                    AnimationUtility.SetKeyLeftTangentMode(x, i, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(x, i, AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(target, typeof(Transform), "m_LocalPosition.x"), x);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(target, typeof(Transform), "m_LocalPosition.y"), AnimationCurve.Constant(0f, loop, glass.center.y));
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(target, typeof(Transform), "m_LocalPosition.z"), AnimationCurve.Constant(0f, loop, 0f));
                var glow = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(delay, 0f), new Keyframe(delay + 0.5f, peak), new Keyframe(delay + 1f, 0f), new Keyframe(loop, 0f));
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(target, typeof(Light2D), "m_Intensity"), glow);
            }
            Sweep("Glint", 0f, 0.8f);
            Sweep("Glint Thin", 0.18f, 0.55f);
            for (int i = 0; i < rays.Count; i++){
                float baseValue = rays[i].intensity;
                float phase = i * 0.7f;
                var curve = new AnimationCurve(new Keyframe(0f, baseValue), new Keyframe(0.9f + phase * 0.3f, baseValue * 1.25f), new Keyframe(2.2f + phase * 0.2f, baseValue * 0.65f), new Keyframe(loop, baseValue));
                for (int k = 0; k < curve.length; k++) curve.SmoothTangents(k, 0f);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(rays[i].name, typeof(Light2D), "m_Intensity"), curve);
            }
            var sunCurve = new AnimationCurve(new Keyframe(0f, cone.intensity), new Keyframe(1.75f, cone.intensity * 0.9f), new Keyframe(loop, cone.intensity));
            for (int k = 0; k < sunCurve.length; k++) sunCurve.SmoothTangents(k, 0f);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(cone.name, typeof(Light2D), "m_Intensity"), sunCurve);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static RuntimeAnimatorController ShineController(AnimationClip clip){
            const string path = "Assets/FinalCoat/Animations/WindowShine.controller";
            AssetDatabase.DeleteAsset(path);
            return UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
        }

        static void RemoveMissingScripts(){
            var oldZone = GameObject.Find("Window Camera Zone");
            if (oldZone != null) Undo.DestroyObjectImmediate(oldZone);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }

        const string ClipFolder = "Assets/FinalCoat/Animations/";
        const string ControllerFolder = "Assets/FinalCoat/Resources/Anim/";
        [MenuItem("Final Coat/Make Animations")]
        public static void MakeAnimations(){
            var toy = typeof(ToyController);
            var idle = AnimClip("ToyIdle", true, Curve(toy, "animStretch", 0f, 0f, 1f, 0.025f, 2f, 0f));
            var jump = AnimClip("ToyJump", false, Curve(toy, "animStretch", 0f, 0f, 0.08f, 0.28f, 0.22f, -0.05f, 0.35f, 0f));
            var land = AnimClip("ToyLand", false, Curve(toy, "animStretch", 0f, 0f, 0.06f, -0.3f, 0.2f, 0.1f, 0.3f, -0.03f, 0.4f, 0f));
            var hit = AnimClip("ToyHit", false, Curve(toy, "animStretch", 0f, 0f, 0.05f, -0.32f, 0.18f, 0.12f, 0.32f, -0.04f, 0.45f, 0f));
            var toyController = AnimController("Toy", idle);
            var sm = toyController.layers[0].stateMachine;
            var idleState = sm.defaultState;
            AddTriggered(toyController, sm, idleState, "Jump", jump);
            AddTriggered(toyController, sm, idleState, "Land", land);
            AddTriggered(toyController, sm, idleState, "Hit", hit);
            var blob = typeof(PaintBlob);
            var pop = AnimClip("PaintPop", false, Curve(blob, "animScale", 0f, 1f, 0.08f, 1.45f, 0.25f, 0f));
            var paint = AnimController("Paint", AnimClip("PaintWobble", true, Curve(blob, "animBob", 0f, 0f, 0.45f, 0.09f, 0.9f, 0f, 1.35f, -0.09f, 1.8f, 0f), Curve(blob, "animTilt", 0f, -6f, 0.9f, 6f, 1.8f, -6f), Curve(blob, "animScale", 0f, 1f, 1.8f, 1f)));
            AddTriggered(paint, paint.layers[0].stateMachine, null, "Pop", pop);
            var pot = AnimController("Pot", AnimClip("PotSlosh", true, Curve(blob, "animBob", 0f, 0f, 0.35f, 0.04f, 0.7f, 0f, 1.05f, 0.04f, 1.4f, 0f), Curve(blob, "animTilt", 0f, -9f, 0.35f, 4f, 0.7f, 9f, 1.05f, -4f, 1.4f, -9f), Curve(blob, "animScale", 0f, 1f, 0.7f, 1.04f, 1.4f, 1f)));
            AddTriggered(pot, pot.layers[0].stateMachine, null, "Pop", pop);
            var heli = typeof(HelicopterToy);
            AnimController("Rotor", AnimClip("RotorSpin", true, Line(heli, "animBlade", 1440f), Line(heli, "animTail", -900f)));
            AnimController("Key", AnimClip("KeySpin", true, Line(typeof(WindUpToy), "animKey", 360f)));
            AssetDatabase.DeleteAsset(ClipFolder + "ToyTumble.anim");
            AssetDatabase.SaveAssets();
        }

        static (EditorCurveBinding, AnimationCurve) Curve(Type type, string prop, params float[] keys){
            var curve = new AnimationCurve();
            for (int i = 0; i < keys.Length; i += 2) curve.AddKey(new Keyframe(keys[i], keys[i + 1]));
            for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
            return (EditorCurveBinding.FloatCurve("", type, prop), curve);
        }

        static (EditorCurveBinding, AnimationCurve) Line(Type type, string prop, float end){
            var curve = new AnimationCurve(new Keyframe(0f, 0f, end, end), new Keyframe(1f, end, end, end));
            return (EditorCurveBinding.FloatCurve("", type, prop), curve);
        }

        static AnimationClip AnimClip(string name, bool loop, params (EditorCurveBinding binding, AnimationCurve curve)[] curves){
            string path = ClipFolder + name + ".anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip{ name = name };
            foreach (var (binding, curve) in curves) AnimationUtility.SetEditorCurve(clip, binding, curve);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static UnityEditor.Animations.AnimatorController AnimController(string name, AnimationClip clip){
            string path = ControllerFolder + name + ".controller";
            AssetDatabase.DeleteAsset(path);
            var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = controller.layers[0].stateMachine;
            var state = sm.AddState(clip.name);
            state.motion = clip;
            sm.defaultState = state;
            return controller;
        }

        static void AddTriggered(UnityEditor.Animations.AnimatorController controller, UnityEditor.Animations.AnimatorStateMachine sm, UnityEditor.Animations.AnimatorState back, string trigger, AnimationClip clip){
            controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            var state = sm.AddState(trigger);
            state.motion = clip;
            var into = sm.AddAnyStateTransition(state);
            into.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, trigger);
            into.duration = 0f;
            into.hasExitTime = false;
            if (back == null) return;
            var exit = state.AddTransition(back);
            exit.hasExitTime = true;
            exit.exitTime = 1f;
            exit.duration = 0.05f;
        }

        static void EnsureSceneFX(){
            if (SceneManager.GetActiveScene().name == "Level3") return;
            var soft = AssetDatabase.LoadAssetAtPath<Material>("Assets/FinalCoat/Resources/ParticleSoft.mat");
            foreach (var blob in Object.FindObjectsByType<PaintBlob>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                foreach (var name in new[]{ "Sparkle", "Grab Splash" }){
                    var old = blob.transform.Find(name);
                    if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
                }
                Undo.RecordObject(blob, "Game UI");
                blob.sparkle = PaintBlob.BuildSparkle(blob.transform, soft);
                blob.grabSplash = PaintBlob.BuildGrabSplash(blob.transform, soft);
                Undo.RegisterCreatedObjectUndo(blob.sparkle.gameObject, "Game UI");
                Undo.RegisterCreatedObjectUndo(blob.grabSplash.gameObject, "Game UI");
            }
            foreach (var toy in Object.FindObjectsByType<ToyController>(FindObjectsInactive.Include, FindObjectsSortMode.None)){
                var old = toy.transform.Find("Drip Trail");
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
                Undo.RegisterCreatedObjectUndo(PaintBlob.BuildDrip(toy.transform, soft).gameObject, "Game UI");
            }
        }

        static void EnsureSceneAnimators(){
            if (SceneManager.GetActiveScene().name == "Level3") return;
            foreach (var toy in Object.FindObjectsByType<ToyController>(FindObjectsSortMode.None)) SceneAnimator(toy.gameObject, "Toy", false);
            foreach (var blob in Object.FindObjectsByType<PaintBlob>(FindObjectsInactive.Include, FindObjectsSortMode.None)) SceneAnimator(blob.gameObject, blob.kind == BlobKind.SoloPot ? "Pot" : "Paint", true);
            foreach (var heli in Object.FindObjectsByType<HelicopterToy>(FindObjectsSortMode.None)) SceneAnimator(heli.gameObject, "Rotor", true);
            foreach (var wind in Object.FindObjectsByType<WindUpToy>(FindObjectsSortMode.None)) SceneAnimator(wind.gameObject, "Key", true);
        }

        static void SceneAnimator(GameObject go, string controller, bool randomStart){
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/FinalCoat/Resources/Anim/" + controller + ".controller");
            if (ctrl == null) return;
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(go);
            Undo.RecordObject(anim, "Game UI");
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
        }

        static void EnsureStrandSplash(){
            if (SceneManager.GetActiveScene().name == "Level3") return;
            var strand = Object.FindFirstObjectByType<PaintStrand>();
            if (strand == null) return;
            var old = strand.transform.Find("Strand Splash");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var ps = PaintStrand.BuildSplash(strand.transform, AssetDatabase.LoadAssetAtPath<Material>("Assets/FinalCoat/Resources/ParticleSoft.mat"));
            Undo.RegisterCreatedObjectUndo(ps.gameObject, "Game UI");
            Undo.RecordObject(strand, "Game UI");
            strand.splash = ps;
        }

        static Vector3[] PaneShaft(Rect pane, Vector2 dir, Vector2[] surface, out Vector2 hitA, out int segA, out Vector2 hitB, out int segB){
            var tl = new Vector2(pane.xMin, pane.yMax);
            var bl = new Vector2(pane.xMin, pane.yMin);
            var br = new Vector2(pane.xMax, pane.yMin);
            hitA = RayHit(tl, dir, surface, out segA);
            hitB = RayHit(br, dir, surface, out segB);
            var points = new List<Vector3>{ tl, hitA };
            if (segA >= 0 && segB >= 0)
                for (int i = segA + 1; i <= segB; i++) points.Add(surface[i]);
            points.Add(hitB);
            points.Add(br);
            points.Add(bl);
            return points.ToArray();
        }

        static Vector2 RayHit(Vector2 origin, Vector2 dir, Vector2[] surface, out int segment){
            segment = -1;
            float best = float.MaxValue;
            for (int i = 0; i < surface.Length - 1; i++){
                Vector2 a = surface[i];
                Vector2 e = surface[i + 1] - a;
                float den = dir.x * e.y - dir.y * e.x;
                if (Mathf.Abs(den) < 1e-6f) continue;
                Vector2 ao = a - origin;
                float t = (ao.x * e.y - ao.y * e.x) / den;
                float u = (ao.x * dir.y - ao.y * dir.x) / den;
                if (t > 0f && u >= 0f && u <= 1f && t < best){
                    best = t;
                    segment = i;
                }
            }
            return segment >= 0 ? origin + dir * best : origin + dir * 20f;
        }

        static Light2D MakeLight(Transform parent, string name, Light2D.LightType type, int style, Color colour, float intensity){
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = type;
            light.blendStyleIndex = style;
            light.color = colour;
            light.intensity = intensity;
            AllLayers(light);
            return light;
        }

        static Light2D Stripe(Transform parent, string name, float height, float width){
            var light = MakeLight(parent, name, Light2D.LightType.Freeform, 1, Color.white, 0f);
            float slant = height * 0.35f;
            light.SetShapePath(new[]{ new Vector3(-width * 0.5f - slant, -height * 0.5f), new Vector3(width * 0.5f - slant, -height * 0.5f), new Vector3(width * 0.5f + slant, height * 0.5f), new Vector3(-width * 0.5f + slant, height * 0.5f) });
            light.shapeLightFalloffSize = 0.3f;
            return light;
        }

        static void AllLayers(Light2D light){
            var so = new SerializedObject(light);
            var prop = so.FindProperty("m_ApplyToSortingLayers");
            if (prop == null) return;
            var layers = SortingLayer.layers;
            prop.arraySize = layers.Length;
            for (int i = 0; i < layers.Length; i++) prop.GetArrayElementAtIndex(i).intValue = layers[i].id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureWallpaperFill(){
            var old = GameObject.Find("Wallpaper Extend");
            if (old != null) Undo.DestroyObjectImmediate(old);
            var arts = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(r => r.gameObject.name.StartsWith("Wallpaper Art") && r.sprite != null)
                .OrderBy(r => r.bounds.min.x).ToArray();
            if (arts.Length == 0) return;
            var root = new GameObject("Wallpaper Extend");
            Undo.RegisterCreatedObjectUndo(root, "Game UI");
            for (int i = 0; i < arts.Length; i++){
                var art = arts[i];
                float w = art.bounds.size.x;
                float h = art.bounds.size.y;
                for (int dy = 0; dy <= 2; dy++){
                    for (int dx = -2; dx <= 2; dx++){
                        if (dx == 0 && dy == 0) continue;
                        if (dx < 0 && i != 0) continue;
                        if (dx > 0 && i != arts.Length - 1) continue;
                        var go = new GameObject($"Wallpaper Extend {dx},{dy}");
                        go.transform.SetParent(root.transform, false);
                        go.transform.position = art.transform.position + new Vector3(dx * w, dy * h, 0f);
                        go.transform.rotation = art.transform.rotation;
                        go.transform.localScale = art.transform.lossyScale;
                        var r = go.AddComponent<SpriteRenderer>();
                        r.sprite = art.sprite;
                        r.color = art.color;
                        r.sharedMaterial = art.sharedMaterial;
                        r.sortingLayerID = art.sortingLayerID;
                        r.sortingOrder = art.sortingOrder - 1;
                        r.flipX = (Mathf.Abs(dx) % 2 == 1) != art.flipX;
                        r.flipY = (dy % 2 == 1) != art.flipY;
                    }
                }
            }
        }

        static void EnsurePostFx(){
            const string path = "Assets/FinalCoat/Art/FinalCoatPostFX.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null){
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.3f);
                vignette.smoothness.Override(0.45f);
                vignette.color.Override(new Color(0.12f, 0.02f, 0.05f));
                foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }
            var go = GameObject.Find("Post FX");
            if (go == null){
                go = new GameObject("Post FX");
                Undo.RegisterCreatedObjectUndo(go, "Game UI");
            }
            var volume = go.GetComponent<Volume>();
            if (volume == null) volume = Undo.AddComponent<Volume>(go);
            Undo.RecordObject(volume, "Game UI");
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
            var ramp = go.GetComponent<PostFxRamp>();
            if (ramp == null) ramp = Undo.AddComponent<PostFxRamp>(go);
            Undo.RecordObject(ramp, "Game UI");
            switch (SceneManager.GetActiveScene().name){
                case "Prototype": ramp.levelStart = 0f; ramp.levelEnd = 0.35f; break;
                case "Level2": ramp.levelStart = 0.35f; ramp.levelEnd = 0.7f; break;
                case "Level3": ramp.levelStart = 0.7f; ramp.levelEnd = 1f; break;
                default: ramp.levelStart = 0f; ramp.levelEnd = 0f; break;
            }
            bool level = Object.FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include) == null;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)){
                if (level){
                    Undo.RecordObject(cam, "Game UI");
                    cam.backgroundColor = new Color(0.17f, 0.05f, 0.08f);
                }
                var data = cam.GetUniversalAdditionalCameraData();
                if (data == null) continue;
                Undo.RecordObject(data, "Game UI");
                data.renderPostProcessing = true;
            }
        }

        static void AddOutline(GameObject go, Color colour){
            var o = go.GetComponent<Outline>();
            if (o == null) o = go.AddComponent<Outline>();
            o.effectColor = colour;
            o.effectDistance = new Vector2(2f, -2f);
        }

        public static Text WorldLabel(Transform parent, string name, string text, Vector3 localPosition, int fontSize) => WorldLabel(parent, name, text, localPosition, fontSize, false);
        public static Text WorldLabel(Transform parent, string name, string text, Vector3 localPosition, int fontSize, bool splat){
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var old = parent.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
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
            var box = Box(rt, "Box", splat ? PlumPanel : new Color(0f, 0f, 0f, 0.7f));
            if (splat){
                box.sprite = rounded;
                box.type = Image.Type.Sliced;
            }
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = splat ? new RectOffset(36, 36, 14, 14) : new RectOffset(12, 12, 4, 4);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var label = MakeText(box.transform, "Text", text, fontSize, splat ? FontStyle.Normal : FontStyle.Bold, TextAnchor.MiddleCenter);
            if (splat) label.color = Cream;
            return label;
        }

        public static void SwapMenuLogo(){
            var full = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            var brushArt = AssetDatabase.LoadAssetAtPath<Sprite>(UIFolder + "logo_part_brush.png");
            var strokeArt = AssetDatabase.LoadAssetAtPath<Sprite>(UIFolder + "logo_part_stroke.png");
            var coatArt = AssetDatabase.LoadAssetAtPath<Sprite>(UIFolder + "logo_part_coat.png");
            if (full == null || brushArt == null || strokeArt == null || coatArt == null) return;
            var logos = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t != null && t.name == "Logo").ToArray();
            foreach (var rt in logos){
                if (rt == null) continue;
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
            var t = MakeText(parent, name, text, size, FontStyle.Normal, TextAnchor.MiddleCenter);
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

