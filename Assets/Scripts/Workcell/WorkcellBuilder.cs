using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell
{
    /// <summary>
    /// Builds the complete workstation: ABB GoFa (from the supplied CAD meshes), gripper, conveyor, pickup sensor,
    /// pallet station, four-sided safety cage with gate, tower light, operator console, lighting and camera.
    /// All layout numbers come from CellLayout so the Unity scene and the kinematics tests agree.
    /// </summary>
    public static class WorkcellBuilder
    {
        // --- layout (world, metres) ---
        const float BX = (float)CellLayout.BeltX, TopY = (float)CellLayout.BeltTopY;
        const float ZEnd = (float)CellLayout.BeltZEnd, ZStart = (float)CellLayout.BeltZStart, BW = (float)CellLayout.BeltWidth;
        const float CageX0 = -1.10f, CageX1 = 1.50f, CageZ0 = -1.30f, CageZ1 = 1.50f, CageH = 2.0f;

        static Mesh cubeMesh, cylMesh, quadMesh;
        static Material yellow, orange, steel, darkSteel, alu;

        // ------------------------------------------------------------------ primitive helpers
        static void CacheMeshes()
        {
            GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cube); cubeMesh = t.GetComponent<MeshFilter>().sharedMesh;
            #if UNITY_EDITOR
            Object.DestroyImmediate(t);
#else
            Object.Destroy(t);
#endif
            t = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cylMesh = t.GetComponent<MeshFilter>().sharedMesh;
            #if UNITY_EDITOR
            Object.DestroyImmediate(t);
#else
            Object.Destroy(t);
#endif
            t = GameObject.CreatePrimitive(PrimitiveType.Quad); quadMesh = t.GetComponent<MeshFilter>().sharedMesh;
            #if UNITY_EDITOR
            Object.DestroyImmediate(t);
#else
            Object.Destroy(t);
#endif
        }

        static GameObject Make(string name, Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collider = false)
        {
            GameObject go = Make(name, parent, cubeMesh, pos, size, Quaternion.identity, m);
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }

        /// <summary>Cylinder along local axis 'axis' (0=X,1=Y,2=Z).</summary>
        static GameObject Cyl(string name, Transform parent, Vector3 pos, float radius, float length, int axis, Material m)
        {
            Quaternion r = axis == 0 ? Quaternion.Euler(0, 0, 90) : axis == 2 ? Quaternion.Euler(90, 0, 0) : Quaternion.identity;
            return Make(name, parent, cylMesh, pos, new Vector3(radius * 2f, length * 0.5f, radius * 2f), r, m);
        }

        static Transform Empty(string name, Transform parent, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            return go.transform;
        }

        static Vector3 V(Vec3 v) { return new Vector3((float)v.X, (float)v.Y, (float)v.Z); }

        // ------------------------------------------------------------------ entry point
        public static void Build(Transform root)
        {
            CacheMeshes();
            yellow = MaterialLibrary.Lit(new Color(0.95f, 0.74f, 0.05f), 0.2f, 0.5f);
            orange = MaterialLibrary.Lit(new Color(0.95f, 0.42f, 0.08f), 0.2f, 0.5f);
            steel = MaterialLibrary.Lit(new Color(0.55f, 0.57f, 0.6f), 0.7f, 0.55f);
            darkSteel = MaterialLibrary.Lit(new Color(0.18f, 0.19f, 0.21f), 0.5f, 0.45f);
            alu = MaterialLibrary.Lit(new Color(0.75f, 0.77f, 0.8f), 0.8f, 0.6f);

            WorkcellStatus status = root.gameObject.AddComponent<WorkcellStatus>();
            Transform world = Empty("Workcell", root, Vector3.zero);

            Camera cam = BuildEnvironment(world);
            RobotJointController robot; RobotInverseKinematics ik; GripperController gripper;
            BuildRobot(world, out robot, out ik, out gripper);

            ConveyorController conveyor; PickupSensor sensor; ObjectSpawner spawner;
            BuildConveyor(world, out conveyor, out sensor, out spawner);
            PlacementStation station = BuildPlacement(world);
            BuildCage(world);

            PickPlaceController pp = root.gameObject.AddComponent<PickPlaceController>();
            pp.robot = robot; pp.ik = ik; pp.gripper = gripper; pp.conveyor = conveyor; pp.spawner = spawner;
            pp.sensor = sensor; pp.station = station; pp.status = status;

            HudOverlay hud = root.gameObject.AddComponent<HudOverlay>();
            hud.controller = pp; hud.status = status; hud.robot = robot;

            CameraController cc = cam.gameObject.AddComponent<CameraController>();
            cc.cam = cam;

            Physics.gravity = new Vector3(0, -9.81f, 0);
            Time.fixedDeltaTime = 0.01f;
            Application.targetFrameRate = 60;
        }

        // ------------------------------------------------------------------ environment
        static Camera BuildEnvironment(Transform parent)
        {
            // floor
            Material floorMat = MaterialLibrary.Textured(MaterialLibrary.Tex("floor_concrete"), new Vector2(8, 8), Color.white, 0f, 0.25f);
            Box("Floor", parent, new Vector3(0, -0.05f, 0), new Vector3(24, 0.1f, 24), floorMat, true);

            // painted safety-zone tape around the cell (gap where the conveyor passes)
            Material tape = MaterialLibrary.Lit(new Color(0.95f, 0.78f, 0.05f), 0f, 0.3f);
            float tx0 = CageX0 - 0.35f, tx1 = CageX1 + 0.35f, tz0 = CageZ0 - 0.25f, tz1 = CageZ1 + 0.35f;
            Box("TapeFront", parent, new Vector3((tx0 + tx1) / 2, 0.002f, tz0), new Vector3(tx1 - tx0, 0.004f, 0.08f), tape);
            Box("TapeLeft", parent, new Vector3(tx0, 0.002f, (tz0 + tz1) / 2), new Vector3(0.08f, 0.004f, tz1 - tz0), tape);
            Box("TapeRight", parent, new Vector3(tx1, 0.002f, (tz0 + tz1) / 2), new Vector3(0.08f, 0.004f, tz1 - tz0), tape);
            float gapA = BX - 0.45f, gapB = BX + 0.45f;
            Box("TapeBackL", parent, new Vector3((tx0 + gapA) / 2, 0.002f, tz1), new Vector3(gapA - tx0, 0.004f, 0.08f), tape);
            Box("TapeBackR", parent, new Vector3((gapB + tx1) / 2, 0.002f, tz1), new Vector3(tx1 - gapB, 0.004f, 0.08f), tape);

            // lighting
            GameObject sun = new GameObject("Sun");
            sun.transform.SetParent(parent, false);
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            Light l = sun.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 0.95f; l.color = new Color(1f, 0.97f, 0.92f);
            l.shadows = LightShadows.Soft; l.shadowStrength = 0.8f;
            Vector3[] pts = { new Vector3(-0.2f, 3.6f, -0.3f), new Vector3(1.0f, 3.6f, 1.2f), new Vector3(0.6f, 3.4f, -1.6f) };
            for (int i = 0; i < pts.Length; i++)
            {
                GameObject pl = new GameObject("FactoryLight" + (i + 1));
                pl.transform.SetParent(parent, false); pl.transform.position = pts[i];
                Light p = pl.AddComponent<Light>();
                p.type = LightType.Point; p.range = 7f; p.intensity = 0.7f; p.color = new Color(1f, 0.96f, 0.9f); p.shadows = LightShadows.None;
            }
            Shader skySh = Shader.Find("Skybox/Procedural");
            if (skySh != null)
            {
                Material sky = new Material(skySh);
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 0.85f);
                RenderSettings.skybox = sky;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1f;
                DynamicGI.UpdateEnvironment();
            }
            else
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.52f);
            }

            // camera
            Camera existing = Camera.main;
            GameObject cg = existing != null ? existing.gameObject : new GameObject("Main Camera");
            if (existing == null) { cg.tag = "MainCamera"; cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); }
            Camera cam = cg.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.17f, 0.19f, 0.22f);
            cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100f;
            return cam;
        }

        // ------------------------------------------------------------------ robot
        static void BuildRobot(Transform parent, out RobotJointController robot, out RobotInverseKinematics ik, out GripperController gripper)
        {
            Transform cellBase = Empty("ABB_GoFa_CRB15000_10kg", parent, new Vector3(0, (float)CellLayout.RobotBaseY, 0));
            Box("RobotBasePlate", parent, new Vector3(0, 0.01f, 0), new Vector3(0.46f, 0.02f, 0.46f), darkSteel, true);

            Transform[] link = new Transform[7];
            for (int i = 0; i < 7; i++)
            {
                string name = "LINK0" + i;
                Transform p = i == 0 ? cellBase : link[i - 1];
                Vector3 local = Vector3.zero;
                if (i >= 2) local = V(GoFaModel.Pivot[i - 1] - GoFaModel.Pivot[i - 2]);
                link[i] = Empty(name, p, local);
                Mesh m = GoFaMeshLoader.Load(name);
                if (m != null)
                {
                    Color c = GoFaMeshLoader.LinkColor(name, Color.gray);
                    Material mat = MaterialLibrary.Lit(c, 0.15f, 0.55f);
                    link[i].gameObject.AddComponent<MeshFilter>().sharedMesh = m;
                    link[i].gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
                }
            }

            robot = cellBase.gameObject.AddComponent<RobotJointController>();
            for (int j = 0; j < 6; j++) robot.joints[j] = link[j + 1];

            // ---- parallel-jaw gripper on the flange of LINK06 (tool axis = local +X, jaw axis = local Z)
            Transform l6 = link[6];
            float fl = (float)GoFaModel.FlangeOffset;
            Material gripMat = MaterialLibrary.Lit(new Color(0.12f, 0.13f, 0.15f), 0.6f, 0.5f);
            Material padMat = MaterialLibrary.Lit(new Color(0.9f, 0.45f, 0.1f), 0f, 0.3f);
            Cyl("GripperAdapter", l6, new Vector3(fl + 0.007f, 0, 0), 0.045f, 0.014f, 0, steel);
            Box("GripperBody", l6, new Vector3(fl + 0.044f, 0, 0), new Vector3(0.060f, 0.070f, 0.150f), gripMat);
            Box("GripperRail", l6, new Vector3(fl + 0.080f, 0, 0), new Vector3(0.012f, 0.040f, 0.140f), steel);

            Transform tcp = Empty("TCP", l6, new Vector3((float)CellLayout.TcpOffset, 0, 0));
            GripperController g = l6.gameObject.AddComponent<GripperController>();
            float fingerLen = 0.086f, rootX = fl + 0.074f;
            Transform fa = FingerOf("FingerA", l6, rootX + fingerLen / 2, fingerLen, padMat, gripMat);
            Transform fb = FingerOf("FingerB", l6, rootX + fingerLen / 2, fingerLen, padMat, gripMat);
            g.fingerA = fa; g.fingerB = fb; g.tcp = tcp; g.fingerThickness = 0.012f;
            g.SetOpenImmediate();
            gripper = g;
            robot.tcp = tcp;

            ik = cellBase.gameObject.AddComponent<RobotInverseKinematics>();
            ik.robotBase = cellBase;
        }

        static Transform FingerOf(string name, Transform parent, float centerX, float length, Material pad, Material body)
        {
            GameObject f = Box(name, parent, new Vector3(centerX, 0, 0), new Vector3(length, 0.030f, 0.012f), body, true);
            Rigidbody rb = f.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            return f.transform;
        }

        // ------------------------------------------------------------------ conveyor
        static void BuildConveyor(Transform parent, out ConveyorController conveyor, out PickupSensor sensor, out ObjectSpawner spawner)
        {
            Transform c = Empty("Conveyor", parent, Vector3.zero);
            float len = ZStart - ZEnd, cz = (ZStart + ZEnd) / 2;
            Box("BeltBed", c, new Vector3(BX, TopY - 0.03f, cz), new Vector3(BW, 0.06f, len), darkSteel, true);

            Material beltMat = MaterialLibrary.Textured(MaterialLibrary.Tex("belt"), new Vector2(1, len * 3.3f), Color.white, 0f, 0.15f);
            GameObject belt = Make("BeltSurface", c, quadMesh, new Vector3(BX, TopY + 0.0005f, cz), new Vector3(BW, len, 1), Quaternion.Euler(90, 0, 0), beltMat);

            Box("FrameL", c, new Vector3(BX - BW / 2 - 0.02f, TopY - 0.06f, cz), new Vector3(0.04f, 0.12f, len), alu);
            Box("FrameR", c, new Vector3(BX + BW / 2 + 0.02f, TopY - 0.06f, cz), new Vector3(0.04f, 0.12f, len), alu);
            Box("GuideRailL", c, new Vector3(BX - 0.17f, TopY + 0.015f, cz), new Vector3(0.02f, 0.03f, len), steel);
            Box("GuideRailR", c, new Vector3(BX + 0.17f, TopY + 0.015f, cz), new Vector3(0.02f, 0.03f, len), steel);

            float[] legZ = { 0.45f, 1.2f, 1.95f, 2.7f };
            float legH = TopY - 0.12f;
            for (int i = 0; i < legZ.Length; i++)
            {
                Box("LegL" + i, c, new Vector3(BX - 0.20f, legH / 2, legZ[i]), new Vector3(0.05f, legH, 0.05f), alu);
                Box("LegR" + i, c, new Vector3(BX + 0.20f, legH / 2, legZ[i]), new Vector3(0.05f, legH, 0.05f), alu);
                Box("Cross" + i, c, new Vector3(BX, 0.22f, legZ[i]), new Vector3(0.40f, 0.03f, 0.03f), alu);
                Box("FootL" + i, c, new Vector3(BX - 0.20f, 0.01f, legZ[i]), new Vector3(0.09f, 0.02f, 0.09f), darkSteel);
                Box("FootR" + i, c, new Vector3(BX + 0.20f, 0.01f, legZ[i]), new Vector3(0.09f, 0.02f, 0.09f), darkSteel);
            }

            // end rollers (rotate while running)
            Transform r0 = Empty("RollerEnd", c, new Vector3(BX, TopY - 0.045f, ZEnd + 0.01f));
            Cyl("Cyl", r0, Vector3.zero, 0.045f, BW + 0.02f, 0, steel);
            Box("Mark", r0, new Vector3(0, 0.045f, 0), new Vector3(BW + 0.022f, 0.004f, 0.012f), yellow);
            Transform r1 = Empty("RollerStart", c, new Vector3(BX, TopY - 0.045f, ZStart - 0.01f));
            Cyl("Cyl", r1, Vector3.zero, 0.045f, BW + 0.02f, 0, steel);
            Box("Mark", r1, new Vector3(0, 0.045f, 0), new Vector3(BW + 0.022f, 0.004f, 0.012f), yellow);

            Box("EndStop", c, new Vector3(BX, TopY + 0.04f, ZEnd - 0.015f), new Vector3(BW, 0.08f, 0.02f), orange, true);
            Box("DriveMotor", c, new Vector3(BX + 0.32f, 0.34f, ZStart - 0.15f), new Vector3(0.16f, 0.20f, 0.30f), MaterialLibrary.Lit(new Color(0.1f, 0.3f, 0.6f), 0.4f, 0.5f));
            // feeder guides where parts enter the belt
            Box("FeederL", c, new Vector3(BX - 0.19f, TopY + 0.08f, ZStart - 0.15f), new Vector3(0.02f, 0.16f, 0.3f), yellow);
            Box("FeederR", c, new Vector3(BX + 0.19f, TopY + 0.08f, ZStart - 0.15f), new Vector3(0.02f, 0.16f, 0.3f), yellow);

            conveyor = c.gameObject.AddComponent<ConveyorController>();
            conveyor.beltRenderer = belt.GetComponent<Renderer>();
            conveyor.rollers = new[] { r0, r1 };
            conveyor.direction = new Vector3(0, 0, -1);

            // pickup photo-eye posts + trigger zone
            float pz = (float)CellLayout.PickZ;
            Box("EyePostL", c, new Vector3(BX - 0.235f, TopY + 0.04f, pz), new Vector3(0.03f, 0.09f, 0.03f), darkSteel);
            GameObject rx = Box("EyePostR", c, new Vector3(BX + 0.235f, TopY + 0.04f, pz), new Vector3(0.03f, 0.09f, 0.03f), darkSteel);
            GameObject led = Make("EyeLED", rx.transform, cubeMesh, new Vector3(-0.5f, 0.3f, 0), new Vector3(0.3f, 0.2f, 0.3f), Quaternion.identity,
                                  MaterialLibrary.Emissive(Color.green, Color.green * 2f));
            GameObject zone = new GameObject("PickupSensor");
            zone.transform.SetParent(c, false);
            zone.transform.position = new Vector3(BX, TopY + 0.1f, pz + 0.04f);
            BoxCollider bc = zone.AddComponent<BoxCollider>(); bc.size = new Vector3(BW - 0.06f, 0.2f, 0.32f); bc.isTrigger = true;
            sensor = zone.AddComponent<PickupSensor>();
            sensor.pickPoint = V(CellLayout.PickCenter);
            sensor.indicator = led.GetComponent<Renderer>();

            GameObject sp = new GameObject("PartSpawner");
            sp.transform.SetParent(c, false);
            spawner = sp.AddComponent<ObjectSpawner>();
            spawner.conveyor = conveyor;
            spawner.spawnPoint = new Vector3(BX, TopY + 0.03f, ZStart - 0.2f);
            spawner.cubeSize = (float)CellLayout.CubeSize;
        }

        // ------------------------------------------------------------------ placement station
        static PlacementStation BuildPlacement(Transform parent)
        {
            Transform t = Empty("PlacementStation", parent, Vector3.zero);
            float px = (float)CellLayout.PalletX, pz = (float)CellLayout.PalletZ, top = (float)CellLayout.PalletTopY;
            Box("TableTop", t, new Vector3(px, top - 0.015f, pz), new Vector3(0.46f, 0.03f, 0.46f), steel, true);
            Box("TableShelf", t, new Vector3(px, 0.15f, pz), new Vector3(0.40f, 0.02f, 0.40f), alu);
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    Box("TableLeg", t, new Vector3(px + ix * 0.20f, (top - 0.03f) / 2, pz + iz * 0.20f), new Vector3(0.04f, top - 0.03f, 0.04f), alu);
            Material mark = MaterialLibrary.Lit(new Color(0.95f, 0.95f, 0.9f), 0f, 0.3f);
            for (int c = 0; c < 9; c++)
            {
                Vec3 cp = CellLayout.PlaceCenter(c);
                Box("Cell" + c, t, new Vector3((float)cp.X, top + 0.001f, (float)cp.Z), new Vector3(0.078f, 0.002f, 0.078f), mark);
            }
            return t.gameObject.AddComponent<PlacementStation>();
        }

        // ------------------------------------------------------------------ safety cage
        static void Post(Transform p, float x, float z)
        {
            Box("Post", p, new Vector3(x, CageH / 2, z), new Vector3(0.06f, CageH, 0.06f), yellow, true);
        }

        /// <summary>Mesh panel between two points on a wall (axis-aligned), from yBot to yTop, with frame + kick plate.</summary>
        static void Panel(Transform p, bool alongX, float fixedCoord, float a, float b, float yBot, float yTop, Material frame, bool kick)
        {
            float w = Mathf.Abs(b - a), h = yTop - yBot, mid = (a + b) / 2, cy = (yBot + yTop) / 2;
            Transform t = Empty("Panel", p, alongX ? new Vector3(mid, cy, fixedCoord) : new Vector3(fixedCoord, cy, mid));
            t.localRotation = alongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
            Material mesh = MaterialLibrary.Cutout(MaterialLibrary.Tex("mesh_fence"), new Vector2(w / 0.1f, h / 0.1f));
            Make("MeshA", t, quadMesh, Vector3.zero, new Vector3(w, h, 1), Quaternion.identity, mesh);
            Make("MeshB", t, quadMesh, new Vector3(0, 0, 0.002f), new Vector3(w, h, 1), Quaternion.Euler(0, 180, 0), mesh);
            Box("RailTop", t, new Vector3(0, h / 2 - 0.02f, 0), new Vector3(w, 0.04f, 0.04f), frame);
            Box("RailBot", t, new Vector3(0, -h / 2 + 0.02f, 0), new Vector3(w, 0.04f, 0.04f), frame);
            Box("RailMid", t, new Vector3(0, 0, 0), new Vector3(w, 0.025f, 0.03f), frame);
            if (kick) Box("KickPlate", t, new Vector3(0, -h / 2 + 0.07f, 0), new Vector3(w, 0.1f, 0.02f), frame);
        }

        static void BuildCage(Transform parent)
        {
            Transform c = Empty("SafetyCage", parent, Vector3.zero);
            float yb = 0.02f, yt = 1.97f;

            // ---- posts
            float[] frontX = { CageX0, -0.30f, 0.20f, 0.70f, CageX1 };
            foreach (float x in frontX) Post(c, x, CageZ0);
            float[] backX = { CageX0, -0.37f, BX - 0.26f, BX + 0.26f, CageX1 };
            foreach (float x in backX) Post(c, x, CageZ1);
            float zStep = (CageZ1 - CageZ0) / 3f;
            for (int i = 1; i < 3; i++) { Post(c, CageX0, CageZ0 + zStep * i); Post(c, CageX1, CageZ0 + zStep * i); }

            // ---- front: fixed panels + double gate
            Panel(c, true, CageZ0, CageX0, -0.30f, yb, yt, yellow, true);
            Panel(c, true, CageZ0, 0.70f, CageX1, yb, yt, yellow, true);
            BuildGate(c);

            // ---- back: opening for the conveyor (header panel only above 1.0 m)
            Panel(c, true, CageZ1, CageX0, -0.37f, yb, yt, yellow, true);
            Panel(c, true, CageZ1, -0.37f, BX - 0.26f, yb, yt, yellow, true);
            Panel(c, true, CageZ1, BX - 0.26f, BX + 0.26f, 1.0f, yt, yellow, false);
            Panel(c, true, CageZ1, BX + 0.26f, CageX1, yb, yt, yellow, true);

            // ---- left / right
            for (int i = 0; i < 3; i++)
            {
                float za = CageZ0 + zStep * i, zb = CageZ0 + zStep * (i + 1);
                Panel(c, false, CageX0, za, zb, yb, yt, yellow, true);
                Panel(c, false, CageX1, za, zb, yb, yt, yellow, true);
            }

            // hazard plate over the conveyor opening and warning sign on the front
            Material hz = MaterialLibrary.Textured(MaterialLibrary.Tex("hazard"), new Vector2(4, 0.5f), Color.white, 0f, 0.3f);
            Box("OpeningHazard", c, new Vector3(BX, 0.98f, CageZ1 + 0.03f), new Vector3(0.52f, 0.04f, 0.02f), hz);
            Box("WarningSign", c, new Vector3(CageX0 + 0.5f, 1.55f, CageZ0 - 0.03f), new Vector3(0.40f, 0.20f, 0.01f), hz);
        }

        static void BuildGate(Transform c)
        {
            float yb = 0.02f, yt = 1.97f;
            // two leaves meeting at x = 0.20
            Panel(c, true, CageZ0 - 0.01f, -0.29f, 0.195f, yb + 0.03f, yt - 0.03f, orange, true);
            Panel(c, true, CageZ0 - 0.01f, 0.205f, 0.69f, yb + 0.03f, yt - 0.03f, orange, true);
            Material handle = MaterialLibrary.Lit(new Color(0.1f, 0.1f, 0.1f), 0.6f, 0.5f);
            Box("HandleL", c, new Vector3(0.14f, 1.0f, CageZ0 - 0.05f), new Vector3(0.025f, 0.22f, 0.025f), handle);
            Box("HandleR", c, new Vector3(0.26f, 1.0f, CageZ0 - 0.05f), new Vector3(0.025f, 0.22f, 0.025f), handle);
            Box("Hinge1", c, new Vector3(-0.30f, 0.45f, CageZ0 - 0.04f), new Vector3(0.04f, 0.12f, 0.03f), handle);
            Box("Hinge2", c, new Vector3(-0.30f, 1.45f, CageZ0 - 0.04f), new Vector3(0.04f, 0.12f, 0.03f), handle);
            Box("Hinge3", c, new Vector3(0.70f, 0.45f, CageZ0 - 0.04f), new Vector3(0.04f, 0.12f, 0.03f), handle);
            Box("Hinge4", c, new Vector3(0.70f, 1.45f, CageZ0 - 0.04f), new Vector3(0.04f, 0.12f, 0.03f), handle);
            // door interlock switch (yellow safety switch)
            Box("InterlockSwitch", c, new Vector3(0.20f, 1.28f, CageZ0 - 0.045f), new Vector3(0.07f, 0.12f, 0.04f), yellow);
            Box("InterlockLED", c, new Vector3(0.20f, 1.28f, CageZ0 - 0.068f), new Vector3(0.02f, 0.02f, 0.006f), MaterialLibrary.Emissive(Color.green, Color.green * 2f));
        }

        // ------------------------------------------------------------------ tower light
        static void BuildTowerLight(Transform parent, WorkcellStatus status)
        {
            Transform t = Empty("TowerLight", parent, new Vector3(CageX1 - 0.15f, CageH, CageZ0 + 0.15f));
            Box("Base", t, new Vector3(0, 0.015f, 0), new Vector3(0.12f, 0.03f, 0.12f), darkSteel);
            Cyl("Pole", t, new Vector3(0, 0.07f, 0), 0.012f, 0.08f, 1, steel);
            TowerLightController tl = t.gameObject.AddComponent<TowerLightController>();
            tl.status = status;
            Renderer g, y, r; Light lg, ly, lr;
            Lamp(t, "Green", 0.15f, new Color(0.1f, 1f, 0.2f), out g, out lg);
            Lamp(t, "Yellow", 0.225f, new Color(1f, 0.75f, 0.05f), out y, out ly);
            Lamp(t, "Red", 0.30f, new Color(1f, 0.1f, 0.08f), out r, out lr);
            Cyl("Cap", t, new Vector3(0, 0.352f, 0), 0.040f, 0.014f, 1, darkSteel);
            tl.greenLamp = g; tl.yellowLamp = y; tl.redLamp = r;
            tl.greenLight = lg; tl.yellowLight = ly; tl.redLight = lr;
        }

        static void Lamp(Transform t, string name, float y, Color col, out Renderer rend, out Light light)
        {
            GameObject lamp = Cyl("Lamp" + name, t, new Vector3(0, y, 0), 0.045f, 0.07f, 1, MaterialLibrary.Emissive(col * 0.2f, Color.black));
            rend = lamp.GetComponent<Renderer>();
            GameObject lg = new GameObject("Light" + name);
            lg.transform.SetParent(t, false); lg.transform.localPosition = new Vector3(0, y, 0);
            light = lg.AddComponent<Light>();
            light.type = LightType.Point; light.range = 1.6f; light.intensity = 1.2f; light.color = col; light.shadows = LightShadows.None;
            light.enabled = false;
        }

        // ------------------------------------------------------------------ operator console
        static OperatorConsole BuildConsole(Transform parent, WorkcellStatus status, Camera cam)
        {
            Transform t = Empty("OperatorConsole", parent, new Vector3(1.15f, 0, -1.95f));
            Material body = MaterialLibrary.Lit(new Color(0.78f, 0.8f, 0.83f), 0.4f, 0.5f);
            Box("Pedestal", t, new Vector3(0, 0.40f, 0), new Vector3(0.64f, 0.80f, 0.42f), body, true);
            Box("Foot", t, new Vector3(0, 0.02f, 0), new Vector3(0.70f, 0.04f, 0.48f), darkSteel);

            // sloped button panel (normal tilted towards -Z, the operator side)
            Transform panel = Empty("ButtonPanel", t, new Vector3(0, 0.88f, -0.04f));
            panel.localRotation = Quaternion.Euler(-25f, 0, 0);
            Box("PanelPlate", panel, Vector3.zero, new Vector3(0.64f, 0.04f, 0.34f), darkSteel, true);

            OperatorConsole oc = t.gameObject.AddComponent<OperatorConsole>();
            oc.viewCamera = cam; oc.status = status;
            oc.startButton = MakeButton(panel, "START", -0.225f, new Color(0.1f, 0.85f, 0.2f));
            oc.stopButton = MakeButton(panel, "STOP", -0.075f, new Color(0.95f, 0.15f, 0.1f));
            oc.resetButton = MakeButton(panel, "RESET", 0.075f, new Color(0.2f, 0.45f, 1f));
            oc.homeButton = MakeButton(panel, "HOME", 0.225f, new Color(0.95f, 0.8f, 0.1f));

            // status display on a tilted head
            Transform head = Empty("Display", t, new Vector3(0, 1.17f, 0.06f));
            head.localRotation = Quaternion.Euler(-12f, 0, 0);
            Box("Housing", head, Vector3.zero, new Vector3(0.64f, 0.30f, 0.06f), darkSteel, true);
            Box("Screen", head, new Vector3(0, 0, -0.031f), new Vector3(0.60f, 0.26f, 0.004f), MaterialLibrary.Lit(new Color(0.02f, 0.05f, 0.06f), 0.1f, 0.9f));
            oc.display = MakeText("StatusText", head, new Vector3(-0.28f, 0.10f, -0.036f), Quaternion.identity, 0.0036f, new Color(0.7f, 1f, 0.85f), TextAnchor.UpperLeft);
            return oc;
        }

        static ConsoleButton MakeButton(Transform panel, string label, float x, Color col)
        {
            Transform b = Empty("Button_" + label, panel, new Vector3(x, 0.02f, 0.02f));
            Cyl("Ring", b, Vector3.zero, 0.042f, 0.012f, 1, darkSteel);
            GameObject cap = Cyl("Cap", b, new Vector3(0, 0.012f, 0), 0.034f, 0.018f, 1, MaterialLibrary.Emissive(col * 0.6f, col * 0.35f));
            BoxCollider bc = b.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.012f, 0); bc.size = new Vector3(0.09f, 0.05f, 0.09f);
            ConsoleButton cb = b.gameObject.AddComponent<ConsoleButton>();
            cb.label = label; cb.cap = cap.transform; cb.capRenderer = cap.GetComponent<Renderer>(); cb.color = col;
            TextMesh tm = MakeText("Label", panel, new Vector3(x, 0.0215f, -0.075f), Quaternion.Euler(90, 0, 0), 0.0030f, Color.white, TextAnchor.MiddleCenter);
            tm.text = label;
            return cb;
        }

        static TextMesh MakeText(string name, Transform parent, Vector3 pos, Quaternion rot, float charSize, Color col, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot;
            TextMesh tm = go.AddComponent<TextMesh>();
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 32);
            tm.font = f; tm.fontSize = 64; tm.characterSize = charSize; tm.anchor = anchor;
            tm.color = col; tm.richText = true; tm.text = "";
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && f != null) mr.sharedMaterial = f.material;
            return tm;
        }
    }
}
