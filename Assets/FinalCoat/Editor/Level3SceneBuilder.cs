#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FinalCoat.EditorTools{
    public static class Level3SceneBuilder{
        const string SceneFolder = "Assets/FinalCoat/Scenes";
        const string ScenePath = SceneFolder + "/Level3.unity";
        const string FurnitureFolder = "Assets/FinalCoat/Art/Furniture";
        const string WallpaperPath = "Assets/FinalCoat/Art/Background/wallpaper.png";

        // ---- Tuning knobs ----
        const float SwingLength = 5.6f;
        const float SwingAngle = 0.35f;     // radians, about +/-1.9 units of sideways travel
        const float SwingPeriod = 3.4f;     // seconds
        const float SwingWidth = 2f;
        const float SwingRestTop = 1.8f;    // surface height of the swings at rest
        const float LowTop = -6f;           // surface height of the low route
        const float GateLatchSeconds = 8f;  // how long the gate stays open after both plates were pressed

        static readonly Color Background = new Color(0.95f, 0.91f, 0.84f);
        static readonly Color WallPaper = new Color(0.89f, 0.84f, 0.92f);
        static readonly Color Floor = new Color(0.62f, 0.45f, 0.32f);
        static readonly Color Basement = new Color(0.36f, 0.24f, 0.18f);
        static readonly Color Shelf = new Color(0.74f, 0.56f, 0.38f);
        static readonly Color Outline = new Color(0.2f, 0.18f, 0.22f);
        static readonly Color SmallBlob = new Color(0.2f, 0.75f, 0.85f);
        static readonly Color LargeBlob = new Color(0.98f, 0.78f, 0.15f);
        static readonly Color SoloPot = new Color(0.65f, 0.3f, 0.85f);
        static readonly Color GateColor = new Color(0.85f, 0.35f, 0.35f);
        static readonly Color BlockColor = new Color(0.6f, 0.35f, 0.85f);
        static readonly Color RoombaBody = new Color(0.28f, 0.28f, 0.32f);
        static readonly Color RoombaTop = new Color(0.45f, 0.45f, 0.52f);
        static Transform furniture;
        [MenuItem("Final Coat/Build Level 3 Scene")]
        public static void Build(){
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
                    "Rebuild level 3?",
                    "This replaces " + ScenePath + ". Anything changed by hand in that scene will be lost.",
                    "Rebuild", "Cancel"))
                return;
            if (!PrototypeSceneBuilder.Prepare()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = new GameObject("Level").transform;
            var props = new GameObject("Props").transform;
            var pickups = new GameObject("Paint").transform;
            var enemies = new GameObject("Enemies").transform;
            var players = new GameObject("Players").transform;
            var signs = new GameObject("Signs").transform;
            furniture = new GameObject("Furniture").transform;
            furniture.SetParent(level, false);
            BuildLevel(level);
            BuildArena(level, props, enemies);
            BuildEnemies(enemies);
            BuildPaint(pickups);
            BuildSigns(signs);
            var start = new GameObject("Start Point").transform;
            start.position = new Vector3(-6f, 1f, 0f);
            var p1 = PrototypeSceneBuilder.MakeToy(0, new Vector2(-6.6f, 1f), GameSettings.Colours[0], ControlScheme.WASD, players);
            var p2 = PrototypeSceneBuilder.MakeToy(1, new Vector2(-5.2f, 1f), GameSettings.Colours[1], ControlScheme.Arrows, players);
            var strandGo = new GameObject("Paint Strand");
            strandGo.AddComponent<LineRenderer>();
            var strand = strandGo.AddComponent<PaintStrand>();
            strand.toyA = p1;
            strand.toyB = p2;
            var managers = new GameObject("Game Manager");
            var gm = managers.AddComponent<GameManager>();
            gm.toys = new[] { p1, p2 };
            gm.strand = strand;
            gm.startPoint = start;
            var hud = managers.AddComponent<PrototypeHUD>();
            hud.completeTitle = "THE FINAL COAT!";
            managers.AddComponent<TutorialGuide>();
            managers.AddComponent<LevelAnalytics>();
            var fade = managers.AddComponent<ScreenFade>();
            fade.colour = Color.black;
            PrototypeSceneBuilder.MakeCamera();
            var follow = Object.FindFirstObjectByType<CameraFollow>();
            follow.minSize = 7f;
            follow.maxSize = 9f;
            follow.useLeftLimit = true;
            follow.leftLimit = -9f;
            follow.GetComponent<Camera>().orthographicSize = 7f;
            Level1.UsePaintbrushes();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = managers;
            Debug.Log("Final Coat: level 3 built at " + ScenePath + ". Press Play.");
        }

        // ------------------------------------------------------------------
        // Layout (y values are SURFACE heights):
        //   Warm-up  x -8..26   floor, ledges, wind-up toys
        //   Fork     x 26..56   HIGH route: swings over a hole (y 1.8)
        //                       LOW route: floor under the hole (y -6) with wind-up toys
        //   Gate     x 59.5     needs both plates (one per route) pressed at once
        //   Arena    x 60..92   the roomba boss, exit at the far right
        // ------------------------------------------------------------------
        static void BuildLevel(Transform level){
            AddWallpaper(level, new Vector2(43f, 1f), new Vector2(104f, 26f));
            // Warm-up
            var floorW = PrototypeSceneBuilder.Box("Floor Start", new Vector2(9f, -1f), new Vector2(34f, 2f), Floor, level);
            SkinTable(floorW);
            PrototypeSceneBuilder.Box("Left Wall", new Vector2(-8.5f, 6f), new Vector2(1f, 20f), Floor, level, 0, true).GetComponent<SpriteRenderer>().enabled = false;
            Ledge(level, "Ledge A", 10f, 2.2f, 4f);
            Ledge(level, "Ledge B", 15.5f, 4f, 3f);
            // Low route (below the hole) and its stairs back up
            PrototypeSceneBuilder.Box("Floor Low Route", new Vector2(40f, LowTop - 1f), new Vector2(32f, 2f), Basement, level, -1);
            Pillar(level, "Stair 1", 50.1f, 2.2f, -4.5f);
            Pillar(level, "Stair 2", 52.3f, 2.2f, -3f);
            Pillar(level, "Stair 3", 54.5f, 2.2f, -1.5f);
            Ledge(level, "Low Solo Ledge", 44f, -3.2f, 2f);
            // High route
            MakeSwing(level, "Swing 1", 30.5f, 0f);
            MakeSwing(level, "Swing 2", 36.5f, Mathf.PI);
            MakeSwing(level, "Swing 3", 42.5f, 0f);
            Ledge(level, "Sky Ledge", 39.5f, 4.4f, 2f);
            Ledge(level, "High Route End", 49f, 1.8f, 6f);
            // Merge floor and arena floor
            var floorM = PrototypeSceneBuilder.Box("Floor Arena", new Vector2(73.8f, -1f), new Vector2(36.4f, 2f), Floor, level);
            SkinTable(floorM);
            PrototypeSceneBuilder.Box("Right Wall", new Vector2(92.5f, 6f), new Vector2(1f, 20f), Floor, level);
            // The two-plate gate
            var gate = MakeGate(level, "Gate", new Vector2(59.5f, 3.25f), new Vector2(0.8f, 6.5f));
            gate.platesRequired = 2;
            gate.latchSeconds = GateLatchSeconds;
            gate.closedHint = "The gate needs TWO plates pressed at once, one on each route. Snap the strand and split up!";
            MakePlate(level, "Plate High (end of the swings)", new Vector2(50.5f, 1.8f), gate);
            MakePlate(level, "Plate Low (end of the low route)", new Vector2(47f, LowTop), gate);
            MakeCheckpoint(level, new Vector2(22f, 1f));
            MakeCheckpoint(level, new Vector2(57.2f, 1f));
            var kill = new GameObject("Kill Zone");
            kill.transform.SetParent(level, false);
            kill.transform.position = new Vector2(42f, -14f);
            var killCol = kill.AddComponent<BoxCollider2D>();
            killCol.isTrigger = true;
            killCol.size = new Vector2(150f, 2f);
            kill.AddComponent<KillZone>();
        }

        static void BuildArena(Transform level, Transform props, Transform enemies){
            Ledge(level, "Arena Ledge L", 67f, 2.6f, 4f);
            Ledge(level, "Arena Ledge R", 82f, 2.6f, 4f);
            MakeCheckpoint(level, new Vector2(61.5f, 1f));
            var exit = MakeExit(level, new Vector2(90.3f, 1.25f));
            var block = MakeClogBlock(props, new Vector2(73f, 0.65f));
            MakeRoomba(enemies, new Vector2(82f, 0.52f), block, exit);
        }

        static void BuildEnemies(Transform parent){
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (start floor)", new Vector2(4f, 0.6f), 2.5f, PrototypeSceneBuilder.bot1, PrototypeSceneBuilder.bot1Key, new Vector2(0.09f, 0.035f), 2f, new Vector2(0.55f, 1.17f), parent);
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (Ledge A)", new Vector2(10f, 2.8f), 1.2f, PrototypeSceneBuilder.bot2, PrototypeSceneBuilder.bot2Key, new Vector2(0.24f, 0.039f), 2.4f, new Vector2(0.75f, 1.14f), parent);
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (fork)", new Vector2(18f, 0.6f), 2f, PrototypeSceneBuilder.bot2, PrototypeSceneBuilder.bot2Key, new Vector2(0.24f, 0.039f), 2.4f, new Vector2(0.75f, 1.14f), parent);
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (low route 1)", new Vector2(31f, LowTop + 0.6f), 2.5f, PrototypeSceneBuilder.bot1, PrototypeSceneBuilder.bot1Key, new Vector2(0.09f, 0.035f), 2f, new Vector2(0.55f, 1.17f), parent);
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (low route 2)", new Vector2(38f, LowTop + 0.6f), 2.5f, PrototypeSceneBuilder.bot2, PrototypeSceneBuilder.bot2Key, new Vector2(0.24f, 0.039f), 2.4f, new Vector2(0.75f, 1.14f), parent);
            HelicopterBuilder.Make("Helicopter (swings)", new Vector2(36.5f, 6.6f), parent, 1f);
        }

        static void BuildPaint(Transform parent){
            // Warm-up
            Small(-4f, 0.6f, parent); Small(-2.5f, 0.6f, parent); Small(-1f, 0.6f, parent);
            Small(9f, 2.9f, parent); Small(11f, 2.9f, parent);
            Large(15.5f, 4.7f, parent);
            Small(13f, 0.6f, parent); Small(20f, 0.6f, parent); Small(23f, 0.6f, parent);
            // High route
            Small(30.5f, 2.5f, parent); Small(36.5f, 2.5f, parent); Small(42.5f, 2.5f, parent);
            PrototypeSceneBuilder.MakeBlob("Solo Paint Pot (high route)", new Vector2(39.5f, 5.15f), BlobKind.SoloPot, 75, SoloPot, 0.7f, parent);
            Small(47.5f, 2.5f, parent);
            Large(51f, 3.1f, parent);
            // Low route
            Small(27f, LowTop + 0.6f, parent); Small(35f, LowTop + 0.6f, parent); Small(43f, LowTop + 0.6f, parent);
            PrototypeSceneBuilder.MakeBlob("Solo Paint Pot (low route)", new Vector2(44f, -2.45f), BlobKind.SoloPot, 75, SoloPot, 0.7f, parent);
            Large(48.2f, LowTop + 1.2f, parent);
            // Merge and arena
            Small(57f, 0.6f, parent);
            Small(66f, 3.3f, parent); Small(68f, 3.3f, parent); Small(81f, 3.3f, parent); Small(83f, 3.3f, parent);
            Small(64f, 0.6f, parent); Small(78f, 0.6f, parent);
        }

        static void Small(float x, float y, Transform parent) =>
            PrototypeSceneBuilder.MakeBlob("Blob", new Vector2(x, y), BlobKind.Small, 10, SmallBlob, 0.45f, parent);
        static void Large(float x, float y, Transform parent) =>
            PrototypeSceneBuilder.MakeBlob("Large Blob", new Vector2(x, y), BlobKind.Large, 50, LargeBlob, 0.75f, parent);
        static void BuildSigns(Transform parent){
            Sign(parent, -5f, "<b>Last level!</b> Grab paint, dodge the toys and get past the <b>Roomba</b>.\nThe most painted toy gets the <b>FINAL COAT</b>.");
            Sign(parent, 23f, "The floor ends here. <b>High route:</b> swinging platforms (and a helicopter).\n<b>Low route:</b> drop down and sneak past the wind-up toys.");
            Sign(parent, 27f, "Want both routes? Hold the strand button to <b>SNAP</b> it and split up.\nSolo paint pots wait on each route.");
            Sign(parent, 44f, "The gate ahead needs <b>BOTH plates</b> pressed at once, one on each route.\nIt stays open for a few seconds, so <b>rush through</b>, then rejoin.");
            Sign(parent, 56f, "Tap the strand button next to your partner to <b>rejoin</b>. The exit only opens for joined toys.");
            Sign(parent, 61f, "A giant <b>ROOMBA</b>! When it starts sucking, hold <b>S</b> / <b>Down</b> to hold on.\nGet the <b>purple block</b> into its mouth <b>while it sucks</b> to clog it. Clog it 3 times!");
        }

        static void Sign(Transform parent, float x, string text){
            var go = new GameObject("Sign");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector2(x, 5f);
            go.AddComponent<TutorialSign>().text = text;
        }

        // ---------------- Building blocks ----------------
        static GameObject Ledge(Transform level, string name, float centerX, float topY, float width){
            var box = PrototypeSceneBuilder.Box(name, new Vector2(centerX, topY - 0.2f), new Vector2(width, 0.4f), Shelf, level);
            var art = Art("seesaw_plank_cream");
            if (art == null) return box;
            var sr = Place(name + " Plank", art, Vector2.zero, 0);
            sr.drawMode = SpriteDrawMode.Tiled;
            float thick = sr.sprite.bounds.size.y;
            sr.size = new Vector2(width, thick);
            sr.transform.position = new Vector3(centerX, topY - thick * 0.5f, 0f);
            box.GetComponent<SpriteRenderer>().enabled = false;
            return box;
        }

        // A solid block from the low floor up to topY (used for the stairs).
        static void Pillar(Transform level, string name, float centerX, float width, float topY){
            float height = topY - LowTop;
            PrototypeSceneBuilder.Box(name, new Vector2(centerX, LowTop + height * 0.5f), new Vector2(width, height), Floor, level, 0);
        }

        static void SkinTable(GameObject box){
            var top = Art("tabletop");
            var leg = Art("table_leg");
            if (top == null || leg == null) return;
            Vector2 center = box.transform.position;
            Vector2 size = box.transform.localScale;
            var sr = Place(box.name + " Tabletop", top, center, 0);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            float legWidth = leg.bounds.size.x;
            float legHeight = leg.bounds.size.y;
            float inset = Mathf.Min(1f, size.x * 0.1f);
            Place(box.name + " Leg L", leg, new Vector2(center.x - size.x * 0.5f + inset + legWidth * 0.5f, center.y - size.y * 0.5f - legHeight * 0.5f), -1);
            Place(box.name + " Leg R", leg, new Vector2(center.x + size.x * 0.5f - inset - legWidth * 0.5f, center.y - size.y * 0.5f - legHeight * 0.5f), -1);
            box.GetComponent<SpriteRenderer>().enabled = false;
        }

        static void AddWallpaper(Transform level, Vector2 center, Vector2 size){
            var box = PrototypeSceneBuilder.Box("Wallpaper", center, size, WallPaper, level, -20, false);
            var art = AssetDatabase.LoadAssetAtPath<Sprite>(WallpaperPath);
            if (art == null) return;
            float scale = size.y / art.bounds.size.y;
            float width = art.bounds.size.x * scale;
            int tiles = Mathf.CeilToInt(size.x / width);
            float left = center.x - size.x * 0.5f;
            for (int i = 0; i < tiles; i++){
                var sr = Place("Wallpaper Art " + (i + 1), art, new Vector2(left + width * (i + 0.5f), center.y), -20);
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                sr.flipX = i % 2 == 1;
            }
            box.GetComponent<SpriteRenderer>().enabled = false;
        }

        static void MakeSwing(Transform level, string name, float anchorX, float phase){
            var anchor = new Vector2(anchorX, SwingRestTop + SwingLength);
            var rope = PrototypeSceneBuilder.Box(name + " Rope", anchor, new Vector2(0.08f, SwingLength), Outline, level, 1, false);
            PrototypeSceneBuilder.Shape(name + " Hook", PrototypeSceneBuilder.circle, level, anchor, new Vector2(0.35f, 0.35f), Outline, 3);
            var plat = PrototypeSceneBuilder.Box(name, new Vector2(anchorX, SwingRestTop - 0.2f), new Vector2(SwingWidth, 0.4f), Shelf, level, 2);
            var rb = plat.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var swing = plat.AddComponent<SwingingPlatform>();
            swing.anchor = anchor;
            swing.ropeLength = SwingLength;
            swing.maxAngle = SwingAngle;
            swing.period = SwingPeriod;
            swing.phase = phase;
            swing.rope = rope.transform;
            var plank = Art("seesaw_plank_cream");
            if (plank == null) return;
            var art = new GameObject(name + " Art");
            art.transform.SetParent(plat.transform, false);
            Vector3 s = plat.transform.lossyScale;
            art.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = plank;
            sr.drawMode = SpriteDrawMode.Tiled;
            float thick = sr.sprite.bounds.size.y;
            sr.size = new Vector2(s.x, thick);
            sr.sortingOrder = 2;
            float drop = (s.y - thick) * 0.5f;
            art.transform.localPosition = new Vector3(0f, drop / s.y, 0f);
            plat.GetComponent<SpriteRenderer>().enabled = false;
        }

        static PuzzleGate MakeGate(Transform level, string name, Vector2 center, Vector2 size){
            var go = PrototypeSceneBuilder.Box(name, center, size, GateColor, level, 3);
            var gate = go.AddComponent<PuzzleGate>();
            gate.sprite = go.GetComponent<SpriteRenderer>();
            gate.solid = go.GetComponent<BoxCollider2D>();
            return gate;
        }

        static void MakePlate(Transform level, string name, Vector2 floorPoint, params PuzzleGate[] gates){
            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.position = floorPoint;
            PrototypeSceneBuilder.Shape("Slab", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, 0.06f), new Vector2(1.7f, 0.12f), Outline, 1);
            var button = PrototypeSceneBuilder.Shape("Button", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, 0.17f), new Vector2(1.2f, 0.1f), new Color(0.9f, 0.75f, 0.3f), 2);
            var plate = go.AddComponent<PressurePlate>();
            plate.gates = gates;
            plate.button = button.transform;
            plate.buttonRenderer = button;
        }

        static void MakeCheckpoint(Transform level, Vector2 position){
            var checkpoint = new GameObject("Checkpoint");
            checkpoint.transform.SetParent(level, false);
            checkpoint.transform.position = position;
            var trigger = checkpoint.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1f, 2f);
            PrototypeSceneBuilder.Shape("Pole", PrototypeSceneBuilder.square, checkpoint.transform, Vector2.zero, new Vector2(0.1f, 2f), Outline, 2);
            var flag = PrototypeSceneBuilder.Shape("Flag", PrototypeSceneBuilder.square, checkpoint.transform, new Vector2(0.35f, 0.7f), new Vector2(0.6f, 0.4f), Color.gray, 3);
            checkpoint.AddComponent<Checkpoint>().flag = flag;
        }

        static GameObject MakeExit(Transform level, Vector2 position){
            var exit = new GameObject("Exit (opens when the roomba is beaten)");
            exit.transform.SetParent(level, false);
            exit.transform.position = position;
            var trigger = exit.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.6f, 2.5f);
            PrototypeSceneBuilder.Shape("Frame", PrototypeSceneBuilder.square, exit.transform, Vector2.zero, new Vector2(1.7f, 2.6f), Outline, 1);
            var door = PrototypeSceneBuilder.Shape("Door", PrototypeSceneBuilder.square, exit.transform, Vector2.zero, new Vector2(1.4f, 2.3f), Color.gray, 2);
            exit.AddComponent<LevelExit>().door = door;
            return exit;
        }

        static ClogBlock MakeClogBlock(Transform parent, Vector2 position){
            var go = PrototypeSceneBuilder.Box("Clog Block", position, new Vector2(1.3f, 1.3f), BlockColor, parent, 4);
            PrototypeSceneBuilder.Shape("Stripe", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, 0.3f), new Vector2(1.1f, 0.18f), new Color(0.78f, 0.62f, 0.95f), 5);
            PrototypeSceneBuilder.Shape("Stripe", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, -0.3f), new Vector2(1.1f, 0.18f), new Color(0.78f, 0.62f, 0.95f), 5);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.mass = 2.5f;
            rb.gravityScale = 2.5f;
            go.AddComponent<Respawnable>();
            var block = go.AddComponent<ClogBlock>();
            var label = new GameObject("Hint");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0f, 1f, 0f);
            var hint = label.AddComponent<HintLabel>();
            hint.text = "CLOG BLOCK";
            hint.fontSize = 13;
            return block;
        }

        static RoombaBoss MakeRoomba(Transform parent, Vector2 position, ClogBlock block, GameObject exit){
            var go = new GameObject("Roomba Boss");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.mass = 40f;
            rb.gravityScale = 2.5f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3.2f, 1f);
            var sq = PrototypeSceneBuilder.square;
            var circle = PrototypeSceneBuilder.circle;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            // The mouth is on the +x side; the script flips the visual to face the right way.
            PrototypeSceneBuilder.Shape("Shell Outline", sq, visual, Vector2.zero, new Vector2(3.3f, 1.1f), Outline, 8);
            PrototypeSceneBuilder.Shape("Shell", sq, visual, Vector2.zero, new Vector2(3.2f, 1f), RoombaBody, 9);
            PrototypeSceneBuilder.Shape("Top Plate", circle, visual, new Vector2(-0.1f, 0.12f), new Vector2(2.4f, 0.75f), RoombaTop, 10);
            PrototypeSceneBuilder.Shape("Button", circle, visual, new Vector2(-0.5f, 0.2f), new Vector2(0.5f, 0.5f), new Color(0.7f, 0.7f, 0.76f), 11);
            var lamp = PrototypeSceneBuilder.Shape("Lamp", circle, visual, new Vector2(0.4f, 0.28f), new Vector2(0.3f, 0.3f), Color.gray, 12);
            PrototypeSceneBuilder.Shape("Mouth", sq, visual, new Vector2(1.5f, -0.15f), new Vector2(0.35f, 0.55f), new Color(0.08f, 0.07f, 0.09f), 12);
            PrototypeSceneBuilder.Shape("Bumper", sq, visual, new Vector2(1.62f, 0.25f), new Vector2(0.14f, 0.45f), Outline, 11);
            PrototypeSceneBuilder.Shape("Wheel L", circle, visual, new Vector2(-1f, -0.5f), new Vector2(0.45f, 0.45f), Outline, 10);
            PrototypeSceneBuilder.Shape("Wheel R", circle, visual, new Vector2(1f, -0.5f), new Vector2(0.45f, 0.45f), Outline, 10);
            var streaks = new SpriteRenderer[8];
            for (int i = 0; i < streaks.Length; i++){
                var s = new GameObject("Suction Streak " + (i + 1));
                s.transform.SetParent(go.transform, false);
                var sr = s.AddComponent<SpriteRenderer>();
                sr.sprite = sq;
                sr.color = new Color(0.8f, 0.95f, 1f, 0f);
                sr.sortingOrder = 13;
                streaks[i] = sr;
            }
            var boss = go.AddComponent<RoombaBoss>();
            boss.visual = visual;
            boss.lamp = lamp;
            boss.streaks = streaks;
            boss.block = block;
            boss.exitToReveal = exit;
            return boss;
        }

        static SpriteRenderer Place(string name, Sprite sprite, Vector2 position, int order){
            var go = new GameObject(name);
            go.transform.SetParent(furniture, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FurnitureFolder}/{name}.png");
        static void AddToBuildSettings(string path){
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

#endif
