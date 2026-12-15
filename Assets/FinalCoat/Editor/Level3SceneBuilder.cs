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
        const string WindowPath = "Assets/FinalCoat/Art/Background/window.png";
        const string CratePath = "Assets/FinalCoat/Art/Props/crate.png";

        // ---- Tuning knobs ----
        const float SwingLength = 5.6f;
        const float SwingAngle = 0.35f;     // radians, about +/-1.9 units of sideways travel
        const float SwingPeriod = 3.4f;     // seconds
        const float SwingWidth = 2f;
        const float SwingRestTop = 4.1f;    // raised upper platforms with matching rope anchors
        const float HighRouteTop = SwingRestTop;
        const float LowTop = -4.2f;         // surface height of the foreground low route
        const float GateLatchSeconds = 8f;  // how long the gate stays open after both plates were pressed

        static readonly Color WallPaper = new Color(0.89f, 0.84f, 0.92f);
        static readonly Color Floor = new Color(0.62f, 0.45f, 0.32f);
        static readonly Color Basement = new Color(0.36f, 0.24f, 0.18f);
        static readonly Color Shelf = new Color(0.74f, 0.56f, 0.38f);
        static readonly Color BgTint = new Color(0.64f, 0.61f, 0.75f);
        static readonly Color FgTint = new Color(0.96f, 0.90f, 0.84f);
        static readonly Color Outline = new Color(0.2f, 0.18f, 0.22f);
        static readonly Color SmallBlob = new Color(0.2f, 0.75f, 0.85f);
        static readonly Color LargeBlob = new Color(0.98f, 0.78f, 0.15f);
        static readonly Color SoloPot = new Color(0.65f, 0.3f, 0.85f);
        static readonly Color GateColor = new Color(0.85f, 0.35f, 0.35f);
        static readonly Color BlockColor = new Color(0.72f, 0.44f, 0.96f);
        static readonly Color RoombaBody = new Color(0.24f, 0.24f, 0.29f);
        static readonly Color RoombaTop = new Color(0.42f, 0.43f, 0.5f);
        static Transform furniture;

        [MenuItem("Final Coat/Build Level 3 Scene")]
        public static void Build(){
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!Application.isBatchMode && File.Exists(ScenePath) && !EditorUtility.DisplayDialog(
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
            hud.completeTitle = "Final Coat";
            managers.AddComponent<TutorialGuide>();
            managers.AddComponent<LevelAnalytics>();
            var fade = managers.AddComponent<ScreenFade>();
            fade.colour = Color.black;
            PrototypeSceneBuilder.MakeCamera();
            var follow = Object.FindFirstObjectByType<CameraFollow>();
            follow.minSize = 7.5f;
            follow.maxSize = 10f;
            follow.useLeftLimit = true;
            follow.leftLimit = -9f;
            follow.GetComponent<Camera>().orthographicSize = 7.5f;
            Level1.UsePaintbrushes();
            GameUIBuilder.Apply();
            ApplyLabelSorting(level);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = managers;
            Debug.Log("Final Coat: level 3 built at " + ScenePath + ". Press Play.");
        }

        // ------------------------------------------------------------------
        // Layout (y values are SURFACE heights):
        //   Warm-up  x -8..26   floor, ledges, wind-up toys, toy room backdrop
        //   Fork     x 23..56   BACKGROUND route: two raised jump platforms
        //                       FOREGROUND route: straight lower floor entered through a hole
        //                       Per-player one-way barriers & RouteColliders keep paths separate
        //   Gate     x 59.5     needs BOTH plates pressed at once -> 8s timer begins
        //   Arena    x 60..92   refined roomba boss (pushes block!), exit locked until defeated
        // ------------------------------------------------------------------
        static void BuildLevel(Transform level){
            AddWallpaper(level, new Vector2(43f, 1f), new Vector2(106f, 28f));
            AddRoomDecor(level);

            // Warm-up
            // End the starting tabletop before the split. The open section from x=23
            // to the high entry ledge is the drop entrance into the lower straight.
            var floorW = PrototypeSceneBuilder.Box("Floor Start", new Vector2(7.5f, -1f), new Vector2(31f, 2f), Floor, level);
            SkinTable(floorW, 0, Color.white);
            PrototypeSceneBuilder.Box("Left Wall", new Vector2(-8.5f, 6f), new Vector2(1f, 20f), Floor, level, 0, true).GetComponent<SpriteRenderer>().enabled = false;
            Ledge(level, "Ledge A", 10f, 2.2f, 4f, 0, Color.white);
            Ledge(level, "Ledge B", 15.5f, 4f, 3f, 0, Color.white);

            // Depth zones + Merge zone
            MakeDepthZone(level, "Background Zone (Swings)", new Vector2(39.5f, 6.7f), new Vector2(27.5f, 9.8f), DepthLayer.Background, false, 1);
            MakeDepthZone(level, "Foreground Zone (Low Route)", new Vector2(40.5f, -3.5f), new Vector2(30f, 7.2f), DepthLayer.Foreground, false, 1);
            MakeDepthZone(level, "Merge Zone (Midground)", new Vector2(57.8f, 1.5f), new Vector2(5.4f, 14f), DepthLayer.Midground, true, 5);

            // Fork entry steps, background arch, & per-player one-way barriers (no turning back!)
            var entryHigh = Ledge(level, "Fork Entry High", 26.4f, 1.65f, 2.6f, -12, BgTint);
            TagRoute(entryHigh, DepthLayer.Background);
            MakeBackgroundArch(level, new Vector2(27.8f, 3.1f));
            MakeOneWayBarrier(level, "One-Way High Entrance", new Vector2(28.1f, 3.6f), new Vector2(0.36f, 5.6f), Vector2.right, DepthLayer.Background, 0.55f, -5, true);

            var dropStep = Ledge(level, "Fork Drop Step", 27.4f, -2.1f, 2.8f, 16, FgTint);
            TagRoute(dropStep, DepthLayer.Foreground);
            MakeOneWayBarrier(level, "One-Way Low Drop", new Vector2(24.5f, -1.0f), new Vector2(3.8f, 0.36f), Vector2.down, DepthLayer.Foreground, 0.4f, 16);

            MakeSplitSignpost(level, "Split Sign High", new Vector2(25.3f, 3.2f), "BACK: SWINGS");
            MakeSplitSignpost(level, "Split Sign Low", new Vector2(25.8f, -1.55f), "FRONT: FLOOR");

            // Midground columns & divider ceiling sitting IN FRONT OF Background (order -16..-5) and BEHIND Foreground (order +14..+31)
            MakeMidgroundLayer(level);

            // Low route (foreground, with a jumpable pit gap so players can never softlock if both go low)
            var floorLowA = PrototypeSceneBuilder.Box("Floor Low Route A", new Vector2(29.25f, LowTop - 1f), new Vector2(11.5f, 2f), Basement, level, 14);
            SkinLowRouteFloor(floorLowA, "Low A");
            TagRoute(floorLowA, DepthLayer.Foreground);

            var floorLowB = PrototypeSceneBuilder.Box("Floor Low Route B", new Vector2(46.6f, LowTop - 1f), new Vector2(18.8f, 2f), Basement, level, 14);
            SkinLowRouteFloor(floorLowB, "Low B");
            TagRoute(floorLowB, DepthLayer.Foreground);

            var s1 = Pillar(level, "Stair 1", 50.1f, 2.2f, -3.15f, 14);
            var s2 = Pillar(level, "Stair 2", 52.3f, 2.2f, -2.1f, 14);
            var s3 = Pillar(level, "Stair 3", 54.5f, 2.2f, -1.05f, 14);
            TagRoute(s1, DepthLayer.Foreground);
            TagRoute(s2, DepthLayer.Foreground);
            TagRoute(s3, DepthLayer.Foreground);

            var lowSolo = Ledge(level, "Low Solo Ledge", 44f, -1.85f, 2f, 16, FgTint);
            TagRoute(lowSolo, DepthLayer.Foreground);

            // Three swinging platforms return above the low route. Raise the
            // connecting ledges and button together to keep the route aligned.
            TagRoute(MakeSwing(level, "Swing 1", 30.5f, 0f), DepthLayer.Background);
            TagRoute(MakeSwing(level, "Swing 2", 36.5f, Mathf.PI), DepthLayer.Background);
            TagRoute(MakeSwing(level, "Swing 3", 42.5f, 0f), DepthLayer.Background);
            AddSwingCoatRack(level);
            var skyLedge = Ledge(level, "Sky Ledge", 39.5f, 5.9f, 2f, -12, BgTint);
            var highEnd = Ledge(level, "High Route End", 49f, HighRouteTop, 6f, -12, BgTint);
            TagRoute(skyLedge, DepthLayer.Background);
            TagRoute(highEnd, DepthLayer.Background);

            // Merge floor and arena floor
            var floorM = PrototypeSceneBuilder.Box("Floor Arena", new Vector2(73.8f, -1f), new Vector2(36.4f, 2f), Floor, level);
            SkinTable(floorM, 0, Color.white);
            PrototypeSceneBuilder.Box("Right Wall", new Vector2(92.5f, 6f), new Vector2(1f, 20f), Floor, level);

            // The two-plate simultaneous gate + visual wires + timer bar
            var gate = MakeGate(level, "Gate", new Vector2(59.5f, 3.25f), new Vector2(0.8f, 6.5f));
            gate.platesRequired = 2;
            gate.latchSeconds = GateLatchSeconds;
            gate.closedHint = "The gate needs BOTH plates pressed at the same time! Snap the strand and split up!";
            var plateHigh = MakePlate(level, "Plate High (end of the swings)", new Vector2(50.5f, HighRouteTop), -11, DepthLayer.Background, gate);
            var plateLow = MakePlate(level, "Plate Low (end of the low route)", new Vector2(47f, LowTop), 16, DepthLayer.Foreground, gate);
            gate.linkedPlates = new[] { plateHigh, plateLow };
            var wireHigh = MakeWire(level, "Wire High", new[]{
                new Vector3(50.5f, 1.88f, 0f),
                new Vector3(52.2f, 1.88f, 0f),
                new Vector3(55.6f, 0.25f, 0f),
                new Vector3(59.3f, 5.45f, 0f)
            }, -9);
            var wireLow = MakeWire(level, "Wire Low", new[]{
                new Vector3(47.0f, LowTop + 0.08f, 0f),
                new Vector3(49.0f, LowTop + 0.08f, 0f),
                new Vector3(51.2f, -3.1f, 0f),
                new Vector3(53.4f, -2.05f, 0f),
                new Vector3(55.6f, -1.0f, 0f),
                new Vector3(56.8f, 0.15f, 0f),
                new Vector3(59.3f, 4.95f, 0f)
            }, 13);
            gate.wireLines = new[] { wireHigh, wireLow };

            MakeCheckpoint(level, new Vector2(22f, 1f));
            MakeCheckpoint(level, new Vector2(46f, LowTop + 1f), true, DepthLayer.Foreground, true);

            var kill = new GameObject("Kill Zone");
            kill.transform.SetParent(level, false);
            kill.transform.position = new Vector2(42f, -14f);
            var killCol = kill.AddComponent<BoxCollider2D>();
            killCol.isTrigger = true;
            killCol.size = new Vector2(150f, 2f);
            kill.AddComponent<KillZone>();
        }

        static void BuildArena(Transform level, Transform props, Transform enemies){
            LedgeWithPosts(level, "Arena Ledge L", 67f, 2.6f, 4f);
            LedgeWithPosts(level, "Arena Ledge R", 82f, 2.6f, 4f);
            MakeCheckpoint(level, new Vector2(61.5f, 1f));
            var exit = MakeExit(level, new Vector2(90.3f, 1.25f));
            var block = MakeClogBlock(props, new Vector2(73f, 0.65f));
            MakeSpawnPad(level, new Vector2(73f, 0.06f));
            MakeRoomba(enemies, new Vector2(82f, 0.52f), block, exit);
        }

        static void BuildEnemies(Transform parent){
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (start floor)", new Vector2(4f, 0.6f), 2.5f, PrototypeSceneBuilder.bot1, PrototypeSceneBuilder.bot1Key, new Vector2(0.09f, 0.035f), 2f, new Vector2(0.55f, 1.17f), parent);
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (Ledge A)", new Vector2(10f, 2.8f), 1.2f, PrototypeSceneBuilder.bot2, PrototypeSceneBuilder.bot2Key, new Vector2(0.24f, 0.039f), 2.4f, new Vector2(0.75f, 1.14f), parent);
            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (fork)", new Vector2(18f, 0.6f), 2f, PrototypeSceneBuilder.bot2, PrototypeSceneBuilder.bot2Key, new Vector2(0.24f, 0.039f), 2.4f, new Vector2(0.75f, 1.14f), parent);

            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (low route 1)", new Vector2(31f, LowTop + 0.6f), 2.2f, PrototypeSceneBuilder.bot1, PrototypeSceneBuilder.bot1Key, new Vector2(0.09f, 0.035f), 2.4f, new Vector2(0.55f, 1.17f), parent);
            SetSortingOrderOffset(parent.Find("Wind-up Toy (low route 1)"), 14);

            PrototypeSceneBuilder.MakeWindUp("Wind-up Toy (low route 2)", new Vector2(40.5f, LowTop + 0.6f), 2.2f, PrototypeSceneBuilder.bot2, PrototypeSceneBuilder.bot2Key, new Vector2(0.24f, 0.039f), 2.8f, new Vector2(0.75f, 1.14f), parent);
            SetSortingOrderOffset(parent.Find("Wind-up Toy (low route 2)"), 14);

            var heli = HelicopterBuilder.Make("Helicopter (swings)", new Vector2(36.5f, 6.7f), parent, 1f);
            if (heli != null){
                heli.transform.localScale = Vector3.one * 0.72f;
                SetSortingOrderOffset(heli.transform, -18, BgTint);
            }
        }

        static void BuildPaint(Transform parent){
            // Warm-up
            Small(-4f, 0.6f, parent); Small(-2.5f, 0.6f, parent); Small(-1f, 0.6f, parent);
            Small(9f, 2.9f, parent); Small(11f, 2.9f, parent);
            Large(15.5f, 4.7f, parent);
            Small(13f, 0.6f, parent); Small(20f, 0.6f, parent); Small(23f, 0.6f, parent);
            // High route (raised swinging platforms)
            Small(30.5f, HighRouteTop + 0.7f, parent, -10); Small(36.5f, HighRouteTop + 0.7f, parent, -10); Small(42.5f, HighRouteTop + 0.7f, parent, -10);
            var highPot = PrototypeSceneBuilder.MakeBlob("Solo Paint Pot (high route)", new Vector2(39.5f, HighRouteTop + 2.1f), BlobKind.SoloPot, 75, SoloPot, 0.6f, parent);
            SetSortingOrderOffset(highPot.transform, -18, BgTint);
            Small(47.5f, HighRouteTop + 0.7f, parent, -10);
            Large(51f, HighRouteTop + 1.3f, parent, -10);
            // Low route (foreground)
            Small(29f, LowTop + 0.6f, parent, 20); Small(36.1f, LowTop + 2.0f, parent, 20); Small(42.5f, LowTop + 0.6f, parent, 20);
            var lowPot = PrototypeSceneBuilder.MakeBlob("Solo Paint Pot (low route)", new Vector2(44f, -1.1f), BlobKind.SoloPot, 75, SoloPot, 0.78f, parent);
            SetSortingOrderOffset(lowPot.transform, 14);
            Large(48.2f, LowTop + 1.2f, parent, 20);
            // Merge and arena
            Small(57f, 0.6f, parent);
            Small(66f, 3.3f, parent); Small(68f, 3.3f, parent); Small(81f, 3.3f, parent); Small(83f, 3.3f, parent);
            Small(64f, 0.6f, parent); Small(78f, 0.6f, parent);
        }

        static void Small(float x, float y, Transform parent, int order = 8){
            var b = PrototypeSceneBuilder.MakeBlob("Blob", new Vector2(x, y), BlobKind.Small, 10, SmallBlob, 0.45f, parent);
            foreach (var sr in b.GetComponentsInChildren<SpriteRenderer>(true)) sr.sortingOrder = order;
        }

        static void Large(float x, float y, Transform parent, int order = 8){
            var b = PrototypeSceneBuilder.MakeBlob("Large Blob", new Vector2(x, y), BlobKind.Large, 50, LargeBlob, 0.75f, parent);
            foreach (var sr in b.GetComponentsInChildren<SpriteRenderer>(true)) sr.sortingOrder = order;
        }

        static void BuildSigns(Transform parent){
            Sign(parent, -5f, "<b>Last level!</b> Grab paint, dodge the toys and get past the <b>Roomba</b>.\nThe most painted toy gets the <b>FINAL COAT</b>.");
            Sign(parent, 22.5f, "Paths split! Hold the strand button to <b>SNAP</b> and split up.\n<b>Back route:</b> jump across the high swings. <b>Front route:</b> drop through the floor opening and follow the lower straight. No turning back!");
            Sign(parent, 44f, "Press <b>BOTH plates at the same time</b> — one on each route!\nAn <b>8-second timer</b> starts once pressed, so <b>rush through</b>!");
            Sign(parent, 56f, "Tap the strand button next to your partner to <b>rejoin</b>. The exit only opens for joined toys.");
            Sign(parent, 61f, "A giant <b>ROOMBA</b>! Hold <b>S</b> / <b>Down</b> when it sucks.\nFeed the <b>purple Clog Block</b> into its mouth while it sucks — <b>clog it 3 times</b>!");
        }

        static void Sign(Transform parent, float x, string text){
            var go = new GameObject("Sign");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector2(x, 5f);
            go.AddComponent<TutorialSign>().text = text;
        }

        // ---------------- Environment & Depth Helpers ----------------
        static void MakeDepthZone(Transform level, string name, Vector2 center, Vector2 size, DepthLayer depth, bool clearsCommitted, int priority){
            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            var dz = go.AddComponent<DepthZone>();
            dz.depth = depth;
            dz.clearsCommittedRoute = clearsCommitted;
            dz.priority = priority;
        }

        static void TagRoute(GameObject go, DepthLayer route){
            if (go == null) return;
            var rc = go.AddComponent<RouteCollider>();
            rc.route = route;
        }

        static void MakeOneWayBarrier(Transform level, string name, Vector2 pos, Vector2 size, Vector2 allowDir, DepthLayer commitRoute, float lockOffset, int order, bool allowReturnForCommittedRoute = false){
            var go = PrototypeSceneBuilder.Box(name, pos, size, new Color(0.95f, 0.78f, 0.28f, 0.22f), level, order);
            var barrier = go.AddComponent<OneWayBarrier>();
            barrier.allowDirection = allowDir;
            barrier.commitRoute = commitRoute;
            barrier.allowReturnForCommittedRoute = allowReturnForCommittedRoute;
            barrier.lockOffset = lockOffset;
            barrier.visual = go.GetComponent<SpriteRenderer>();
        }

        static void MakeBackgroundArch(Transform level, Vector2 center){
            var sq = PrototypeSceneBuilder.square;
            var arch = new GameObject("Background Archway");
            arch.transform.SetParent(level, false);
            arch.transform.position = center;
            PrototypeSceneBuilder.Shape("Left Post", sq, arch.transform, new Vector2(-0.6f, 0f), new Vector2(0.24f, 3.6f), Outline, 4);
            PrototypeSceneBuilder.Shape("Right Post", sq, arch.transform, new Vector2(0.6f, 0f), new Vector2(0.24f, 3.6f), Outline, 4);
            PrototypeSceneBuilder.Shape("Top Lintel", sq, arch.transform, new Vector2(0f, 1.7f), new Vector2(1.55f, 0.34f), Outline, 4);
            PrototypeSceneBuilder.Shape("Inner Shade", sq, arch.transform, Vector2.zero, new Vector2(1.0f, 3.2f), new Color(0.12f, 0.1f, 0.16f, 0.3f), -14);
        }

        static void MakeMidgroundLayer(Transform level){
            // Horizontal midground divider separating the Background Swings above from the Foreground Low Route below.
            // Tagged as Foreground RouteCollider so Foreground players cannot jump back up to the swings,
            // while Background players ignore it if they fall off a swing.
            var divider = PrototypeSceneBuilder.Box("Midground Divider", new Vector2(39.3f, 0.12f), new Vector2(20.4f, 0.35f), new Color(0.32f, 0.22f, 0.18f), level, 2);
            var plank = Art("seesaw_plank");
            if (plank != null){
                var sr = Place("Midground Divider Trim", plank, new Vector2(39.3f, 0.12f), 3);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(20.4f, plank.bounds.size.y);
                sr.color = new Color(0.75f, 0.65f, 0.58f);
                divider.GetComponent<SpriteRenderer>().enabled = false;
            }
            TagRoute(divider, DepthLayer.Foreground);

            // Make the split easy to read during play: a continuous dark fascia
            // between the back swings and the bright front tabletop route.
            var fascia = PrototypeSceneBuilder.Box("Route Split Fascia", new Vector2(39.3f, -0.72f), new Vector2(20.4f, 1.25f), new Color(0.2f, 0.16f, 0.22f), level, 4, true);
            fascia.GetComponent<Collider2D>().isTrigger = true;
            for (int i = 0; i < 9; i++){
                float x = 29.8f + i * 2.35f;
                PrototypeSceneBuilder.Shape("Route Split Marker", PrototypeSceneBuilder.square, level, new Vector2(x, -0.72f), new Vector2(0.12f, 0.9f), new Color(0.92f, 0.72f, 0.26f, 0.9f), 5);
            }

            // Tall midground columns that visibly pass IN FRONT OF the background swings/player and BEHIND the foreground route/player
            var postArt = Art("table_leg_bead");
            if (postArt != null){
                float colH = 12.2f;
                foreach (float cx in new[] { 32.8f, 38.2f, 43.6f, 49.0f }){
                    var col = Place("Midground Column", postArt, new Vector2(cx, 1.9f), 2);
                    col.drawMode = SpriteDrawMode.Tiled;
                    col.size = new Vector2(postArt.bounds.size.x * 1.15f, colH);
                    col.color = new Color(0.84f, 0.78f, 0.74f);
                }
            }
        }

        static void MakeSplitSignpost(Transform level, string name, Vector2 pos, string text){
            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.position = pos;
            var hint = go.AddComponent<HintLabel>();
            hint.text = text;
        }

        static void ApplyLabelSorting(Transform level){
            SetCanvasOrder(level.Find("Split Sign High"), -4);
            SetCanvasOrder(level.Find("Split Sign Low"), 28);
        }

        static void SetCanvasOrder(Transform root, int order){
            if (root == null) return;
            foreach (var c in root.GetComponentsInChildren<Canvas>(true)) c.sortingOrder = order;
        }

        static void AddRoomDecor(Transform level){
            var win = AssetDatabase.LoadAssetAtPath<Sprite>(WindowPath);
            if (win != null){
                PlaceProp("Start Window", win, new Vector2(-4.5f, 4.5f), new Vector2(4.2f, 2.8f), -16, Color.white);
                PlaceProp("Swings Window", win, new Vector2(36.5f, 5.2f), new Vector2(4.6f, 3.0f), -18, BgTint);
                PlaceProp("Arena Window", win, new Vector2(74.5f, 4.8f), new Vector2(5.0f, 3.3f), -16, Color.white);
            }
            var shelfWalnut = Art("bookshelf_walnut");
            if (shelfWalnut != null){
                PlaceProp("Warmup Bookshelf", shelfWalnut, new Vector2(2f, 3.2f), Vector2.one * 1.15f, -15, new Color(1f, 1f, 1f, 0.85f));
                PlaceProp("High Route Bookshelf", shelfWalnut, new Vector2(49f, 5.0f), Vector2.one * 0.9f, -17, new Color(BgTint.r, BgTint.g, BgTint.b, 0.78f));
            }
            var dresserTall = Art("dresser_tall");
            if (dresserTall != null)
                PlaceProp("Warmup Dresser", dresserTall, new Vector2(18f, 2.45f), Vector2.one * 1.1f, -15, new Color(1f, 1f, 1f, 0.9f));
            var bookshelf = Art("bookshelf");
            if (bookshelf != null)
                PlaceProp("Arena Bookshelf", bookshelf, new Vector2(65f, 3.2f), Vector2.one * 1.15f, -15, new Color(1f, 1f, 1f, 0.88f));
            var dresserWide = Art("dresser_wide");
            if (dresserWide != null)
                PlaceProp("Arena Dresser", dresserWide, new Vector2(85.2f, 1.9f), Vector2.one * 1.1f, -15, new Color(1f, 1f, 1f, 0.9f));
        }

        static void PlaceProp(string name, Sprite sprite, Vector2 pos, Vector2 scale, int order, Color tint){
            var sr = Place(name, sprite, pos, order);
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            sr.color = tint;
        }

        static void SetSortingOrderOffset(Transform root, int offset, Color? tint = null){
            if (root == null) return;
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)){
                sr.sortingOrder += offset;
                if (tint.HasValue) sr.color *= tint.Value;
            }
        }

        // ---------------- Building blocks ----------------
        static GameObject Ledge(Transform level, string name, float centerX, float topY, float width, int order, Color tint){
            var box = PrototypeSceneBuilder.Box(name, new Vector2(centerX, topY - 0.2f), new Vector2(width, 0.4f), Shelf, level, order);
            var art = Art("seesaw_plank_cream");
            if (art == null) return box;
            var sr = Place(name + " Plank", art, Vector2.zero, order);
            sr.drawMode = SpriteDrawMode.Tiled;
            float thick = sr.sprite.bounds.size.y;
            sr.size = new Vector2(width, thick);
            sr.color = tint;
            sr.transform.position = new Vector3(centerX, topY - thick * 0.5f, 0f);
            box.GetComponent<SpriteRenderer>().enabled = false;
            return box;
        }

        static void LedgeWithPosts(Transform level, string name, float centerX, float topY, float width){
            Ledge(level, name, centerX, topY, width, 0, Color.white);
            var postArt = Art("table_leg_bead");
            if (postArt == null) return;
            float postH = topY - 0.35f;
            if (postH <= 0.2f) return;
            float inset = Mathf.Max(0.4f, width * 0.38f);
            foreach (float side in new[] { -1f, 1f }){
                var post = Place(name + " Post", postArt, new Vector2(centerX + side * inset, postH * 0.5f), -2);
                post.drawMode = SpriteDrawMode.Tiled;
                post.size = new Vector2(postArt.bounds.size.x, postH);
                post.color = new Color(0.85f, 0.8f, 0.78f);
            }
        }

        // Solid foreground step from the low floor up to topY.
        static GameObject Pillar(Transform level, string name, float centerX, float width, float topY, int order){
            float height = topY - LowTop;
            var box = PrototypeSceneBuilder.Box(name, new Vector2(centerX, LowTop + height * 0.5f), new Vector2(width, height), Basement, level, order);
            var plank = Art("seesaw_plank");
            if (plank != null){
                var topSr = Place(name + " Top", plank, Vector2.zero, order + 1);
                topSr.drawMode = SpriteDrawMode.Tiled;
                float thick = plank.bounds.size.y;
                topSr.size = new Vector2(width, thick);
                topSr.transform.position = new Vector3(centerX, topY - thick * 0.5f, 0f);
            }
            var leg = Art("table_leg");
            if (leg != null){
                var bodySr = Place(name + " Body", leg, new Vector2(centerX, LowTop + height * 0.5f), order);
                bodySr.drawMode = SpriteDrawMode.Tiled;
                bodySr.size = new Vector2(width * 0.86f, height);
                bodySr.color = new Color(0.82f, 0.72f, 0.64f);
                box.GetComponent<SpriteRenderer>().enabled = false;
            }
            return box;
        }

        static void SkinLowRouteFloor(GameObject box, string label){
            var top = Art("tabletop");
            var leg = Art("table_leg");
            Vector2 center = box.transform.position;
            Vector2 size = box.transform.localScale;
            if (top != null){
                var sr = Place(label + " Tabletop", top, center, 15);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
                sr.color = new Color(0.88f, 0.78f, 0.68f);
                box.GetComponent<SpriteRenderer>().enabled = false;
            }
            if (leg != null){
                float legH = leg.bounds.size.y;
                float inset = Mathf.Min(1f, size.x * 0.15f);
                Place(label + " Leg L", leg, new Vector2(center.x - size.x * 0.5f + inset, center.y - size.y * 0.5f - legH * 0.5f), 14).color = new Color(0.76f, 0.66f, 0.58f);
                Place(label + " Leg R", leg, new Vector2(center.x + size.x * 0.5f - inset, center.y - size.y * 0.5f - legH * 0.5f), 14).color = new Color(0.76f, 0.66f, 0.58f);
            }
        }

        static void SkinTable(GameObject box, int order, Color tint){
            var top = Art("tabletop");
            var leg = Art("table_leg");
            if (top == null || leg == null) return;
            Vector2 center = box.transform.position;
            Vector2 size = box.transform.localScale;
            var sr = Place(box.name + " Tabletop", top, center, order);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = tint;
            float legWidth = leg.bounds.size.x;
            float legHeight = leg.bounds.size.y;
            float inset = Mathf.Min(1f, size.x * 0.1f);
            Place(box.name + " Leg L", leg, new Vector2(center.x - size.x * 0.5f + inset + legWidth * 0.5f, center.y - size.y * 0.5f - legHeight * 0.5f), order - 1).color = tint;
            Place(box.name + " Leg R", leg, new Vector2(center.x + size.x * 0.5f - inset - legWidth * 0.5f, center.y - size.y * 0.5f - legHeight * 0.5f), order - 1).color = tint;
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

        static GameObject MakeSwing(Transform level, string name, float anchorX, float phase){
            var anchor = new Vector2(anchorX, SwingRestTop + SwingLength);
            var rope = PrototypeSceneBuilder.Box(name + " Rope", anchor, new Vector2(0.09f, SwingLength), BgTint, level, -13, false);
            PrototypeSceneBuilder.Shape(name + " Hook", PrototypeSceneBuilder.circle, level, anchor, new Vector2(0.28f, 0.28f), Outline, -11);
            var plat = PrototypeSceneBuilder.Box(name, new Vector2(anchorX, SwingRestTop - 0.16f), new Vector2(SwingWidth * 0.9f, 0.32f), Shelf, level, -12);
            var rb = plat.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var swing = plat.AddComponent<SwingingPlatform>();
            swing.anchor = anchor;
            swing.ropeLength = SwingLength;
            swing.maxAngle = SwingAngle;
            swing.period = SwingPeriod;
            swing.phase = phase;
            swing.rope = rope.transform;
            swing.ropeWidth = 0.09f;
            var plank = Art("seesaw_plank_cream");
            if (plank == null) return plat;
            var art = new GameObject(name + " Art");
            art.transform.SetParent(plat.transform, false);
            Vector3 s = plat.transform.lossyScale;
            art.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f);
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = plank;
            sr.drawMode = SpriteDrawMode.Tiled;
            float thick = sr.sprite.bounds.size.y * 0.85f;
            sr.size = new Vector2(s.x, thick);
            sr.color = BgTint;
            sr.sortingOrder = -12;
            float drop = (s.y - thick) * 0.5f;
            art.transform.localPosition = new Vector3(0f, drop / s.y, 0f);
            plat.GetComponent<SpriteRenderer>().enabled = false;
            return plat;
        }

        static void AddSwingCoatRack(Transform level){
            var art = Art("coat_rack_walnut");
            if (art == null) return;
            Vector2[] tips = { new Vector2(3.5f, 11.5f), new Vector2(14f, 1f), new Vector2(22.5f, 15.5f) };
            float firstX = 30.5f;
            float lastX = 42.5f;
            float firstY = SwingRestTop + 3.6f;
            float perPixel = (lastX - firstX) / (tips[2].x - tips[0].x);
            Vector2 mid = new Vector2(art.rect.width * 0.5f, art.rect.height * 0.5f);
            Vector2 center = new Vector2(firstX - (tips[0].x - mid.x) * perPixel, firstY + (tips[0].y - mid.y) * perPixel);
            var sr = Place("Coat Rack (Swings)", art, center, -15);
            float scale = perPixel * art.pixelsPerUnit;
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.color = BgTint;
            for (int i = 0; i < tips.Length; i++){
                Vector2 anchor = center + new Vector2(tips[i].x - mid.x, mid.y - tips[i].y) * perPixel;
                string name = "Swing " + (i + 1);
                var plat = level.Find(name);
                if (plat == null) continue;
                var swing = plat.GetComponent<SwingingPlatform>();
                if (swing == null) continue;
                float length = anchor.y - SwingRestTop;
                swing.ropeWidth = 0.09f;
                swing.anchor = anchor;
                swing.ropeLength = length;
                swing.maxAngle = Mathf.Min(SwingAngle * SwingLength / length, 0.55f);
                plat.position = new Vector3(anchor.x, SwingRestTop - 0.16f, 0f);
                var hook = level.Find(name + " Hook");
                if (hook != null) hook.gameObject.SetActive(false);
                var rope = level.Find(name + " Rope");
                if (rope != null){
                    rope.position = new Vector3(anchor.x, (anchor.y + SwingRestTop) * 0.5f, 0f);
                    rope.localScale = new Vector3(0.09f, length, 1f);
                }
            }
        }

        static PuzzleGate MakeGate(Transform level, string name, Vector2 center, Vector2 size){
            var sq = PrototypeSceneBuilder.square;
            var circle = PrototypeSceneBuilder.circle;
            var go = PrototypeSceneBuilder.Box(name, center, size, GateColor, level, 3);
            var gate = go.AddComponent<PuzzleGate>();
            gate.sprite = go.GetComponent<SpriteRenderer>();
            gate.solid = go.GetComponent<BoxCollider2D>();

            var header = new GameObject("Gate Indicator Panel");
            header.transform.SetParent(go.transform, false);
            header.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
            PrototypeSceneBuilder.Shape("Lock Box", sq, header.transform, new Vector2(0f, 2.2f), new Vector2(1.45f, 1.15f), Outline, 5);
            PrototypeSceneBuilder.Shape("Lock Inner", sq, header.transform, new Vector2(0f, 2.2f), new Vector2(1.3f, 1.0f), new Color(0.18f, 0.14f, 0.18f), 6);
            PrototypeSceneBuilder.Shape("Link Bar", sq, header.transform, new Vector2(0f, 2.35f), new Vector2(0.45f, 0.08f), new Color(0.85f, 0.8f, 0.72f), 7);
            var lightA = PrototypeSceneBuilder.Shape("Light High", circle, header.transform, new Vector2(-0.34f, 2.35f), new Vector2(0.32f, 0.32f), GateColor, 8);
            var lightB = PrototypeSceneBuilder.Shape("Light Low", circle, header.transform, new Vector2(0.34f, 2.35f), new Vector2(0.32f, 0.32f), GateColor, 8);
            gate.plateLights = new[] { lightA, lightB };

            var barRoot = new GameObject("Timer Bar");
            barRoot.transform.SetParent(header.transform, false);
            barRoot.transform.localPosition = new Vector3(0f, 1.92f, 0f);
            PrototypeSceneBuilder.Shape("Track", sq, barRoot.transform, Vector2.zero, new Vector2(1.1f, 0.18f), new Color(0.1f, 0.08f, 0.1f), 7);
            var fillPivot = new GameObject("Fill Pivot").transform;
            fillPivot.SetParent(barRoot.transform, false);
            fillPivot.localPosition = new Vector3(-0.52f, 0f, 0f);
            var fillSr = PrototypeSceneBuilder.Shape("Fill", sq, fillPivot, new Vector2(0.52f, 0f), new Vector2(1.04f, 0.12f), new Color(0.35f, 0.88f, 0.45f), 8);
            gate.timerBarRoot = barRoot;
            gate.timerBarFill = fillPivot;
            gate.timerBarRenderer = fillSr;
            barRoot.SetActive(false);
            return gate;
        }

        static PressurePlate MakePlate(Transform level, string name, Vector2 floorPoint, int order, DepthLayer route, params PuzzleGate[] gates){
            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.position = floorPoint;
            PrototypeSceneBuilder.Shape("Slab", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, 0.06f), new Vector2(1.9f, 0.14f), Outline, order);
            var button = PrototypeSceneBuilder.Shape("Button", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, 0.19f), new Vector2(1.35f, 0.12f), new Color(0.95f, 0.72f, 0.2f), order + 1);
            var plate = go.AddComponent<PressurePlate>();
            plate.gates = gates;
            plate.restrictToRoute = true;
            plate.requiredRoute = route;
            plate.button = button.transform;
            plate.buttonRenderer = button;
            return plate;
        }

        static LineRenderer MakeWire(Transform level, string name, Vector3[] points, int sortingOrder){
            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.startWidth = 0.09f;
            line.endWidth = 0.09f;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.sortingOrder = sortingOrder;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            line.sharedMaterial = new Material(shader) { name = name + " Mat" };
            var c = new Color(0.55f, 0.25f, 0.25f, 0.85f);
            line.startColor = c;
            line.endColor = c;
            return line;
        }

        static void MakeCheckpoint(Transform level, Vector2 position, bool restrictToRoute = false, DepthLayer route = DepthLayer.Background, bool playerSpecific = false){
            var checkpoint = new GameObject(playerSpecific ? "Lower Route Checkpoint" : "Checkpoint");
            checkpoint.transform.SetParent(level, false);
            checkpoint.transform.position = position;
            var trigger = checkpoint.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1f, 2f);
            PrototypeSceneBuilder.Shape("Pole", PrototypeSceneBuilder.square, checkpoint.transform, Vector2.zero, new Vector2(0.1f, 2f), Outline, 2);
            var flag = PrototypeSceneBuilder.Shape("Flag", PrototypeSceneBuilder.square, checkpoint.transform, new Vector2(0.35f, 0.7f), new Vector2(0.6f, 0.4f), Color.gray, 3);
            var cp = checkpoint.AddComponent<Checkpoint>();
            cp.flag = flag;
            cp.restrictToRoute = restrictToRoute;
            cp.requiredRoute = route;
            cp.playerSpecific = playerSpecific;
        }

        static LevelExit MakeExit(Transform level, Vector2 position){
            var exitGo = new GameObject("Exit (unlocks when Roomba is beaten)");
            exitGo.transform.SetParent(level, false);
            exitGo.transform.position = position;
            var trigger = exitGo.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.6f, 2.5f);
            PrototypeSceneBuilder.Shape("Frame", PrototypeSceneBuilder.square, exitGo.transform, Vector2.zero, new Vector2(1.8f, 2.7f), Outline, 1);
            var door = PrototypeSceneBuilder.Shape("Door", PrototypeSceneBuilder.square, exitGo.transform, Vector2.zero, new Vector2(1.45f, 2.35f), new Color(0.55f, 0.18f, 0.2f), 2);
            var lockBar = new GameObject("Boss Lock Bars");
            lockBar.transform.SetParent(exitGo.transform, false);
            var barA = PrototypeSceneBuilder.Shape("Bar A", PrototypeSceneBuilder.square, lockBar.transform, Vector2.zero, new Vector2(1.5f, 0.16f), Outline, 3);
            barA.transform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            var barB = PrototypeSceneBuilder.Shape("Bar B", PrototypeSceneBuilder.square, lockBar.transform, Vector2.zero, new Vector2(1.5f, 0.16f), Outline, 3);
            barB.transform.localRotation = Quaternion.Euler(0f, 0f, -38f);
            var exit = exitGo.AddComponent<LevelExit>();
            exit.door = door;
            exit.lockOverlay = lockBar;
            exit.bossLocked = true;
            return exit;
        }

        static void MakeSpawnPad(Transform level, Vector2 position){
            PrototypeSceneBuilder.Shape("Block Pad Base", PrototypeSceneBuilder.square, level, position, new Vector2(2f, 0.14f), Outline, 1);
            PrototypeSceneBuilder.Shape("Block Pad Glow", PrototypeSceneBuilder.square, level, position + new Vector2(0f, 0.05f), new Vector2(1.6f, 0.08f), BlockColor, 2);
        }

        static ClogBlock MakeClogBlock(Transform parent, Vector2 position){
            var crateArt = AssetDatabase.LoadAssetAtPath<Sprite>(CratePath);
            var go = PrototypeSceneBuilder.Box("Clog Block", position, new Vector2(1.3f, 1.3f), BlockColor, parent, 4);
            if (crateArt != null){
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = crateArt;
                sr.color = BlockColor;
                float scale = 1.3f / crateArt.bounds.size.x;
                go.transform.localScale = new Vector3(scale, scale, 1f);
                var col = go.GetComponent<BoxCollider2D>();
                col.size = crateArt.bounds.size;
            }
            PrototypeSceneBuilder.Shape("Stripe Top", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, 0.28f), new Vector2(1.1f, 0.16f), new Color(0.88f, 0.72f, 1f), 5);
            PrototypeSceneBuilder.Shape("Stripe Bot", PrototypeSceneBuilder.square, go.transform, new Vector2(0f, -0.28f), new Vector2(1.1f, 0.16f), new Color(0.88f, 0.72f, 1f), 5);
            var glow = PrototypeSceneBuilder.Shape("Glow Ring", PrototypeSceneBuilder.square, go.transform, Vector2.zero, new Vector2(1.56f, 1.56f), new Color(0.4f, 0.9f, 1f, 0.7f), 3);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.mass = 2.5f;
            rb.gravityScale = 2.5f;
            go.AddComponent<Respawnable>();
            var block = go.AddComponent<ClogBlock>();
            block.glowRing = glow;
            var label = new GameObject("Hint");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            var hint = label.AddComponent<HintLabel>();
            hint.text = "CLOG BLOCK";
            return block;
        }

        static RoombaBoss MakeRoomba(Transform parent, Vector2 position, ClogBlock block, LevelExit exit){
            var go = new GameObject("Roomba Boss");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var rb = go.AddComponent<Rigidbody2D>();
            // Keep the boss heavy, while allowing its powered wheels to shove the
            // lighter clog block during a chase instead of treating it as immovable.
            rb.mass = 7f;
            rb.gravityScale = 2.5f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3.3f, 1.05f);
            var sq = PrototypeSceneBuilder.square;
            var circle = PrototypeSceneBuilder.circle;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            PrototypeSceneBuilder.Shape("Shell Outline", sq, visual, Vector2.zero, new Vector2(3.45f, 1.18f), Outline, 8);
            PrototypeSceneBuilder.Shape("Shell", sq, visual, Vector2.zero, new Vector2(3.3f, 1.04f), RoombaBody, 9);
            PrototypeSceneBuilder.Shape("Trim Stripe", sq, visual, new Vector2(0f, -0.18f), new Vector2(3.3f, 0.12f), new Color(0.65f, 0.25f, 0.35f), 10);
            PrototypeSceneBuilder.Shape("Top Dome", circle, visual, new Vector2(-0.1f, 0.22f), new Vector2(2.5f, 0.85f), RoombaTop, 10);
            PrototypeSceneBuilder.Shape("Dust Bin Frame", sq, visual, new Vector2(-0.35f, 0.26f), new Vector2(1.35f, 0.42f), Outline, 11);
            PrototypeSceneBuilder.Shape("Dust Bin Glass", sq, visual, new Vector2(-0.35f, 0.26f), new Vector2(1.23f, 0.3f), new Color(0.14f, 0.15f, 0.2f), 12);
            var chunk1 = PrototypeSceneBuilder.Shape("Clog Chunk 1", sq, visual, new Vector2(-0.72f, 0.26f), new Vector2(0.34f, 0.24f), BlockColor, 13);
            var chunk2 = PrototypeSceneBuilder.Shape("Clog Chunk 2", sq, visual, new Vector2(-0.35f, 0.26f), new Vector2(0.34f, 0.24f), BlockColor, 13);
            var chunk3 = PrototypeSceneBuilder.Shape("Clog Chunk 3", sq, visual, new Vector2(0.02f, 0.26f), new Vector2(0.34f, 0.24f), BlockColor, 13);

            PrototypeSceneBuilder.Shape("Visor", sq, visual, new Vector2(0.95f, 0.24f), new Vector2(0.9f, 0.34f), Outline, 11);
            var eyeL = PrototypeSceneBuilder.Shape("Eye L", circle, visual, new Vector2(0.76f, 0.24f), new Vector2(0.2f, 0.22f), new Color(1f, 0.3f, 0.25f), 12);
            var eyeR = PrototypeSceneBuilder.Shape("Eye R", circle, visual, new Vector2(1.14f, 0.24f), new Vector2(0.2f, 0.22f), new Color(1f, 0.3f, 0.25f), 12);

            PrototypeSceneBuilder.Shape("Lamp Housing", circle, visual, new Vector2(-0.15f, 0.68f), new Vector2(0.42f, 0.34f), Outline, 11);
            var lamp = PrototypeSceneBuilder.Shape("Lamp", circle, visual, new Vector2(-0.15f, 0.72f), new Vector2(0.3f, 0.24f), Color.gray, 12);
            PrototypeSceneBuilder.Shape("Mouth", sq, visual, new Vector2(1.56f, -0.14f), new Vector2(0.38f, 0.58f), new Color(0.08f, 0.07f, 0.1f), 12);
            PrototypeSceneBuilder.Shape("Bumper", sq, visual, new Vector2(1.69f, 0.28f), new Vector2(0.16f, 0.48f), Outline, 11);

            var brush = new GameObject("Sweeper Brush").transform;
            brush.SetParent(visual, false);
            brush.localPosition = new Vector3(1.45f, -0.46f, 0f);
            PrototypeSceneBuilder.Shape("Bristles", sq, brush, Vector2.zero, new Vector2(0.62f, 0.14f), new Color(0.9f, 0.78f, 0.25f), 11);

            var wheelL = MakeWheel("Wheel L", visual, new Vector2(-1.05f, -0.52f), sq, circle);
            var wheelR = MakeWheel("Wheel R", visual, new Vector2(1.0f, -0.52f), sq, circle);

            var cone = PrototypeSceneBuilder.Shape("Suction Cone", sq, visual, new Vector2(7.5f, 0.2f), new Vector2(11.6f, 2.2f), new Color(0.35f, 0.88f, 1f, 0f), 7);
            var preview = new GameObject("Suction Preview");
            preview.transform.SetParent(go.transform, false);
            var previewArrows = new SpriteRenderer[4];
            for (int i = 0; i < previewArrows.Length; i++){
                var a = PrototypeSceneBuilder.Shape("Preview Streak " + (i + 1), sq, preview.transform, new Vector2(2f + i * 2.5f, 0.3f), new Vector2(0.9f, 0.16f), new Color(1f, 0.85f, 0.25f, 0.75f), 13);
                previewArrows[i] = a;
            }
            preview.SetActive(false);

            var streaks = new SpriteRenderer[10];
            for (int i = 0; i < streaks.Length; i++){
                var s = new GameObject("Suction Streak " + (i + 1));
                s.transform.SetParent(go.transform, false);
                var sr = s.AddComponent<SpriteRenderer>();
                sr.sprite = sq;
                sr.color = new Color(0.72f, 0.95f, 1f, 0f);
                sr.sortingOrder = 13;
                streaks[i] = sr;
            }

            var boss = go.AddComponent<RoombaBoss>();
            boss.visual = visual;
            boss.lamp = lamp;
            boss.visorEyes = new[] { eyeL, eyeR };
            boss.wheelL = wheelL;
            boss.wheelR = wheelR;
            boss.sweeperBrush = brush;
            boss.clogChunks = new[] { chunk1, chunk2, chunk3 };
            boss.suctionCone = cone;
            boss.suctionPreview = preview;
            boss.previewArrows = previewArrows;
            boss.streaks = streaks;
            boss.block = block;
            boss.exitDoor = exit;
            return boss;
        }

        static Transform MakeWheel(string name, Transform parent, Vector2 pos, Sprite sq, Sprite circle){
            var w = new GameObject(name).transform;
            w.SetParent(parent, false);
            w.localPosition = pos;
            PrototypeSceneBuilder.Shape("Tire", circle, w, Vector2.zero, new Vector2(0.52f, 0.52f), Outline, 11);
            PrototypeSceneBuilder.Shape("Hub", circle, w, Vector2.zero, new Vector2(0.28f, 0.28f), new Color(0.7f, 0.72f, 0.78f), 12);
            PrototypeSceneBuilder.Shape("Spoke", sq, w, Vector2.zero, new Vector2(0.36f, 0.06f), Outline, 13);
            return w;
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
