using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static ChapterZero.EditorTools.BlockoutKit;

namespace ChapterZero.EditorTools
{
    // Menu: Chapter Zero > Build Level 1 Blockout
    // Grey boxes for Level 1. Every room is a closed box with the camera inside it (no cut edges in view).
    //   Prep room (x -8..4): clean white x-ray room, camera locked with a slight drift. Back-left door = where
    //   we came from, back-right door = where the scientist leaves.
    //   Hall door (x 4.2): slides sideways into the wall. Only the story opens it.
    //   Hall (x 4.4..30.4, 16 m deep, 9 m tall): dark until the old lights stutter on. Blood on the floor and door.
    public static class Level1Builder
    {
        const string ScenePath = "Assets/Scenes/Level1.unity";

        [MenuItem("Chapter Zero/Build Level 1 Blockout")]
        public static void Build()
        {
            if (!ConfirmNewScene(ScenePath)) return;

            Material white = GetMaterial("Hospital White", new Color(0.92f, 0.93f, 0.94f), 0.3f);
            Material whiteFloor = GetMaterial("Hospital Floor", new Color(0.82f, 0.83f, 0.84f), 0.4f);
            Material doorMat = GetMaterial("Door Grey", new Color(0.66f, 0.68f, 0.7f), 0.3f);
            Material equipment = GetMaterial("Equipment", new Color(0.55f, 0.58f, 0.6f), 0.5f);
            Material corridorWall = GetMaterial("Corridor Wall", new Color(0.38f, 0.38f, 0.36f), 0.15f);
            Material corridorFloor = GetMaterial("Corridor Floor", new Color(0.28f, 0.28f, 0.27f), 0.25f);
            Material blood = GetMaterial("Blood", new Color(0.28f, 0.01f, 0.01f), 0.75f);
            Material panelGlow = GetMaterial("Light Panel", new Color(0.95f, 0.97f, 1f), 0.5f, 1.5f);
            Material tubeGlow = GetMaterial("Light Tube", new Color(0.88f, 1f, 0.9f), 0.5f, 2f);
            Material playerMat = GetMaterial("Player", new Color(0.9f, 0.88f, 0.85f));
            Material scientistMat = GetMaterial("Scientist", new Color(0.75f, 0.86f, 0.92f));
            Material dark = GetMaterial("Dark", new Color(0.12f, 0.12f, 0.13f));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Indoors: no sun, no fog. Ambient is driven by Level1Sequence at runtime.
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.5f);

            // ---------------- Prep room: closed box, camera inside ----------------
            // Inside bounds x -8..4, height 4, depth z -11..4. Player walks on z = 0; camera sits at z -10.
            var prep = RoomShell(null, "Prep Room", new Vector3(-8f, 0f, -11f), new Vector3(4f, 4f, 4f),
                                 white, whiteFloor, white, Side.Right);
            Box(prep, "Entrance Door (came from)", new Vector3(-5.5f, 1.1f, 3.95f), new Vector3(1.3f, 2.2f, 0.1f), doorMat, false);
            Box(prep, "Staff Door (scientist exit)", new Vector3(1.5f, 1.1f, 3.95f), new Vector3(1.3f, 2.2f, 0.1f), doorMat, false);
            Box(prep, "X-ray Table", new Vector3(-2f, 0.45f, 2.2f), new Vector3(2.2f, 0.9f, 0.9f), equipment);
            Box(prep, "X-ray Arm", new Vector3(-2f, 3.2f, 2.2f), new Vector3(0.5f, 1.6f, 0.5f), equipment, false);
            Box(prep, "Lead Screen", new Vector3(-6.8f, 1f, 2.6f), new Vector3(0.1f, 2f, 1.6f), equipment);
            Box(prep, "Cabinet", new Vector3(3f, 0.9f, 3.5f), new Vector3(1.4f, 1.8f, 0.6f), white);

            var panelA = Box(prep, "Light Panel A", new Vector3(-4.5f, 3.97f, 1.2f), new Vector3(1.6f, 0.05f, 0.8f), panelGlow, false);
            var panelB = Box(prep, "Light Panel B", new Vector3(0.5f, 3.97f, 1.2f), new Vector3(1.6f, 0.05f, 0.8f), panelGlow, false);
            Color prepLightColor = new Color(0.95f, 0.98f, 1f);
            Light prepLightA = PointLight(prep, "Prep Light A", new Vector3(-4.5f, 3.6f, 1f), prepLightColor, 4f, 7f);
            Light prepLightB = PointLight(prep, "Prep Light B", new Vector3(0.5f, 3.6f, 1f), prepLightColor, 4f, 7f);

