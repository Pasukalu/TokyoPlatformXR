using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Koenji.Editor
{
    // V3.6 中央线快速 E233 系 0 番台（12 辆编组）：
    // - 真正带纵深的站台侧开门车厢内饰（凹陷门厅、天花暖白灯带、双联トレインチャンネル路线屏、
    //   中吊り吊挂广告、双排白色三角形つり革吊环、拉丝不锈钢手すり立柱、酒红绒面座椅与袖仕切り隔板、黄色防滑踏板）
    // - 立体 E233 车头/车尾（阶梯斜切前脸、深色风挡雨刮器、双 HID 前照灯/尾灯、快速东京 LED 方向幕、
    //   密着连结器、下部排障裙板スカート、车顶空调机组百叶与单臂受电弓パンタグラフ、双转向架轮对）
    // - 配合 V3.6 Car.shader 的 Alpha 材质通道（不锈钢拉丝 / 涂装织物 / UV 隔热玻璃 / 车厢内壁 / 真实自发光）
    static class Rapid
    {
        static Color Paint(string hex, float a = 0.96f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c = c.linear;
            c.a = a;
            return c;
        }

        static Mesh BuildMesh(string assetPath, string meshName, System.Action<System.Action<Color, float, float, float, float, float, float>> build)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing) AssetDatabase.DeleteAsset(assetPath);
            var verts = new List<Vector3>();
            var inds = new List<int>();
            var cols = new List<Color32>();
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var points = cube.vertices;
            var triangles = cube.triangles;

            void B(Color c, float x, float y, float z, float w, float h, float d)
            {
                int start = verts.Count;
                Color32 c32 = c;
                for (int i = 0; i < points.Length; i++)
                {
                    var v = points[i];
                    verts.Add(new Vector3(x + v.x * w, y + v.y * h, z + v.z * d));
                    cols.Add(c32);
                }
                for (int i = 0; i < triangles.Length; i++) inds.Add(triangles[i] + start);
            }

            build(B);
            var mesh = new Mesh { name = meshName };
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetTriangles(inds, 0);
            mesh.SetColors(cols);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        static Mesh CarBody(int cab)
        {
            string path = "Assets/Koenji/Sections/CarBody" + (cab + 1) + ".asset";
            return BuildMesh(path, "中央線快速_E233_Body_" + cab, B =>
            {
                // Alpha material classes matched to V3.6 Car.shader:
                // 0.96 = Brushed stainless steel | 0.82 = Painted matte/satin/fabric/rubber
                // 0.65 = Tinted JR UV-cut glass  | 0.44 = Warm-lit cabin interior | 0.14 = True emissive
                Color steel      = Paint("c2c7c9", 0.96f);
                Color steelHi    = Paint("d4d9db", 0.97f);
                Color alloy      = Paint("8a9396", 0.94f);
                Color roofGrey   = Paint("7b8285", 0.83f);
                Color dark       = Paint("222a2f", 0.82f);
                Color bogieDark  = Paint("1a1e22", 0.80f);
                Color stripe     = Paint("e45714", 0.84f); // JR Chuo Vermilion Orange
                Color glass      = Paint("233b42", 0.65f); // Deep UV-cut commuter glass

                // Warm-lit recessed cabin interior (alpha 0.38..0.48 -> soft cabin bounce, ZERO blow-out!)
                Color cabinWall  = Paint("e6decb", 0.46f);
                Color cabinBack  = Paint("cfc6b2", 0.44f);
                Color cabinCeil  = Paint("eee9dc", 0.48f);
                Color cabinFloor = Paint("545c60", 0.40f);
                Color seatRed    = Paint("8e322b", 0.42f); // Chuo E233 burgundy plush seat
                Color seatDark   = Paint("64201c", 0.40f);
                Color strapWhite = Paint("f2efe6", 0.46f);
                Color poleSteel  = Paint("cfd7da", 0.48f);
                Color adRed      = Paint("d45435", 0.44f);
                Color adTeal     = Paint("2c7a72", 0.44f);
                Color adCream    = Paint("efe6cc", 0.46f);
                Color safetyYel  = Paint("e5b422", 0.46f);

                // True emissives (alpha <= 0.20)
                Color headLight  = Paint("fff4dc", 0.10f);
                Color tailRed    = Paint("e82c22", 0.10f);
                Color cabinLamp  = Paint("fff3d4", 0.14f);
                Color ledAmber   = Paint("ff8a1f", 0.16f);
                Color lcdGreen   = Paint("46c88a", 0.18f);
                Color lcdOrange  = Paint("ff7828", 0.18f);

                // 1) Underframe chassis, bogies, wheelsets & equipment boxes
                B(dark, 0, -0.17f, 0, 2.74f, 0.28f, 19.65f);
                B(bogieDark, 0, -0.44f, 0.35f, 2.24f, 0.46f, 6.8f); // VVVF inverter equipment bay
                B(alloy, -1.14f, -0.42f, 1.4f, 0.06f, 0.32f, 2.2f);
                B(alloy, -1.14f, -0.42f, -1.9f, 0.06f, 0.36f, 1.7f);
                // Inter-car rubber gangway diaphragm (貫通幌)
                B(dark, 0, 1.08f, 0, 1.88f, 2.34f, 19.96f);

                // 2) Core E233 car body — recessed on platform side (-X) at the 4 doorways for TRUE interior depth!
                // Right half + core structural spine (x from -0.78 to +1.36)
                B(steel, 0.29f, 1.26f, 0, 2.14f, 2.52f, 19.55f);
                // Platform-side (-X) upper lintel header above doors (y 2.18..2.52) and lower sill below doors
                B(steel, -1.07f, 2.35f, 0, 0.58f, 0.34f, 19.55f);
                B(steel, -1.07f, 0.04f, 0, 0.58f, 0.12f, 19.55f);
                // Platform-side solid pillar walls between the 4 doorways (z around -9.0, -5.0, 0.0, +5.0, +9.0)
                B(steel, -1.07f, 1.15f, -9.00f, 0.58f, 2.12f, 1.56f);
                B(steel, -1.07f, 1.15f, -5.00f, 0.58f, 2.12f, 3.56f);
                B(steel, -1.07f, 1.15f,  0.00f, 0.58f, 2.12f, 3.56f);
                B(steel, -1.07f, 1.15f,  5.00f, 0.58f, 2.12f, 3.56f);
                B(steel, -1.07f, 1.15f,  9.00f, 0.58f, 2.12f, 1.56f);

                // 3) Roof cantrail, HVAC chiller pod with cooling louvers & single-arm pantograph
                B(roofGrey, 0, 2.58f, 0, 2.60f, 0.16f, 19.58f);
                B(steelHi, 0, 2.74f, 0, 1.88f, 0.26f, 5.10f); // Main roof HVAC pod
                for (int j = -11; j <= 11; j++) B(alloy, 0, 2.88f, 0.20f * j, 1.90f, 0.032f, 0.085f);
                // Auxiliary roof vents
                B(alloy, 0, 2.69f, -6.2f, 1.15f, 0.12f, 1.6f);
                B(alloy, 0, 2.69f,  6.2f, 1.15f, 0.12f, 1.6f);
                if (cab == 0)
                {
                    // Single-arm pantograph (シングルアームパンタグラフ) on intermediate motor cars
                    float pz = 5.4f;
                    B(dark, 0, 2.71f, pz, 1.12f, 0.08f, 0.92f);
                    B(alloy, 0, 2.94f, pz - 0.18f, 0.06f, 0.44f, 0.06f);
                    B(alloy, 0, 3.24f, pz + 0.05f, 0.05f, 0.42f, 0.05f);
                    B(steelHi, 0, 3.44f, pz + 0.15f, 1.38f, 0.045f, 0.14f); // Collector shoe
                    B(dark, 0, 3.47f, pz + 0.15f, 1.24f, 0.025f, 0.05f);
                }

                // 4) Bogies & wheel disks at +/-6.79m
                foreach (float s in new[] { -1f, 1f })
                {
                    float bz = s * 6.79f;
                    B(bogieDark, 0, -0.54f, bz, 2.48f, 0.54f, 3.12f);
                    foreach (float wz in new[] { -1.05f, 1.05f })
                    {
                        B(alloy, -1.18f, -0.68f, bz + wz, 0.16f, 0.62f, 0.62f);
                        B(alloy,  1.18f, -0.68f, bz + wz, 0.16f, 0.62f, 0.62f);
                        B(dark,  -1.28f, -0.66f, bz + wz, 0.08f, 0.24f, 0.24f); // Axle bearing cap
                    }
                    // Air suspension spring cushion
                    B(dark, -1.16f, -0.44f, bz, 0.22f, 0.22f, 0.48f);
                }

                // 5) Side livery bands, windows, LED boards & deep open-door interiors
                foreach (float s in new[] { -1f, 1f })
                {
                    // Roofline Vermilion stripe + lower rub rail
                    B(stripe, s * 1.372f, 2.356f, 0, 0.024f, 0.062f, 19.53f);
                    B(alloy,  s * 1.374f, 0.068f, 0, 0.032f, 0.072f, 19.56f);

                    if (s > 0)
                    {
                        // Far side (+X) continuous waist stripe + closed doors
                        B(stripe, 1.372f, 0.462f, 0, 0.024f, 0.218f, 19.53f);
                        foreach (float z in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
                        {
                            B(dark, 1.41f, 1.10f, z, 0.032f, 2.16f, 1.42f);
                            foreach (float j in new[] { -1f, 1f })
                            {
                                float p = z + j * 0.352f;
                                B(steelHi, 1.43f, 1.10f, p, 0.026f, 2.10f, 0.664f);
                                B(dark,    1.45f, 1.395f, p, 0.024f, 1.15f, 0.485f);
                                B(glass,   1.466f, 1.394f, p, 0.018f, 1.08f, 0.418f);
                                B(stripe,  1.448f, 0.462f, p, 0.026f, 0.216f, 0.666f);
                            }
                        }
                    }
                    else
                    {
                        // Platform side (-X): segmented waist stripe between doorways so doorways stay truly open!
                        B(stripe, -1.372f, 0.462f, -9.00f, 0.024f, 0.218f, 1.54f);
                        B(stripe, -1.372f, 0.462f, -5.00f, 0.024f, 0.218f, 3.54f);
                        B(stripe, -1.372f, 0.462f,  0.00f, 0.024f, 0.218f, 3.54f);
                        B(stripe, -1.372f, 0.462f,  5.00f, 0.024f, 0.218f, 3.54f);
                        B(stripe, -1.372f, 0.462f,  9.00f, 0.024f, 0.218f, 1.54f);

                        // DEEP 3D RECESSED CABIN VESTIBULE behind each of the 4 sliding doorways!
                        foreach (float z in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
                        {
                            // Outer stainless doorway frame jambs & threshold
                            B(dark,     -1.362f, 1.10f, z - 0.72f, 0.045f, 2.18f, 0.055f);
                            B(dark,     -1.362f, 1.10f, z + 0.72f, 0.045f, 2.18f, 0.055f);
                            B(dark,     -1.362f, 2.18f, z,         0.045f, 0.055f, 1.48f);
                            B(safetyYel,-1.355f, 0.085f, z,        0.065f, 0.028f, 1.38f); // Yellow tactile step edge

                            // Deep vestibule interior box (recessed inward from x=-1.34 to x=-0.78 -> 56cm real parallax!)
                            B(cabinBack,  -0.78f, 1.15f, z, 0.04f, 2.08f, 1.42f); // Interior opposite wall
                            B(cabinFloor, -1.06f, 0.09f, z, 0.58f, 0.04f, 1.42f); // Non-slip grey floor
                            B(cabinCeil,  -1.06f, 2.15f, z, 0.58f, 0.05f, 1.42f); // Warm ceiling panel
                            B(cabinWall,  -1.06f, 1.15f, z - 0.69f, 0.56f, 2.04f, 0.03f); // Left doorway side wall
                            B(cabinWall,  -1.06f, 1.15f, z + 0.69f, 0.56f, 2.04f, 0.03f); // Right doorway side wall

                            // Opposite-side recessed window pane inside back wall (adds sky depth looking through!)
                            B(dark,  -0.805f, 1.40f, z, 0.025f, 0.96f, 1.12f);
                            B(glass, -0.816f, 1.40f, z, 0.015f, 0.88f, 1.04f);

                            // Overhead recessed warm LED ceiling strips (twin tubes running into the car)
                            B(cabinLamp, -1.16f, 2.115f, z, 0.075f, 0.024f, 1.28f);
                            B(cabinLamp, -0.92f, 2.115f, z, 0.075f, 0.024f, 1.28f);

                            // Above-door dual LCD Train Channel monitors (トレインチャンネル!)
                            B(dark,      -1.29f, 2.02f, z,         0.028f, 0.21f, 0.96f);
                            B(lcdOrange, -1.308f, 2.02f, z - 0.22f, 0.012f, 0.145f, 0.36f); // Left ad LCD
                            B(lcdGreen,  -1.308f, 2.02f, z + 0.22f, 0.012f, 0.145f, 0.36f); // Right JR Chuo route map LCD

                            // Plush burgundy commuter bench along far side + darker seat dividers & seat-end partitions (袖仕切り)
                            B(seatRed,  -0.89f, 0.44f, z, 0.24f, 0.12f, 1.24f);  // Seat cushion
                            B(seatDark, -0.89f, 0.34f, z, 0.22f, 0.10f, 1.22f);  // Under-seat heater grille
                            B(seatRed,  -0.81f, 0.72f, z, 0.08f, 0.46f, 1.24f);  // Backrest
                            B(seatDark, -0.85f, 0.72f, z - 0.32f, 0.03f, 0.44f, 0.022f); // Seat divider seams
                            B(seatDark, -0.85f, 0.72f, z + 0.32f, 0.03f, 0.44f, 0.022f);
                            // Seat-end sleeve partitions (袖仕切り) flanking doorway
                            B(cabinWall, -1.04f, 0.78f, z - 0.64f, 0.36f, 0.92f, 0.032f);
                            B(cabinWall, -1.04f, 0.78f, z + 0.64f, 0.36f, 0.92f, 0.032f);

                            // Brushed stainless vertical grab poles (手すり) + overhead luggage rack
                            B(poleSteel, -1.24f, 1.12f, z - 0.61f, 0.026f, 1.96f, 0.026f);
                            B(poleSteel, -1.24f, 1.12f, z + 0.61f, 0.026f, 1.96f, 0.026f);
                            B(poleSteel, -0.92f, 1.84f, z, 0.22f, 0.018f, 1.28f); // Overhead luggage rack (網棚)

                            // Overhead strap rail + 4 hanging triangular white commuter straps (つり革)
                            B(poleSteel, -1.12f, 1.95f, z, 0.020f, 0.020f, 1.28f);
                            for (int h = -1; h <= 2; h++)
                            {
                                float hz = z + (h - 0.5f) * 0.30f;
                                B(strapWhite, -1.12f, 1.83f, hz, 0.012f, 0.14f, 0.016f);
                                B(strapWhite, -1.12f, 1.72f, hz, 0.016f, 0.088f, 0.078f);
                            }

                            // Iconic Japanese hanging ceiling ad posters (中吊り広告!)
                            B(adCream, -1.02f, 1.92f, z - 0.26f, 0.010f, 0.28f, 0.36f);
                            B(adRed,   -1.025f, 1.96f, z - 0.26f, 0.012f, 0.08f, 0.30f);
                            B(adTeal,  -1.02f, 1.92f, z + 0.28f, 0.010f, 0.26f, 0.32f);
                        }
                    }

                    // 3 Large side passenger windows per car with central mullion, interior sill & curtain bar
                    foreach (float z in new[] { -5f, 0f, 5f })
                    {
                        B(dark,    s * 1.385f, 1.39f, z, 0.032f, 1.18f, 3.04f);
                        B(glass,   s * 1.404f, 1.39f, z, 0.018f, 1.10f, 2.94f);
                        B(steelHi, s * 1.418f, 1.39f, z, 0.020f, 1.12f, 0.042f); // Window pillar split
                        B(alloy,   s * 1.416f, 1.03f, z, 0.016f, 0.018f, 2.94f); // Inner handrail bar
                        // Subtle silver window-top accent (NOT overly bright!)
                        B(cabinCeil, s * 1.412f, 1.86f, z, 0.012f, 0.022f, 2.90f);
                    }

                    // Side Full-Color LED Destination Sign ("快速 東京")
                    B(dark, s * 1.390f, 2.138f, -5f, 0.024f, 0.24f, 1.36f);
                    B(lcdOrange, s * 1.406f, 2.14f, -5.42f, 0.014f, 0.135f, 0.32f); // "快速" orange block
                    for (int k = 0; k < 7; k++)
                        B(ledAmber, s * 1.406f, 2.14f, -5.12f + k * 0.112f, 0.014f, (k % 2 == 0) ? 0.11f : 0.085f, 0.068f);
                }

                // 6) Sculpted E233-0 Series Lead (+1) & Tail (-1) Cab Front (zero flat boxes!)
                if (cab != 0)
                {
                    float cz = cab;
                    // Stepped outer cab shroud & bevel frame
                    B(steelHi, 0, 1.28f, 9.84f * cz, 2.78f, 2.44f, 0.36f);
                    B(dark,    0, 1.54f, 9.98f * cz, 2.58f, 1.54f, 0.18f); // Iconic black E233 face mask
                    // Recessed panoramic front windshield + twin pillars + wiper blades
                    B(glass,   0, 1.48f, 10.07f * cz, 2.38f, 1.16f, 0.036f);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        B(dark, j * 0.42f, 1.52f, 10.095f * cz, 0.055f, 1.28f, 0.034f); // Front mullions
                        B(dark, j * 0.62f, 1.12f, 10.105f * cz, 0.36f, 0.024f, 0.022f); // Wiper blades
                    }
                    // Upper destination LED header bar ("快速 東京" + train run number)
                    B(dark,      0,      2.18f, 10.075f * cz, 2.36f, 0.26f, 0.045f);
                    B(lcdOrange, -0.58f, 2.18f, 10.102f * cz, 0.38f, 0.15f, 0.018f);
                    for (int k = 0; k < 6; k++)
                        B(ledAmber, -0.18f + k * 0.16f, 2.18f, 10.102f * cz, 0.095f, 0.13f, 0.018f);
                    B(headLight, 0.92f, 2.18f, 10.102f * cz, 0.26f, 0.11f, 0.016f); // Train run ID "07T"

                    // Dual HID Headlights + Red Tail Lights in recessed side housings
                    for (int j = -1; j <= 1; j += 2)
                    {
                        B(dark, j * 1.12f, 2.36f, 10.05f * cz, 0.34f, 0.17f, 0.05f);
                        B(cab == 1 ? headLight : tailRed, j * 1.16f, 2.36f, 10.08f * cz, 0.17f, 0.11f, 0.026f);
                        B(cab == 1 ? tailRed : headLight, j * 0.98f, 2.36f, 10.08f * cz, 0.08f, 0.09f, 0.022f);
                    }

                    // Iconic Vermilion front wrap band + lower silver collision nose + automatic coupler + skirt cowling
                    B(stripe,    0, 0.56f, 10.05f * cz, 2.76f, 0.26f, 0.06f);
                    B(steelHi,   0, 0.28f, 10.03f * cz, 2.66f, 0.32f, 0.12f);
                    B(bogieDark, 0, -0.04f, 10.16f * cz, 0.32f, 0.24f, 0.34f); // Scharfenberg coupler
                    B(alloy,     0, -0.22f, 9.88f * cz, 2.52f, 0.42f, 0.36f);  // Lower front skirt (スカート)
                    B(dark,      0, -0.26f, 10.06f * cz, 0.62f, 0.26f, 0.06f); // Coupler pocket cutout
                    // Roof cab radio antenna
                    B(alloy, 0, 2.78f, 8.6f * cz, 0.08f, 0.28f, 0.22f);
                }
            });
        }

        static Mesh DoorLeafSet(float sideSign)
        {
            string tag = sideSign < 0 ? "L" : "R";
            string path = "Assets/Koenji/Sections/CarDoors" + tag + ".asset";
            return BuildMesh(path, "中央線快速_E233_Doors_" + tag, B =>
            {
                Color steel  = Paint("b4bcbe", 0.96f);
                Color dark   = Paint("222a2f", 0.82f);
                Color glass  = Paint("233b42", 0.65f);
                Color stripe = Paint("e45714", 0.84f);
                Color safety = Paint("f0c428", 0.84f); // Yellow pinch-warning sticker

                float s = -1f;
                foreach (float z in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
                {
                    float p = z + sideSign * 0.345f;
                    B(steel,  s * 1.418f, 1.10f,  p, 0.026f, 2.12f, 0.666f);
                    B(dark,   s * 1.436f, 1.40f,  p, 0.024f, 1.14f, 0.486f);
                    B(glass,  s * 1.452f, 1.40f,  p, 0.016f, 1.07f, 0.418f);
                    B(stripe, s * 1.434f, 0.462f, p, 0.026f, 0.218f, 0.668f);
                    // Black vertical rubber center door seal + subtle yellow caution sticker on glass
                    B(dark,   s * 1.434f, 1.10f,  p - sideSign * 0.325f, 0.028f, 2.12f, 0.024f);
                    B(safety, s * 1.462f, 1.24f,  p - sideSign * 0.16f,  0.008f, 0.075f, 0.075f);
                }
            });
        }

        public static Transform Make(Material mat, out Transform doorsL, out Transform doorsR)
        {
            var train = new GameObject("中央線快速  /  東京").transform;
            doorsL = new GameObject("DoorsLeft").transform;
            doorsL.SetParent(train, false);
            doorsR = new GameObject("DoorsRight").transform;
            doorsR.SetParent(train, false);

            var meshL = DoorLeafSet(-1f);
            var meshR = DoorLeafSet(1f);
            var bodyLead = CarBody(1);
            var bodyMid  = CarBody(0);
            var bodyTail = CarBody(-1);

            for (int k = 0; k < 12; k++)
            {
                Vector3 carPos = new Vector3(0, 0, -10 - 20 * k);
                var g = new GameObject("Car " + (k + 1));
                g.transform.SetParent(train, false);
                g.transform.localPosition = carPos;
                g.AddComponent<MeshFilter>().sharedMesh = k == 0 ? bodyLead : (k == 11 ? bodyTail : bodyMid);
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;

                var dl = new GameObject("DoorL_" + (k + 1));
                dl.transform.SetParent(doorsL, false);
                dl.transform.localPosition = carPos;
                dl.AddComponent<MeshFilter>().sharedMesh = meshL;
                var rl = dl.AddComponent<MeshRenderer>();
                rl.sharedMaterial = mat;
                rl.shadowCastingMode = ShadowCastingMode.Off;

                var dr = new GameObject("DoorR_" + (k + 1));
                dr.transform.SetParent(doorsR, false);
                dr.transform.localPosition = carPos;
                dr.AddComponent<MeshFilter>().sharedMesh = meshR;
                var rr = dr.AddComponent<MeshRenderer>();
                rr.sharedMaterial = mat;
                rr.shadowCastingMode = ShadowCastingMode.Off;
            }
            AssetDatabase.SaveAssets();
            return train;
        }
    }
}