            // ---------------- Dividing wall (x 4..4.4) with the doorway ----------------
            // Full depth and full hall height, so it closes off both rooms.
            var divider = new GameObject("Dividing Wall").transform;
            Box(divider, "Front", new Vector3(4.2f, 4.5f, -6.2f), new Vector3(0.4f, 9.8f, 10.4f), white);
            Box(divider, "Above Door", new Vector3(4.2f, 5.9f, 0f), new Vector3(0.4f, 7f, 2f), white);
            Box(divider, "Back (door slides in here)", new Vector3(4.2f, 4.5f, 3.2f), new Vector3(0.4f, 9.8f, 4.4f), white);

            SlidingDoor door = BuildDoor(doorMat, blood);

            // ---------------- Hall: big, dark, ceiling out of view ----------------
            // Inside bounds x 4.4..30.4, height 9 (the camera never sees the ceiling), depth z -11..5.
            var hall = RoomShell(null, "Hall", new Vector3(4.4f, 0f, -11f), new Vector3(30.4f, 9f, 5f),
                                 corridorWall, corridorFloor, dark, Side.Left);
            Box(hall, "Pipe Low", new Vector3(17.4f, 2.6f, 4.85f), new Vector3(26f, 0.15f, 0.15f), dark, false);
            Box(hall, "Pipe High", new Vector3(17.4f, 3.1f, 4.85f), new Vector3(26f, 0.1f, 0.1f), dark, false);
            Box(hall, "Pillar 1", new Vector3(12f, 4.5f, 4.5f), new Vector3(0.8f, 9f, 0.8f), corridorWall);
            Box(hall, "Pillar 2", new Vector3(22f, 4.5f, 4.5f), new Vector3(0.8f, 9f, 0.8f), corridorWall);
            Box(hall, "Gurney", new Vector3(15f, 0.45f, 1.6f), new Vector3(2f, 0.9f, 0.7f), equipment);

            // Old tube lights hanging on cables from the (unseen) ceiling.
            var lights = new GameObject("Hall Lights").transform;
            float[] lightX = { 7f, 12.5f, 18.5f, 24.5f };
            var flickers = new FlickerLight[lightX.Length];
            for (int i = 0; i < lightX.Length; i++)
            {
                var tube = Box(lights, "Tube " + (i + 1), new Vector3(lightX[i], 4.2f, 0.5f), new Vector3(1.4f, 0.08f, 0.2f), tubeGlow, false);
                Box(lights, "Cable " + (i + 1), new Vector3(lightX[i], 6.62f, 0.5f), new Vector3(0.03f, 4.76f, 0.03f), dark, false);
                Light lamp = PointLight(lights, "Lamp " + (i + 1), new Vector3(lightX[i], 3.95f, 0.3f), new Color(0.85f, 1f, 0.88f), 4f, 8f);
                var flicker = lamp.gameObject.AddComponent<FlickerLight>();
                flicker.lamp = lamp;
                flicker.tube = tube.GetComponent<Renderer>();
                flicker.faulty = i == 2;
                flickers[i] = flicker;
            }

            // Blood on the hall floor (flat boxes for now; decals later)
            var bloodRoot = new GameObject("Blood").transform;
            Box(bloodRoot, "Pool by Door", new Vector3(7.5f, 0.005f, 0.2f), new Vector3(1.6f, 0.01f, 1.2f), blood, false);
            Box(bloodRoot, "Drag 1", new Vector3(9.2f, 0.005f, -0.4f), new Vector3(2.5f, 0.01f, 0.4f), blood, false);
            Box(bloodRoot, "Pool 2", new Vector3(11.5f, 0.005f, 0.8f), new Vector3(1f, 0.01f, 0.9f), blood, false);
            Box(bloodRoot, "Drag 2", new Vector3(14f, 0.005f, -0.2f), new Vector3(3f, 0.01f, 0.35f), blood, false);
            Box(bloodRoot, "Pool 3", new Vector3(16.5f, 0.005f, 0.5f), new Vector3(0.8f, 0.01f, 0.7f), blood, false);
            Box(bloodRoot, "Pool 4", new Vector3(19.5f, 0.005f, 0f), new Vector3(1.4f, 0.01f, 1f), blood, false);

            // ---------------- Characters ----------------
            Transform cameraTarget = CreatePlayer(new Vector3(-6.5f, 0f, 0f), playerMat, dark, out PlaceholderPlayer player);
            player.transform.rotation = Quaternion.LookRotation(Vector3.right);

            var scientist = new GameObject("Scientist").transform;
            scientist.position = new Vector3(-0.5f, 0f, 0.9f);
            scientist.rotation = Quaternion.LookRotation(Vector3.left);
            Capsule(scientist, "Body", new Vector3(0f, 0.9f, 0f), scientistMat);
            var sciFacing = Box(scientist, "Facing", Vector3.zero, new Vector3(0.2f, 0.12f, 0.2f), dark, false);
            sciFacing.transform.localPosition = new Vector3(0f, 1.45f, 0.3f);

            var pathRoot = new GameObject("Scientist Exit Path").transform;
            var p1 = new GameObject("1").transform; p1.SetParent(pathRoot); p1.position = new Vector3(1.5f, 0f, 0.9f);
            var p2 = new GameObject("2 (door)").transform; p2.SetParent(pathRoot); p2.position = new Vector3(1.5f, 0f, 3.6f);

            // ---------------- Camera ----------------
            SideCamera side = CreateCamera(cameraTarget, Color.black);
            var zones = new GameObject("Camera Zones").transform;
            CameraZone prepZone = Zone(zones, "Prep Room (Fixed, slight drift)", CameraZone.Mode.FixedShot,
                new Vector3(-1.8f, 2f, 0f), new Vector3(12.4f, 5f, 8f), // reaches the hall zone, no gap in the doorway
                new Vector3(0f, 0.8f, -10f), 6f, 40f);
            prepZone.horizontalFollow = 0.15f; // about +/- 1 m of drift across the room
            CameraZone hallZone = Zone(zones, "Hall (Lock Height)", CameraZone.Mode.LockHeight,
                new Vector3(17.4f, 1.6f, 0f), new Vector3(26f, 4f, 8f),
                new Vector3(0f, 1f, -9.5f), 7f, 37f);
            // The camera stops with the dividing wall at the left edge of the screen (and the end wall at the right),
            // easing to a stop and back into motion.
            hallZone.clampLeft = true;
            hallZone.leftEdgeX = 4.4f;
            hallZone.clampRight = true;
            hallZone.rightEdgeX = 30.4f;

            // ---------------- Story ----------------
            var seq = new GameObject("Level 1 Sequence").AddComponent<Level1Sequence>();
            seq.player = player;
            seq.corridorDoor = door;
            seq.scientist = scientist;
            seq.scientistPath = new[] { p1, p2 };
            seq.prepLights = new[] { prepLightA, prepLightB };
            seq.prepLightPanels = new[] { panelA.GetComponent<Renderer>(), panelB.GetComponent<Renderer>() };
            seq.corridorLights = flickers;
            seq.closeTriggerX = 6f;

            side.Snap();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = seq.gameObject;
            Debug.Log("Level 1 blockout built: " + ScenePath + ". Press Play. Enter skips the placeholder dialogue.");
        }

        static SlidingDoor BuildDoor(Material doorMat, Material blood)
        {
            var root = new GameObject("Corridor Door");
            root.transform.position = new Vector3(4.2f, 0f, 0f);
            var door = root.AddComponent<SlidingDoor>();

            var panel = new GameObject("Panel").transform;
            panel.SetParent(root.transform, false);
            panel.localPosition = new Vector3(0f, 1.2f, 0f);
            var col = panel.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.2f, 2.4f, 2f);
            var rb = panel.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true; // a moving wall the player can't push

            var mesh = Box(panel, "Mesh", Vector3.zero, new Vector3(0.2f, 2.4f, 2f), doorMat, false);
            mesh.transform.localPosition = Vector3.zero;

            // Blood on the corridor side (+X face). Children of the panel, so it slides with the door.
            Vector3[] pos = { new Vector3(0.105f, -0.2f, -0.3f), new Vector3(0.105f, 0.3f, 0.4f), new Vector3(0.105f, -0.5f, 0.1f) };
            Vector3[] size = { new Vector3(0.01f, 0.9f, 0.5f), new Vector3(0.01f, 0.25f, 0.2f), new Vector3(0.01f, 1f, 0.08f) };
            string[] names = { "Smear", "Hand", "Drip" };
            for (int i = 0; i < pos.Length; i++)
            {
                var b = Box(panel, "Blood " + names[i], Vector3.zero, size[i], blood, false);
                b.transform.localPosition = pos[i];
            }

            door.panel = panel;
            door.openOffset = new Vector3(0f, 0f, 2.2f);
            door.moveTime = 1.5f;
            return door;
        }
    }
}
