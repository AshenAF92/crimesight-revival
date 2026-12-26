// CRIMESIGHT Revival - Sherlock's and Moriarty's pictures with another model: the painting (pixels only, on another thread).
//
// Each of the game's pictures is made again with a photo of the model in its pose (RulerPose), where the original's
// character was. What isn't the character stays the game's: the frames, the bolts, the book, the shards and the smoke.
// What the character covered is drawn (RulerDraw), whole: the emblems and the letters from their outlines, and the
// effects going on from beside it.
using System;
using Color32 = UnityEngine.Color32;
using Vector2 = System.Numerics.Vector2;      // .NET's, not the game's: those call into the game, which closes it from another thread
using Vector3 = System.Numerics.Vector3;

namespace CrimeSightRevival.Mods
{
    static partial class RulerPaint
    {
        /// <summary>A photo of the model: eyes is between its eyes (pixels, from the bottom left), head the size of its
        /// head (from the neck to the top), hand the one that holds the book (RulerPose.Hand).</summary>
        internal sealed class Shot { public Color32[] px; public int w, h; public Vector2 eyes; public float head; public Vector2[] hand = Array.Empty<Vector2>(); }

        /// <summary>The photos each role's pictures need (RulerPose's poses; _close: only the face).</summary>
        internal static string[] Shots(string role) => role == "sherlock" ? new[] { "reach", "book", "temple", "book_close" } : new[] { "back", "front", "laugh", "back_close" };

        /// <summary>The photo a picture of the game's (by its name) is made with; null: it isn't one of these.</summary>
        internal static string ShotOf(string name)
        {
            bool m = name.IndexOf("moriarty", StringComparison.OrdinalIgnoreCase) >= 0;
            if (name.StartsWith("talk_chara_")) return m ? "laugh" : "temple";
            if (name.StartsWith("BgImgChara_") || name.StartsWith("Result_ImgDirectingAi_")) return m ? "front" : "book";
            if (name.StartsWith("Profile_BgImgAi_") || name.StartsWith("InGameRoleAnnounce_") || name.StartsWith("BtnRole_")) return m ? "back" : "reach";
            if (!name.StartsWith("Cutin_")) return null;
            if (name.EndsWith("_Horizontal")) return m ? "back_close" : "book_close";
            return name.EndsWith("_End") || name.EndsWith("Blur") || Glint(name) ? m ? "back" : "book" : null;
        }

        // each role's colours: the light on it, and from its darkest to its lightest
        struct Tone { public Vector3 light, dark, mid, bright, glow; }
        static readonly Tone Sherlock = new() { light = new(0.80f, 0.94f, 1.04f), dark = new(4, 32, 40), mid = new(62, 136, 140), bright = new(226, 250, 250), glow = new(70, 225, 235) };
        static readonly Tone Moriarty = new() { light = new(1.04f, 0.76f, 0.76f), dark = new(44, 12, 10), mid = new(158, 88, 74), bright = new(255, 236, 228), glow = new(235, 50, 45) };

        /// <summary>The light of the original's eyes and glasses in its splash screen: where those were, so out.</summary>
        static bool Glint(string name) => name.EndsWith("_EyeTrail") || name.EndsWith("_MeganeLight");

        // ------------------------------------------------------------ the game's drawings
        // Several of the pictures are the same drawing at another size: what is where is said once, in the pixels (from the
        // top left) of the picture where it is whole, and each picture says where that one falls in it.

        /// <summary>Where a drawing falls in a picture: k times its size, moved by x, y.</summary>
        readonly struct At
        {
            public readonly float k, x, y;
            public At(float k, float x, float y) { this.k = k; this.x = x; this.y = y; }
            public Vector2 On(float px, float py) => new(px * k + x, py * k + y);
        }

        // Sherlock with the book, in his splash screen: him, the book, and the bolts that go in front
        static readonly float[][] BookMan = {
            new[] { 968f, 68, 1048, 68, 1052, 84, 1092, 84, 1092, 108, 1104, 128, 1120, 136, 1124, 168, 1136, 188,
                    1160, 204, 1160, 280, 1144, 284, 1144, 296, 1180, 316, 1180, 352, 1188, 360, 1212, 372, 1268, 376, 1272,
                    400, 1300, 452, 1348, 452, 1356, 488, 1404, 488, 1416, 472, 1484, 472, 1484, 544, 1448, 620, 1452, 672,
                    1468, 688, 1468, 760, 1452, 772, 1444, 800, 1428, 812, 1356, 812, 1304, 792, 1288, 756, 1272, 756, 1264,
                    744, 1252, 744, 1236, 764, 1192, 792, 1208, 824, 1208, 864, 1216, 872, 1224, 928, 1240, 948, 1240, 968,
                    1248, 976, 1268, 976, 1268, 988, 1280, 1000, 1324, 1008, 1324, 1184, 1240, 1184, 888, 1184, 888, 948,
                    904, 872, 780, 880, 740, 812, 724, 824, 656, 824, 644, 804, 644, 752, 592, 732, 572, 712, 560, 672, 532,
                    648, 532, 576, 560, 572, 560, 564, 680, 556, 688, 520, 724, 488, 728, 472, 740, 472, 760, 456, 820, 452,
                    840, 432, 840, 416, 868, 396, 864, 320, 888, 304, 888, 280, 868, 280, 868, 204, 896, 180, 912, 116 },
            new[] { 835f, 180, 915, 180, 915, 310, 835, 310 }, new[] { 1130f, 180, 1190, 180, 1190, 315, 1130, 315 }, new[] { 900f, 15, 1125, 15, 1145, 200, 880, 200 },
            new[] { 1270f, 415, 1345, 415, 1350, 520, 1270, 520 },
            new[] { 900f, 1000, 1330, 1000, 1500, 1200, 820, 1200 },
            new[] { 1180f, 735, 1465, 735, 1465, 830, 1200, 980 } };
        static readonly float[] Pages = { 1118, 632, 1152, 585, 1156, 570, 1200, 557, 1250, 560, 1310, 578, 1345, 598, 1362, 580, 1352, 520, 1360, 478, 1380, 450,
            1386, 500, 1384, 560, 1400, 520, 1440, 480, 1494, 476, 1490, 498, 1422, 650, 1395, 634 };
        static readonly float[] Cover = { 1120, 630, 1390, 622, 1424, 640, 1410, 664, 1384, 698, 1255, 724, 1181, 731 };
        static readonly float[][] Bolts = {
            new[] { 640f, 420, 760, 470, 860, 520, 870, 575, 900, 570, 920, 530, 970, 535, 1010, 585, 1040, 590, 1110, 595, 1150, 560, 1160, 640, 1060, 655,
                    1045, 670, 1010, 730, 945, 722, 935, 680, 905, 655, 920, 605, 840, 610, 770, 535, 640, 505 },
            new[] { 1235f, 330, 1258, 330, 1345, 480, 1352, 600, 1325, 590, 1290, 530, 1240, 525, 1165, 500, 1175, 408, 1192, 405, 1202, 428, 1238, 445, 1254, 425 } };

        // Moriarty from behind, in his splash screen
        static readonly float[][] BackMan = {
            new[] { 972f, 168, 1040, 168, 1052, 196, 1060, 172, 1120, 172, 1124, 200, 1172, 208, 1204, 228, 1260,
                    228, 1264, 240, 1312, 240, 1312, 320, 1296, 352, 1296, 384, 1280, 392, 1280, 412, 1260, 412, 1260, 432,
                    1232, 440, 1224, 488, 1252, 500, 1312, 500, 1316, 512, 1328, 512, 1352, 600, 1360, 596, 1360, 540, 1376,
                    536, 1380, 520, 1460, 516, 1460, 500, 1524, 500, 1524, 564, 1488, 564, 1484, 576, 1524, 600, 1524, 688,
                    1516, 688, 1516, 732, 1508, 732, 1504, 744, 1512, 824, 1524, 856, 1524, 924, 1516, 956, 1504, 968, 1504,
                    1000, 1484, 1016, 1404, 1016, 1368, 968, 1308, 936, 1252, 868, 1232, 856, 1220, 892, 1220, 968, 1240,
                    972, 1236, 1116, 1236, 1184, 612, 1184, 612, 1032, 576, 1008, 576, 936, 584, 928, 584, 888, 612, 876,
                    624, 804, 668, 728, 672, 632, 608, 596, 608, 516, 632, 500, 684, 488, 692, 476, 764, 476, 796, 452, 784,
                    440, 744, 440, 740, 428, 692, 400, 684, 380, 684, 312, 716, 300, 784, 300, 808, 308, 824, 324, 824, 284,
                    836, 280, 836, 244, 900, 244, 904, 292, 912, 292, 916, 308, 940, 316, 952, 304, 948, 196 }, new[] { 804f,
                    856, 740, 920, 740, 948, 768, 960, 772, 972, 792, 972, 804, 988, 832, 988, 888, 996, 888, 984, 872, 976,
                    872, 912 }, new[] { 1050f, 95, 1140, 95, 1150, 260, 1030, 260 },
            new[] { 1370f, 475, 1545, 475, 1545, 610, 1370, 610 }, new[] { 880f, 215, 965, 215, 965, 340, 880, 340 }, new[] { 1235f, 400, 1315, 400, 1315, 450, 1235, 450 }, new[] { 590f, 370, 790, 370, 790, 590, 590, 590 } };

        // Sherlock with an arm out, and Moriarty from behind, in their Profile's panel
        static readonly float[][] ReachMan = {
            new[] { 166f, 262, 126, 250, 126, 150, 145, 110, 142, 40, 195, 60, 230, 30, 280, 5, 300, 30, 365, 25, 342, 100, 374, 125, 378, 190, 392, 212, 475, 212,
                    475, 1024, 50, 1024, 50, 512, 95, 520, 140, 560, 135, 500, 125, 435, 150, 440, 148, 395, 80, 405, 112, 330, 108, 300 },
            new[] { 132f, 244, 182, 244, 182, 276, 132, 276 } };
        static readonly float[][] BackPanelMan = {
            new[] { 50f, 115, 90, 122, 94, 78, 120, 72, 140, 45, 165, 45, 188, 78, 208, 50, 228, 0, 250, 50, 262, 105, 300, 103, 325, 113, 348, 130, 376, 82, 388, 138, 432, 138,
                    446, 180, 440, 290, 408, 338, 378, 330, 372, 388, 430, 398, 462, 440, 462, 1024, 50, 1024 } };

        // The emblems' right half (the left one is the same), in the Profile's panel, from their middle
        static readonly float[][] Owl = {
            new[] { 194f, 681.5f, 195f, 681.8f, 195f, 682.8f, 194f, 684f, 194f, 686.5f, 188f, 706f, 186f, 709f, 182.8f, 718.2f, 177f, 728.8f, 157.8f,
                733.8f, 133.8f, 736.8f, 123.2f, 737.2f, 122f, 738f, 122.2f, 738.8f, 125.8f, 739.2f, 145.8f, 739.2f, 169.8f, 738f, 170.2f, 737.2f, 171.8f,
                737.2f, 170.8f, 740.8f, 167.8f, 744.2f, 166.8f, 746.8f, 152.5f, 764.8f, 124.2f, 764.8f, 95.2f, 759.8f, 95.5f, 761f, 97.8f, 762f, 100.8f,
                762.2f, 101.8f, 763.2f, 110.8f, 765.2f, 112f, 766.2f, 144.5f, 772.2f, 144.2f, 773.5f, 137.8f, 779.8f, 121.5f, 793.5f, 117.5f, 796.2f, 112f,
                794.8f, 96.2f, 785.8f, 95.8f, 784.8f, 93.2f, 783.8f, 76.2f, 771.8f, 77f, 774f, 88.5f, 784f, 89.8f, 784.2f, 93f, 787.8f, 94.5f, 788f, 97f,
                790.8f, 98.8f, 791.2f, 111.2f, 800.2f, 109.8f, 801.8f, 95.5f, 809.8f, 94f, 809.8f, 85.5f, 813.8f, 78.8f, 815f, 69.5f, 806f, 54.5f, 795f,
                52f, 794.2f, 33f, 805.2f, 32f, 806.8f, 20.5f, 814f, 10.2f, 821.8f, 0f, 831f, 0f, 799.5f, 4f, 799.2f, 11.8f, 795.2f, 17f, 794.2f, 16f, 792f,
                12f, 789.8f, 3.8f, 793.8f, 0f, 794.2f, 0f, 790.8f, 2.8f, 790.8f, 6.5f, 789f, 8.5f, 787f, 11.5f, 786.8f, 18.2f, 788.2f, 24f, 791.2f, 27.2f,
                791.2f, 35.2f, 787.2f, 39.8f, 786f, 43f, 786.2f, 44f, 785.8f, 44f, 784.8f, 38.8f, 780.2f, 37.5f, 780f, 34f, 776.2f, 20f, 783.8f, 18f,
                783.8f, 9.8f, 776.8f, 2.8f, 780.8f, 0f, 780.8f, 0f, 775.2f, 3f, 775.2f, 9f, 771.5f, 16.5f, 779f, 18.8f, 779.2f, 28.5f, 775.2f, 36f, 769.2f,
                38.8f, 770.2f, 45.2f, 775.2f, 47f, 775.2f, 49.2f, 771.8f, 49.8f, 767.5f, 50.8f, 766.5f, 57.8f, 764.2f, 68.8f, 758.8f, 79.5f, 751.5f, 85.2f,
                746f, 86.5f, 745.8f, 92.8f, 740.5f, 93f, 739f, 86f, 736.8f, 81.8f, 733.2f, 116.8f, 721f, 117.2f, 720.2f, 121.8f, 719f, 131.5f, 714.2f,
                133.8f, 714f, 134.5f, 713f, 142.2f, 710.2f, 155.5f, 704f, 159.5f, 701f, 163.8f, 699.8f, 165f, 698.2f, 174.5f, 693.8f },
            new[] { 50.8f, 686f, 52.2f, 686f, 52.2f, 686.8f, 50.2f, 694.5f, 46.8f, 717.8f, 45.8f, 722.2f, 43.2f, 722.2f, 43f, 723.5f, 44.8f, 725.2f,
                47.8f, 731f, 50f, 738.5f, 52.8f, 743.8f, 63.5f, 754.5f, 63.5f, 755.5f, 48f, 762.8f, 39f, 753.2f, 31.8f, 756.8f, 25f, 756.8f, 15.2f, 748f,
                11f, 745.8f, 10.2f, 746f, 9.8f, 750.8f, 8.8f, 752f, 7.8f, 756.8f, 6.8f, 757.2f, 5.8f, 759.8f, 2.8f, 762.8f, 0f, 764.2f, 0f, 718.5f, 19.5f,
                718.2f, 24.2f, 714.5f, 24.5f, 713f, 18.8f, 715.2f, 0f, 715.2f, 0f, 700f, 7f, 701.2f, 21.5f, 707.2f, 27.8f, 708.2f, 38.8f, 697.8f, 39.2f,
                696.2f, 47.5f, 689.8f },
            new[] { 183.8f, 695.2f, 164.8f, 706.5f, 160.8f, 719f, 157.8f, 725f, 158.5f, 726.2f, 168.2f, 724f, 174.5f, 721f, 183f, 701.5f, 184.5f,
                696.5f, 184.5f, 695.2f },
            new[] { 20.2f, 724f, 19.8f, 724.8f, 18.2f, 724.8f, 17.8f, 725.8f, 16.2f, 725.8f, 12f, 728f, 12f, 730f, 14.2f, 731f, 18.8f, 732.5f, 21.2f,
                732f, 21.2f, 724.2f },
            new[] { 40.8f, 724f, 33.8f, 729.5f, 30.8f, 736.8f, 27.8f, 740.8f, 26.2f, 741.5f, 23.2f, 741f, 20.2f, 738.8f, 19.8f, 737.2f, 14.2f, 739.8f,
                14.2f, 740.8f, 20.8f, 747.2f, 23.2f, 748.2f, 28.2f, 748f, 31.5f, 746f, 36f, 740.5f, 38.8f, 734.8f },
            new[] { 161.8f, 742f, 160.8f, 742.8f, 148.2f, 743.8f, 142.8f, 752.8f, 136.8f, 759f, 137f, 761f, 143.8f, 761.2f, 150f, 760f, 155.2f, 752.2f,
                158f, 749.5f, 158.2f, 748.2f, 159.2f, 747.8f, 160.2f, 745.2f, 161.2f, 744.8f },
            new[] { 124.8f, 772f, 113.8f, 781.8f, 109f, 784.2f, 109.2f, 786f, 117f, 789.8f, 119f, 788.5f, 122.8f, 786.2f, 131.2f, 778.2f, 135.8f, 775f,
                134.8f, 773.2f },
            new[] { 93.5f, 794.2f, 81.8f, 799.8f, 72.8f, 802.2f, 73.5f, 804f, 76f, 805.2f, 80.2f, 809.2f, 82.5f, 809.2f, 83.2f, 808.2f, 88f, 807.2f,
                101f, 800.8f, 100.8f, 798.8f, 99f, 798.5f, 97.8f, 796.8f },
            new[] { 38.5f, 818.2f, 39.8f, 818.2f, 47f, 822.2f, 48.5f, 822.2f, 49f, 823.2f, 50.5f, 823.2f, 53.2f, 825.2f, 54.8f, 825.2f, 58.2f, 828f,
                66.8f, 832.2f, 86.2f, 846.5f, 88.2f, 849f, 89.2f, 849f, 100.2f, 858.8f, 99.8f, 860f, 97.5f, 860.8f, 89.8f, 861.8f, 71.8f, 867.8f, 57.5f,
                875f, 53.2f, 878.5f, 53.2f, 879.5f, 64.8f, 873.5f, 72f, 871.5f, 73f, 870.5f, 84.2f, 867.5f, 87.8f, 867.5f, 89.5f, 866.2f, 93.5f, 866.2f,
                94.8f, 865.2f, 108.5f, 863.5f, 108.2f, 861.5f, 103.2f, 854f, 97f, 847f, 84f, 834.8f, 95.5f, 840.2f, 96.2f, 841.2f, 97.5f, 841.2f, 98.2f,
                842.2f, 99.5f, 842.2f, 111.5f, 849.2f, 122.5f, 857.2f, 137f, 869.8f, 135f, 869.5f, 134.2f, 870.8f, 110.5f, 871.8f, 109.8f, 872.5f, 101.5f,
                872.8f, 100.2f, 873.8f, 95.5f, 873.8f, 94.2f, 874.8f, 84f, 875.8f, 82.8f, 876.8f, 74.2f, 878f, 73.5f, 878.8f, 63.5f, 880.8f, 54.8f, 883.8f,
                50f, 885.8f, 49.5f, 886.8f, 48f, 886.8f, 46f, 888.5f, 44.2f, 888.2f, 44f, 889.5f, 32f, 896.8f, 23.2f, 905f, 22.8f, 906.5f, 25.8f, 910.5f,
                27.2f, 914.2f, 0f, 940.8f, 0f, 911.5f, 1.5f, 911f, 1.5f, 909f, 3.5f, 906f, 3.2f, 904.8f, 8.5f, 894f, 16.5f, 881.8f, 29.2f, 868.2f, 41.8f,
                859.5f, 55.5f, 853.2f, 69.2f, 850.5f, 68.8f, 848.8f, 51.8f, 833.8f, 40.8f, 826.8f, 36.8f, 824.8f, 34f, 824.8f, 26.2f, 828.8f, 25.8f, 829.8f,
                20.5f, 833f, 10.8f, 842.2f, 5f, 850.2f, 0f, 861.8f, 0f, 844f, 1.2f, 843.8f, 1.2f, 842.5f, 11.2f, 832.2f, 20.8f, 826.2f, 21.2f, 825.2f,
                30.8f, 821.2f, 31.5f, 820.2f, 37.8f, 819f } };
        static readonly float[][] Eye = {
            new[] { 2.2f, 615.5f, 2.8f, 615.5f, 7f, 636f, 12.8f, 655.5f, 21f, 677.8f, 23f, 680f, 38f, 683.2f, 56f, 690.5f, 83.5f, 674.8f, 84.8f, 673.2f,
                89.2f, 671f, 100f, 663.2f, 107f, 657.2f, 109.8f, 656f, 112f, 653.2f, 113f, 653.2f, 98f, 683f, 97.8f, 685.2f, 91f, 701f, 87f, 712.5f, 87f,
                714.5f, 96.8f, 723f, 102f, 726.2f, 103.2f, 728f, 104.5f, 728f, 106.8f, 730f, 115f, 734f, 137f, 741f, 165f, 746f, 164.5f, 746.8f, 159.5f,
                747f, 140f, 752f, 126.8f, 757f, 124.2f, 758.8f, 122f, 759f, 100.8f, 770f, 85.2f, 781f, 75.8f, 791f, 72f, 796.5f, 72.2f, 798.2f, 76.8f,
                800.2f, 90.8f, 810f, 92.8f, 810.2f, 93f, 811f, 95f, 811.2f, 99.2f, 813.8f, 105.8f, 815.2f, 105.8f, 815.8f, 98.8f, 817f, 88.2f, 820.8f,
                87.8f, 821.8f, 80.2f, 824.8f, 79.8f, 825.8f, 74.2f, 828.2f, 72.8f, 829.8f, 65.8f, 832.8f, 60.8f, 833.8f, 53f, 833.5f, 47.8f, 844.2f, 47.8f,
                845.8f, 46.8f, 846.5f, 45.2f, 852f, 49.5f, 853f, 59.5f, 860f, 64.2f, 862.2f, 69f, 863f, 69.2f, 863.8f, 65.2f, 864f, 60.2f, 865.8f, 45f,
                873.8f, 36f, 873.8f, 33.8f, 877.5f, 32.8f, 881.8f, 30.8f, 885f, 30.8f, 886.8f, 29f, 889.8f, 28.8f, 892f, 28f, 892.5f, 22.8f, 908f, 21.8f,
                909f, 21.8f, 910.8f, 20.5f, 912.2f, 20.5f, 914f, 17.8f, 920f, 17.8f, 921.8f, 8.8f, 947f, 8.8f, 949f, 7.8f, 950f, 7.8f, 952.8f, 5f, 959.8f,
                2.2f, 971f, 1.2f, 964.8f, 0f, 964f, 0f, 951.2f, 1.5f, 957f, 3.2f, 957f, 3.2f, 954.5f, 6f, 946.5f, 7.2f, 939.5f, 9f, 935.5f, 9.2f, 932.2f,
                12f, 925.5f, 12.2f, 922.2f, 13f, 921.8f, 20.2f, 898f, 30f, 871.8f, 28.8f, 870.2f, 19.8f, 865.8f, 15.8f, 864.8f, 11.5f, 865.2f, 9.8f, 876.8f,
                8.8f, 879f, 8.8f, 882.8f, 8f, 883.8f, 4.8f, 909.5f, 4f, 910.2f, 3.8f, 916.8f, 3f, 917.5f, 2.8f, 925.5f, 2.2f, 925.8f, 1.2f, 913.2f, 0f,
                912f, 0f, 805f, 12.5f, 804.2f, 25.8f, 800.8f, 22.8f, 814f, 21.8f, 815.5f, 22.8f, 816.8f, 34.5f, 805f, 44.5f, 798.5f, 54f, 795.5f, 62.8f,
                795.2f, 64.5f, 795.8f, 73.2f, 783.2f, 83.2f, 773.2f, 89.8f, 768.2f, 104.2f, 759f, 124.8f, 749.2f, 129.2f, 748.2f, 130.2f, 746.8f, 130f,
                746f, 122.2f, 744.8f, 121.2f, 744f, 105.5f, 741.2f, 91f, 740.8f, 80f, 741.8f, 76f, 733.8f, 67.5f, 722.8f, 66.2f, 722.2f, 63.8f, 726.8f,
                62.2f, 728f, 47f, 717.2f, 47f, 716.2f, 52.2f, 711.8f, 51.8f, 710.5f, 43f, 706f, 41f, 705.8f, 40.8f, 705f, 29f, 701f, 14.2f, 698.2f, 0f,
                697.8f, 0f, 623.8f },
            new[] { 1.5f, 708f, 13f, 709f, 27.2f, 713.2f, 44.2f, 722.2f, 72f, 742.5f, 86f, 749f, 97.5f, 752.8f, 101f, 753.2f, 87.5f, 757.2f, 85.2f,
                758.8f, 78.2f, 761f, 75.5f, 763f, 74.2f, 763f, 74f, 763.8f, 70.5f, 765.2f, 43.8f, 784.8f, 30.5f, 792f, 14f, 797.8f, 0f, 798.8f, 0f, 763.5f,
                5.5f, 763.2f, 8.5f, 761.8f, 11f, 759.2f, 12.8f, 754.8f, 12.2f, 750f, 8f, 744.8f, 4f, 743.2f, 0f, 743.2f, 0f, 708.2f },
            new[] { 16.2f, 720.2f, 16.2f, 721.8f, 20.2f, 723.2f, 26.8f, 728.2f, 33.8f, 737.8f, 37f, 749f, 37f, 758f, 34.8f, 766.8f, 29.8f, 775.2f,
                22.8f, 781.8f, 16f, 785f, 15.5f, 786.5f, 21.8f, 785.8f, 31.2f, 783f, 40.5f, 778.2f, 44.8f, 775f, 50.2f, 768.8f, 54.2f, 760.2f, 55f, 756f,
                54.8f, 748.5f, 53f, 743f, 51f, 739.2f, 43.8f, 731f, 34f, 725f, 26.5f, 722.2f },
            new[] { 56f, 801.8f, 49.5f, 803.8f, 45.8f, 807.5f, 44f, 811.8f, 44f, 816.2f, 45.8f, 820.5f, 49.5f, 824.2f, 53f, 825.2f, 54.2f, 826.2f,
                58.2f, 826f, 62.5f, 824.2f, 66.2f, 820.5f, 68f, 816.2f, 68f, 811.8f, 66f, 807.2f, 62.2f, 803.8f },
            new[] { 22.8f, 818.8f, 20.8f, 820.5f, 11.8f, 862.8f, 13.5f, 863f, 20.2f, 857.2f, 31f, 852.2f, 38.2f, 851f, 43.2f, 839.8f, 43.2f, 838.2f,
                46f, 833.2f, 46.2f, 830.8f, 39.8f, 827.8f, 26.8f, 819f },
            new[] { 38f, 855.2f, 33f, 858f, 31.8f, 860f, 31.2f, 863.8f, 32.2f, 866.8f, 37f, 870.2f, 41.5f, 870f, 44.8f, 867.8f, 46.2f, 864.5f, 46.2f,
                860.5f, 42.8f, 856.2f } };

        // The letters over the Profile's panels, lying on their side: the start of each name, up to the paper's edge
        static readonly float[][] She = {
            new[] { 230.2f, 178.9f, 229.5f, 180.9f, 155.5f, 180.9f, 155.2f, 182.2f, 160.5f, 187.2f, 165.5f, 194.2f, 170.2f, 205.9f, 171.2f, 215.2f,
                170.2f, 227.9f, 164.2f, 240.2f, 155.9f, 246.2f, 143.5f, 249.2f, 84.2f, 249.2f, 79.5f, 250.9f, 77.2f, 253.6f, 74.2f, 264.6f, 68.2f,
                264.2f, 66.9f, 262.9f, 67.5f, 203.9f, 74.5f, 203.9f, 77.9f, 213.6f, 82.9f, 216.2f, 140.9f, 216.6f, 149.2f, 214.2f, 152.2f, 211.9f,
                154.2f, 208.2f, 154.2f, 195.6f, 150.9f, 189.6f, 147.5f, 186.2f, 137.2f, 181.6f, 82.9f, 181.2f, 78.9f, 182.9f, 76.9f, 185.6f, 74.9f,
                193.6f, 67.2f, 193.2f, 66.9f, 134.2f, 68.2f, 132.9f, 74.9f, 133.2f, 77.5f, 144.2f, 80.2f, 146.9f, 85.2f, 148.2f, 203.5f, 148.2f,
                207.9f, 147.2f, 211.9f, 144.6f, 213.9f, 140.2f, 214.5f, 133.2f, 221.5f, 132.9f, 222.9f, 134.6f, 225.5f, 157.2f },
            new[] { 225.9f, 67.9f, 225.9f, 79.6f, 223.9f, 90.6f, 220.2f, 99.6f, 214.2f, 106.9f, 214.9f, 108.9f, 222.9f, 111.6f, 222.5f, 122.2f,
                201.9f, 121.9f, 180.2f, 123.2f, 180.2f, 113.2f, 192.5f, 108.6f, 202.9f, 101.9f, 209.9f, 93.9f, 214.2f, 82.9f, 214.5f, 69.2f, 210.5f,
                59.6f, 202.5f, 53.2f, 196.5f, 51.6f, 190.5f, 51.6f, 182.9f, 54.2f, 176.9f, 60.2f, 156.9f, 103.6f, 146.9f, 117.6f, 137.5f, 125.6f,
                131.2f, 128.9f, 117.2f, 132.2f, 105.5f, 131.9f, 94.5f, 129.2f, 87.5f, 125.9f, 78.5f, 118.6f, 70.9f, 107.6f, 66.2f, 95.9f, 63.9f,
                84.2f, 63.5f, 71.6f, 64.9f, 59.2f, 67.2f, 51.9f, 72.2f, 42.9f, 77.9f, 36.2f, 77.2f, 34.2f, 70.2f, 32.9f, 67.5f, 31.2f, 68.2f, 20.9f,
                115.9f, 20.9f, 116.5f, 21.9f, 116.2f, 31.6f, 98.9f, 37.9f, 86.5f, 45.6f, 79.5f, 53.6f, 75.5f, 62.9f, 74.5f, 74.6f, 77.5f, 86.9f,
                82.9f, 94.6f, 92.2f, 99.9f, 106.5f, 100.2f, 115.2f, 95.9f, 121.2f, 87.9f, 139.2f, 49.2f, 145.9f, 39.2f, 150.5f, 34.2f, 157.9f, 28.9f,
                168.2f, 24.9f, 178.9f, 23.6f, 190.2f, 24.2f, 197.2f, 25.9f, 207.9f, 31.6f, 214.9f, 38.2f, 220.2f, 46.6f, 224.2f, 57.2f },
            new[] { 171.2f, 310.9f, 169.2f, 330.9f, 164.9f, 341.2f, 160.5f, 347.6f, 151.9f, 354.9f, 143.2f, 358.9f, 134.2f, 360.9f, 123.5f, 360.9f,
                122.2f, 359.9f, 121.9f, 293.6f, 105.5f, 293.9f, 96.9f, 295.9f, 89.5f, 299.2f, 82.2f, 305.9f, 80.2f, 309.9f, 78.2f, 316.6f, 77.9f,
                326.6f, 81.5f, 338.9f, 86.2f, 345.6f, 92.5f, 351.2f, 90.2f, 356.2f, 87.2f, 359.6f, 83.9f, 357.9f, 75.9f, 350.6f, 70.5f, 342.6f, 65.5f,
                329.2f, 64.2f, 320.6f, 64.2f, 308.9f, 67.2f, 292.9f, 72.9f, 280.2f, 82.2f, 268.9f, 90.5f, 263.2f, 102.9f, 258.6f, 119.5f, 257.2f,
                133.2f, 259.6f, 144.5f, 264.2f, 153.9f, 270.9f, 163.9f, 283.2f, 169.2f, 295.9f },
            new[] { 161.2f, 311.9f, 158.5f, 304.2f, 153.5f, 298.9f, 143.5f, 294.2f, 133.9f, 293.2f, 133.2f, 312.2f, 133.2f, 330.2f, 140.9f, 330.9f,
                149.2f, 329.6f, 155.5f, 326.9f, 160.2f, 320.9f } };
        static readonly float[][] Mo = {
            new[] { 222.5f, 1.7f, 221.9f, 57.7f, 116.2f, 101.7f, 116.2f, 103f, 122.9f, 106f, 221.9f, 145.3f, 222.2f, 200f, 214.2f, 200.3f, 212.9f,
                190f, 210.9f, 184.7f, 207.5f, 181f, 202.2f, 179f, 94.5f, 178.3f, 87.2f, 179f, 81.5f, 181.3f, 78.5f, 184.7f, 76.9f, 189f, 75.9f,
                199.7f, 74.2f, 200.7f, 67.5f, 200.3f, 67.2f, 121.3f, 75.9f, 121.7f, 77.2f, 134f, 79.5f, 138.3f, 84.2f, 141.7f, 90.9f, 143f, 132.2f,
                143f, 181.5f, 143f, 181.9f, 141.7f, 69.2f, 97f, 66.9f, 95f, 66.9f, 85f, 71.2f, 82f, 179.2f, 38f, 181.5f, 36f, 91.2f, 36f, 82.9f, 39f,
                78.9f, 43f, 76.5f, 49f, 75.2f, 57.3f, 67.9f, 57.7f, 66.9f, 56.3f, 67.2f, 1.3f, 75.2f, 1f, 76.5f, 9.7f, 79.5f, 16.3f, 85.2f, 20.7f,
                93.5f, 22.7f, 206.2f, 22.7f, 210.2f, 19.3f, 212.2f, 16f, 213.9f, 1.7f },
            new[] { 171.2f, 253.3f, 170.2f, 266.3f, 167.2f, 277.3f, 162.5f, 287.3f, 156.9f, 295.3f, 150.5f, 301.7f, 140.9f, 308f, 128.2f, 312.3f,
                118.9f, 313.3f, 106.5f, 312.3f, 97.2f, 309.7f, 84.9f, 302.7f, 78.2f, 296.3f, 72.5f, 288.7f, 67.9f, 278.7f, 65.2f, 269f, 64.2f, 256.7f,
                64.5f, 245.3f, 66.9f, 234f, 69.9f, 226.3f, 75.5f, 216.7f, 83.9f, 208f, 91.2f, 203f, 100.2f, 199f, 111.5f, 196.7f, 123.9f, 196.7f,
                131.2f, 198f, 142.2f, 202.3f, 150.5f, 208f, 160.2f, 218.7f, 166.2f, 230f, 169.5f, 240.3f },
            new[] { 161.2f, 252f, 158.2f, 242.7f, 154.5f, 239f, 147.2f, 235.3f, 132.9f, 232.7f, 105.2f, 232.3f, 91.2f, 234.7f, 80.9f, 239.3f, 75.2f,
                247f, 74.2f, 257.7f, 75.2f, 263f, 78.5f, 268.3f, 86.2f, 273.3f, 99.2f, 276.7f, 129.2f, 277.3f, 146.2f, 274.7f, 154.5f, 270.7f, 157.9f,
                267.3f, 160.2f, 262.7f } };

        /// <summary>Makes a picture again. name: the game's; own: it, over its whole frame (w x h, rows from the bottom);
        /// s: its photo (ShotOf); big: for the strip with the eyes, the splash screen it is a piece of.</summary>
        internal static Color32[] Make(string name, Color32[] own, int w, int h, Shot s, Color32[] big = null, int bw = 0, int bh = 0)
        {
            bool m = name.IndexOf("moriarty", StringComparison.OrdinalIgnoreCase) >= 0;
            var t = m ? Moriarty : Sherlock;
            if (name.StartsWith("talk_chara_")) return Lines(own, w, h, s, m);
            if (Glint(name)) return new Color32[w * h];
            if (name.EndsWith("_End")) return Splash(own, w, h, s, t, m);
            if (name.EndsWith("Blur")) return Rush(own, w, h, s, t, m);
            if (name.EndsWith("_Horizontal")) return Eyes(own, w, h, big, bw, bh, s, t, m);
            if (name.StartsWith("BgImgChara_")) return Winner(own, w, h, s, t, m);
            if (name.StartsWith("Result_ImgDirectingAi_")) return Aside(own, w, h, s, t, m);
            if (name.StartsWith("Profile_BgImgAi_")) return Panel(own, w, h, s, t, m);
            if (name.StartsWith("InGameRoleAnnounce_")) return Band(own, w, h, s, t, m, Banner, false);
            return Band(own, w, h, s, t, m, Button, name.StartsWith("BtnRole_Normal") || name.StartsWith("BtnRole_MouseOver"));
        }

        /// <summary>The character in its place in the drawing: the point between its eyes and the size of its head, in the
        /// drawing's pixels.</summary>
        static Color32[] Figure(Shot s, int w, int h, At at, bool m, string drawing)
        {
            var (x, y, head) = Place(m, drawing);
            var to = at.On(x, y);
            return Draw(s, w, h, s.eyes, new Vector2(to.X, h - to.Y), head * at.k / s.head);
        }

        static (float x, float y, float head) Place(bool m, string drawing) => drawing == "book" ? (1030f, 285f, 335f) : drawing == "back" ? (1196f, 335f, 312f) : drawing == "reach" ? (242f, 252f, 325f)
                             : drawing == "front" ? (256f, 178f, 365f) : m ? (243f, 80f, 168f) : (238f, 98f, 160f);

        /// <summary>Where the hand that holds the book is: from the wrist along each finger.</summary>
        static float[] Hand(Shot s, Color32[] fig, int w, int h, At at)
        {
            var a = new float[w * h];
            if (s.hand.Length == 0) return a;
            var (x0, y0, head) = Place(false, "book");
            var to = at.On(x0, y0);
            float k = head * at.k / s.head, size = head * at.k;
            Vector2 On(Vector2 v) => new(to.X + (v.X - s.eyes.X) * k, h - to.Y + (v.Y - s.eyes.Y) * k);
            void Along(Vector2 p, Vector2 q, float wide, float end)
            {
                var d = q - p;
                for (int y = Math.Max(0, (int)(Math.Min(p.Y, q.Y) - wide)); y < Math.Min(h, Math.Max(p.Y, q.Y) + wide); y++)
                    for (int x = Math.Max(0, (int)(Math.Min(p.X, q.X) - wide)); x < Math.Min(w, Math.Max(p.X, q.X) + wide); x++)
                    {
                        var v = new Vector2(x + 0.5f, y + 0.5f);
                        float t = FM.Clamp01(Vector2.Dot(v - p, d) / Math.Max(0.01f, d.LengthSquared()));
                        a[y * w + x] = Math.Max(a[y * w + x], FM.Clamp01((wide + (end - wide) * t - (v - p - d * t).Length()) / (0.01f * size)));
                    }
            }
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 4; j++) Along(On(j == 0 ? s.hand[0] : s.hand[f * 4 + j]), On(s.hand[f * 4 + j + 1]), (j == 0 ? 0.15f : f == 4 && j == 1 ? 0.11f : 0.05f) * size, (j > 0 ? 0.05f : f == 4 ? 0.11f : 0.065f) * size);
            // of what is there, only what has the hand's colours, lighter or darker: not the clothes behind the fingers
            var skin = new System.Collections.Generic.List<Vector3>();
            for (int f = 0; f < 4; f++)
                for (int j = 1; j < 3; j++)
                    for (int k0 = 0; k0 < 3; k0++)
                    {
                        var v = Vector2.Lerp(On(s.hand[f * 4 + j]), On(s.hand[f * 4 + j + 1]), k0 / 3f);
                        if (v.X < 1f || v.Y < 1f || v.X >= w - 1 || v.Y >= h - 1) continue;
                        var c = fig[(int)v.Y * w + (int)v.X];
                        if (c.a > 200) skin.Add(new(c.r, c.g, c.b));
                    }
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] <= 0f) continue;
                var c = new Vector3(fig[i].r, fig[i].g, fig[i].b);
                var off = new System.Collections.Generic.List<float>();
                foreach (var one in skin) off.Add((c - one * FM.Clamp(Vector3.Dot(c, one) / Math.Max(1f, one.LengthSquared()), 0.5f, 1.4f)).Length());
                off.Sort();
                if (off.Count > 0) a[i] *= 1f - FM.SmoothStep(0, 1, (off[off.Count / 4] - 26f) / 22f);      // (a joint may be off the hand: not by the nearest alone)
            }
            return a;
        }

        // ------------------------------------------------------------ the pictures
        static readonly At Whole = new(1f, 0f, 0f);

        /// <summary>The big picture of a splash screen: the game's, with the character in the place of the original.</summary>
        static Color32[] Splash(Color32[] own, int w, int h, Shot s, Tone t, bool m)
        {
            var dst = Scene(own, w, h, m, out _);
            var fig = Figure(s, w, h, Whole, m, m ? "back" : "book");
            Light(fig, t, 0.85f);
            var halo = Halo(fig, w, h, h * 0.02f);
            for (int i = 0; i < dst.Length; i++) dst[i] = Over(fig[i], Over(Tint(t.glow, halo[i] * 0.8f), dst[i]));
            if (!m) Book(dst, own, fig, w, h, Whole, s);
            return dst;
        }

        /// <summary>The splash screen without anyone; where: where that is ours (0 to 1).</summary>
        static Color32[] Scene(Color32[] own, int w, int h, bool m, out float[] where)
        {
            var gone = Grown(w, h, Whole, m ? BackMan : BookMan, m ? 36f : 12f);
            var wide = m ? Grown(w, h, Whole, BackMan, 90f) : Low(gone, w, h, Whole);
            if (!m)                                                             // (the tips of his hair and his coat are orange: nothing else is)
                for (int i = 0; i < gone.Length; i++)
                    if (i % w > w * 0.2f && i % w < w * 0.8f) gone[i] = Math.Max(gone[i], FM.Clamp01((own[i].r - own[i].b - 15f) / 25f));
            if (!m) gone = wide;
            where = wide;
            var drawn = Rows(own, w, h, m ? 1700 : 1500, 1960);
            if (!m) Meet(drawn, own, gone, w, h, 600f, 760f);
            if (!m) { Ground(drawn, w, h, Whole, 500f, 1450f, 100f, Px.C(190, 240, 228, 255), Px.C(40, 190, 190, 255)); Data(drawn, w, h, Whole); }
            var dst = new Color32[w * h];
            for (int i = 0; i < dst.Length; i++) dst[i] = Blend(own[i], drawn[i], gone[i]);
            if (m)                                                              // (the smoke goes on a little into the game's)
            {
                var smoke = Smokes(own, w, h, gone, Whole, 12f, HisSmoke);
                for (int i = 0; i < dst.Length; i++)
                {
                    int x = i % w, y = h - 1 - i / w;
                    float k = 1f - 0.55f * FM.SmoothStep(0, 1, (x - 640f) / 260f), lamp = FM.Clamp01(1f - Dist(x, y, 1190f, 290f) / 260f);
                    var c = smoke[i];
                    dst[i] = Over(Px.C(B(c.r), B(c.g * k), B(c.b * k), (byte)(c.a * wide[i])), Over(Px.C(160, 84, 14, B(110f * lamp * lamp * wide[i])), dst[i]));      // (pink turns red, and the lamp's glow is behind his head)
                }
            }
            if (!m) Bolt(dst, w, h, Whole, LoopEnd, 5f);
            return dst;
        }

        /// <summary>The same picture rushing in: smeared from the head outwards, like the game's.</summary>
        static Color32[] Rush(Color32[] own, int w, int h, Shot s, Tone t, bool m)
        {
            var at = new At(w / 2048f, 0f, 0f);
            var fig = Figure(s, w, h, at, m, m ? "back" : "book");
            Light(fig, t, 0.85f);
            var halo = Halo(fig, w, h, h * 0.05f);                              // the role's light rushes with it, and what was behind him
            var gone = Grown(w, h, at, m ? BackMan : BookMan, 30f * at.k);     // (only where the original was: the rest is in the game's)
            var around = m ? Smokes(own, w, h, gone, at, 12f, HisSmoke) : new Color32[w * h];
            if (!m) { Data(around, w, h, at); foreach (var b in AllBolts) Bolt(around, w, h, at, b, 9f); }
            for (int i = 0; i < fig.Length; i++) fig[i] = Over(fig[i], Over(Tint(t.glow, halo[i] * 0.8f), Px.C(around[i].r, around[i].g, around[i].b, (byte)(around[i].a * 0.6f * gone[i]))));
            const int N = 48;
            float cx = (m ? 1130f : 1030f) * at.k, cy = h - 285f * at.k;
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0, all = 0;
                    // (streaks: each direction from the head reaches its own way)
                    float turn = (float)Math.Atan2(y - cy, x - cx), reach = 0.4f + 0.3f * Noise(turn * 7f + 40f, 3f);
                    for (int k = 0; k < N; k++)
                    {
                        float z = 1f - reach * k / N, part = 1f - 0.6f * k / N;
                        var c = Read(fig, w, h, cx + (x - cx) * z, cy + (y - cy) * z);
                        float ca = c.a / 255f * part;
                        r += c.r * ca; g += c.g * ca; b += c.b * ca; a += ca; all += part;
                    }
                    // over the streaks of the bolts, or of the smoke, in the game's
                    var o = own[y * w + x];
                    float far = FM.SmoothStep(0, 1, (Dist(x, y, cx, h * 0.45f) / h - 0.25f) / 0.5f);
                    o.a = (byte)(o.a * far * (m ? FM.Clamp01((o.r - Math.Max(o.g, o.b) - 25f) / 50f) : FM.Clamp01((o.b - o.r - 5f) / 25f) * FM.Clamp01((Lum(o) - 70f) / 40f)));
                    dst[y * w + x] = a <= 0f ? o : Over(Px.C((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / all * 255f)), o);
                }
            return dst;
        }

        /// <summary>The strip with the eyes: a piece of the splash screen, soft at the top and the bottom like the game's.</summary>
        static Color32[] Eyes(Color32[] own, int w, int h, Color32[] big, int bw, int bh, Shot s, Tone t, bool m)
        {
            var at = m ? new At(3.8454f, -3380.6f, -1021.5f) : new At(3.0866f, -2125.1f, -638.1f);
            var fig = Figure(s, w, h, at, m, m ? "back" : "book");
            Light(fig, t, 0.7f);
            var halo = Halo(fig, w, h, h * 0.05f);
            var scene = Scene(big, bw, bh, m, out var where);
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float edge = FM.SmoothStep(0, 1, (Math.Min(y, h - 1 - y) - h * 0.03f) / (h * 0.16f));
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    // (the game's, where the splash screen's is too)
                    float bx = (x + 0.5f - at.x) / at.k * bw / 2048f - 0.5f, by = bh - (h - y - 0.5f - at.y) / at.k * bw / 2048f - 0.5f;
                    var o = Roster.Bilinear(scene, bw, bh, bx, by);
                    float lit = FM.Clamp01((Math.Max(o.r, Math.Max(o.g, o.b)) - 14f) / 170f);      // (that one is on black, the strip on nothing)
                    o.a = (byte)(o.a * edge * lit);
                    if (lit > 0f) { o.r = B(o.r / lit); o.g = B(o.g / lit); o.b = B(o.b / lit); }
                    var back = Blend(own[i], o, where[FM.Clamp((int)(by + 0.5f), 0, bh - 1) * bw + FM.Clamp((int)(bx + 0.5f), 0, bw - 1)]);
                    var c = Over(Tint(t.glow, halo[i] * 0.8f), back);
                    c.a = (byte)Math.Max(c.a * edge, back.a);
                    var f = fig[i];
                    f.a = (byte)(f.a * edge);
                    dst[i] = Over(f, c);
                }
            }
            return dst;
        }

        /// <summary>The winner across the Results screen: sinking into the role's colours, with the game's bolts, shards or
        /// flames around.</summary>
        static Color32[] Winner(Color32[] own, int w, int h, Shot s, Tone t, bool m)
        {
            var at = m ? new At(1.296f, 32.2f, -23.8f) : new At(1.1724f, -799f, -77.9f);
            var fig = Figure(s, w, h, at, m, m ? "front" : "book");
            Light(fig, t, 0.6f);
            var field = new At(1.1724f, -799f, -77.9f);                         // (the shards are the same in both)
            var gone = m ? new float[w * h] : Grown(w, h, at, BookMan, 40f);
            // from here on the game's is clear of the character: the rest is that again
            if (m) for (int i = 0; i < gone.Length; i++) gone[i] = 1f - FM.SmoothStep(0, 1, (i % w / (float)w - 0.62f) / 0.12f);
            else gone = Low(gone, w, h, at);
            var drawn = Rows(own, w, h, (int)(w * 0.68f), (int)(w * 0.9f));
            if (!m) Meet(drawn, own, gone, w, h, 560f, 760f);
            Ground(drawn, w, h, field, 640f, 1900f, 60f, m ? Px.C(250, 214, 196, 255) : Px.C(196, 236, 236, 255), m ? Px.C(196, 104, 66, 255) : Px.C(60, 180, 190, 255), m ? 0.42f : 0.6f);
            if (!m) Data(drawn, w, h, field, 0.5f);
            var dst = new Color32[w * h];
            for (int i = 0; i < dst.Length; i++) dst[i] = Blend(own[i], drawn[i], gone[i]);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float u = (x + 0.5f) / w;
                    float side = FM.SmoothStep(0, 1, u / 0.09f) * (1f - 0.45f * FM.SmoothStep(0, 1, (u - 0.2f) / 0.25f)), v = (y + 0.5f) / h;
                    fig[i].a = (byte)(fig[i].a * side * (0.55f + 0.45f * FM.SmoothStep(0, 1, (1f - v) / 0.2f)));
                }
            var under = (Color32[])dst.Clone();
            if (m) Burn(dst, fig, w, h, t);
            else { var halo = Halo(fig, w, h, h * 0.02f); for (int i = 0; i < dst.Length; i++) dst[i] = Over(Tint(t.glow, halo[i] * 0.7f), dst[i]); }
            for (int i = 0; i < dst.Length; i++) dst[i] = Over(fig[i], dst[i]);
            if (!m) Book(dst, own, fig, w, h, at, s);
            // the shards at the bottom fly in front, and the colour rises
            for (int y = 0; y < h * 0.45f; y++)
            {
                float low = 1f - FM.SmoothStep(0, 1, (y + 0.5f) / (h * 0.45f));
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (fig[i].a == 0) continue;
                    var c = under[i];
                    float shard = FM.Clamp01((Lum(c) - 165f) / 50f) * FM.Clamp01(c.a / 90f);
                    var k = Mix(dst[i], Px.C(c.r, c.g, c.b, dst[i].a), Math.Max(shard, low * 0.55f));
                    dst[i] = k;
                }
            }
            return dst;
        }

        /// <summary>The winner beside the newspaper: only in the role's colour, with its glow.</summary>
        static Color32[] Aside(Color32[] own, int w, int h, Shot s, Tone t, bool m)
        {
            var at = m ? Whole : new At(0.9346f, -695.5f, -59.8f);
            var fig = Figure(s, w, h, at, m, m ? "front" : "book");
            TwoTone(fig, t);
            var dst = new Color32[w * h];
            if (m) Burn(dst, fig, w, h, t);
            else
            {
                float[] gone = Grown(w, h, at, BookMan, 26f), glow = Grown(w, h, at, BookMan, 160f);     // (and the glow it had around)
                var halo = Halo(fig, w, h, h * 0.02f);
                for (int i = 0; i < dst.Length; i++) { var c = own[i]; c.a = (byte)(c.a * (1f - gone[i]) * FM.Clamp01((c.a - 45f) / 45f)); c.a = (byte)(c.a * (1f - glow[i] * (1f - FM.SmoothStep(0, 1, (own[i].a - 110f) / 60f)))); dst[i] = Over(Tint(t.glow, halo[i] * 0.7f), c); }
            }
            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y + 0.5f) / h, soft = (0.6f + 0.4f * FM.SmoothStep(0, 1, v / 0.15f)) * (1f - 0.3f * FM.SmoothStep(0, 1, (v - 0.7f) / 0.3f));
                for (int x = 0; x < w; x++) { int i = y * w + x; fig[i].a = (byte)(fig[i].a * soft); dst[i] = Over(fig[i], dst[i]); }
            }
            if (!m) Book(dst, own, fig, w, h, at, s);
            return dst;
        }

        /// <summary>The Profile's tall panel: the paper with its letters, the role's colour, the character and, over it, the
        /// emblem the game has there.</summary>
        static Color32[] Panel(Color32[] own, int w, int h, Shot s, Tone t, bool m)
        {
            var fig = Figure(s, w, h, m ? new At(0.9989f, -864.7f, -105.6f) : Whole, m, m ? "back" : "reach");
            Light(fig, t, 0.5f);
            var halo = Halo(fig, w, h, h * 0.015f);
            var dst = new Color32[w * h];
            var front = new Color32[w * h];
            if (!m) { Stream(front, w, h, Whole, 40f, 330f, 457f, 24f, 330); Stream(front, w, h, Whole, 240f, 452f, 206f, 12f, 190); }
            var mark = new float[w * h];
            Fill(mark, w, h, new At(1f, 256f, 0f), 1f, m ? Eye : Owl);
            Fill(mark, w, h, new At(1f, m ? 259f : 258f, 0f), -1f, m ? Eye : Owl);     // (their middle is just past where the outlines start)
            var gone = m ? Grown(w, h, Whole, BackPanelMan, 36f) : null;
            var name = new float[w * h];
            Fill(name, w, h, Whole, 1f, m ? Mo : She);
            var smoke = m ? Smokes(own, w, h, new float[w * h], Whole, 72f, PanelSmoke) : null;
            for (int y0 = 0; y0 < h; y0++)
            {
                int y = h - 1 - y0;                                             // from the top
                float v = (y + 0.5f) / h, sink = FM.SmoothStep(0, 1, (v - 0.52f) / 0.36f);
                var plain = m ? Px.C(111, 57, 56, 255) : Px.C(74, 124, 118, 255);
                for (int x = 0; x < w; x++)
                {
                    int i = y0 * w + x;
                    if (own[i].a == 0) continue;
                    float paper = FM.Clamp01((411f - x - y) + 0.5f);
                    var b = own[(h - 1 - y) * w + 52 + (x * 7 + y * 3) % 8];
                    if (m || Lum(b) < 170f) b = Px.C(222, 214, 206, 255);
                    b = Mix(b, plain, name[i]);
                    // the role's colour, and Moriarty's smoke
                    var deep = m ? Mix(Mix(plain, Px.C(58, 18, 24, 255), FM.Clamp01(1.3f - Dist(x, y, 100f, 330f) / 260f) * 0.75f), Px.C(150, 74, 44, 255), FM.Clamp01(1.1f - Dist(x, y, 400f, 150f) / 260f)) : plain;
                    b = Mix(deep, b, paper);
                    if (m) b = Mix(b, Px.C(smoke[i].r, smoke[i].g, smoke[i].b, 255), smoke[i].a / 255f * (1f - 0.55f * paper));
                    var back = m ? Mix(own[i], b, gone[i]) : b;
                    var c = Over(fig[i], Over(Tint(t.glow, halo[i] * 0.6f), Px.C(back.r, back.g, back.b, 255)));
                    // down there it sinks into the dark behind the emblem
                    c = Mix(c, m ? Px.C(84, 34, 38, 255) : Px.C(44, 88, 86, 255), sink * 0.82f);
                    if (m)
                    {
                        var o = own[i];
                        float lit = FM.Clamp01((o.r - 165f) / 50f) * FM.Clamp01((105f - o.g) / 40f) * In(x, y, 190, 350, 462, 470, 30);
                        c = Mix(c, o, lit);
                    }
                    // the lights in front, and the emblem
                    if (!m) c = Mix(c, front[i], front[i].a / 255f);
                    c = Mix(c, m ? Px.C(248, 232, 226, 255) : Px.C(228, 250, 246, 255), mark[i]);
                    c.a = own[i].a;
                    dst[i] = c;
                }
            }
            return dst;
        }

        /// <summary>A banner with the role's name, the character and the emblem: where things are in it (pixels from the top
        /// left). reach, back: where Sherlock's drawing and Moriarty's fall in it; owl, eye: where their emblems do, and middle: the
        /// emblem's; slash: the slanted edge of the paper crosses x = slash - y; strip: where the buttons' lower strip starts,
        /// which hardly lets the character through.</summary>
        sealed class Layout { public At reach, back, owl, eye; public float top, bottom, slash, middle, strip; public int left, right; }
        static readonly Layout Banner = new() { reach = new(1.4924f, 902f, -182.9f), back = new(1.3883f, -223.7f, -300.2f), owl = new(2.0753f, 1753.7f, -1339f), eye = new(1.8232f, 1755.2f, -1145.9f),
            top = 114f, bottom = 398f, slash = 1324f, middle = 1750f, strip = 9999f, left = 0, right = 2048 };
        static readonly Layout Button = new() { reach = new(0.5036f, 127.3f, -22.5f), back = new(0.5181f, -323.7f, -79.1f), owl = new(0.5838f, 401.1f, -333.2f), eye = new(0.5296f, 400.5f, -284.3f),
            top = 74f, bottom = 183f, slash = 184f, middle = 400f, strip = 154f, left = 12, right = 500 };

        static Color32[] Band(Color32[] own, int w, int h, Shot s, Tone t, bool m, Layout l, bool twoTone)
        {
            var at = m ? l.back : l.reach;
            float k = at.k;
            var fig = Figure(s, w, h, at, m, m ? "back" : "reach");
            if (!twoTone) Light(fig, t, 0.45f);
            var halo = Halo(fig, w, h, 10f * k);
            // the original: its outline in the Profile's panel (from where Moriarty's falls in his splash screen)
            var panel = m ? new At(k / 0.9989f, at.x + 864.7f * k / 0.9989f, at.y + 105.6f * k / 0.9989f) : at;
            var gone = Mask(w, h, panel, m ? BackPanelMan : ReachMan, 2.5f * k);
            if (!m)                                                             // (his hair's tips: nothing else there is orange)
                for (int y = (int)l.top; y < l.bottom; y++)
                    for (int x = (int)(l.slash - y) + 3; x < l.middle; x++)
                    {
                        int i = (h - 1 - y) * w + x;
                        bool near = x < l.slash - y + 30f * k;                  // (the paper is a little orange)
                        gone[i] = Math.Max(gone[i], FM.Clamp01((own[i].r - own[i].b - (near ? 30f : y > l.strip ? 25f : -12f)) / 20f));
                    }
            var dst = (Color32[])own.Clone();
            // the banner's own colour, above the strip and in it (the emblem is lighter than what is behind it)
            Color32 Row(int y, bool half)
            {
                int from = (int)(w * 0.72f), to = (int)(w * 0.93f);
                var row = new Color32[to - from]; var keys = new float[to - from];
                for (int x = from; x < to; x++) { row[x - from] = own[(h - 1 - y) * w + x]; keys[x - from] = Lum(row[x - from]); }
                Array.Sort(keys, row);
                return row[half ? row.Length / 2 : row.Length / 5];
            }
            Color32 Behind(float y0, float y1)
            {
                var all = new System.Collections.Generic.List<Color32>();
                for (int y = (int)y0 + 2; y < (int)y1 - 2; y++) all.Add(Row(y, y0 >= l.strip));
                all.Sort((a, b) => Lum(a).CompareTo(Lum(b)));
                return all[all.Count / 3];
            }
            bool strip = l.strip < l.bottom;
            var backs = (Behind(l.top, Math.Min(l.strip, l.bottom)), strip ? Behind(l.strip, l.bottom) : default);
            var mark = new float[w * h];
            Fill(mark, w, h, m ? l.eye : l.owl, -1f, m ? Eye : Owl);
            Color32 Marks(float y0, float y1)                                   // the emblem's own colour: the lightest there
            {
                var all = new System.Collections.Generic.List<Color32>();
                for (int y = (int)y0 + 2; y < (int)y1 - 2; y++)
                    for (int x = (int)l.middle; x < l.middle + 60f * (m ? l.eye : l.owl).k; x++)
                    {
                        int i = (h - 1 - y) * w + x, j = (h - 1 - y) * w + (int)(2f * l.middle) - x;
                        if (mark[j] >= 1f) all.Add(own[i]);
                    }
                all.Sort((a, b) => Lum(a).CompareTo(Lum(b)));
                return all.Count > 0 ? all[all.Count / 2] : default;
            }
            var marks = (Marks(l.top, Math.Min(l.strip, l.bottom)), strip ? Marks(l.strip, l.bottom) : default);
            if (twoTone) Fade(fig, backs.Item1, marks.Item1);
            for (int y = (int)l.top; y < l.bottom; y++)
            {
                bool low = y >= l.strip + (twoTone ? 1f : 0f);                  // (the paler ones have it a row lower)
                var plain = strip && Math.Abs(y - l.strip) < 5f ? Row(y, false) : low ? backs.Item2 : backs.Item1;     // (a line is between the two)
                float edge = l.slash - y - 0.5f;                                // (the slope is of 45 degrees)
                for (int x = l.left; x < l.right; x++)
                {
                    int i = (h - 1 - y) * w + x;
                    if (own[i].a == 0) continue;
                    float px = x + 0.5f, dim = low ? 0.13f : 1f, over = FM.Clamp01(px - edge + 0.5f);
                    if (!m && !strip && over < 1f && gone[i] > 0f) dst[i] = Mix(own[i], Paper(own, w, h - 1 - y, x), gone[i]);
                    if (m && over < 1f && px > w * (strip ? 0.04f : 0.38f))
                    {
                        // his hair over the paper, faint: clean paper, but for the letters of the name
                        var clean = strip ? Px.C(222, 214, 206, 255) : Paper(own, w, h - 1 - y, x);
                        if (low) clean = Mix(plain, clean, 0.5f);
                        float ink = (Lum(clean) - Lum(own[i])) / Math.Max(1f, Lum(clean) - Lum(backs.Item1));
                        float letter = px > (strip ? 92f : w * 0.466f) || low || !strip && y < 150 && px > w * 0.4f ? 0f : FM.SmoothStep(0, 1, (ink - 0.4f) / 0.35f);
                        // (the buttons darken to their sides)
                        if (strip) clean = Mix(Px.C(88, 86, 92, 255), clean, FM.SmoothStep(0, 1, (px - 6f) / 26f));
                        if (!strip || px > 34f) dst[i] = Mix(clean, own[i], strip ? letter : Math.Max(letter, 1f - FM.Clamp01((px - w * 0.38f) / 60f)));
                    }
                    // what the original covered: the other half of the emblem, and the role's colour with its lights
                    float mid = 1f - FM.SmoothStep(0, 1, (px - l.middle + 70f * panel.k) / (60f * panel.k)), out0 = Math.Max(gone[i], mid * (m ? over : strip ? FM.SmoothStep(0, 1, (px - 145f) / 45f) : 0f));     // (the lights beside Sherlock fade out)
                    var back = dst[i];
                    if (out0 > 0f && over > 0f)
                    {
                        var b = plain;                                          // (nothing but its colour and the emblem there)
                        b = Mix(b, low ? marks.Item2 : marks.Item1, mark[i]);
                        back = Mix(dst[i], b, out0 * over);
                    }
                    var f = fig[i];
                    f.a = (byte)(f.a * dim * (twoTone ? 0.8f : 1f) * (m || strip ? over : 1f));
                    var c = Over(f, Over(Tint(twoTone ? t.bright : t.glow, halo[i] * (twoTone ? 0.12f : 0.4f) * dim * over), Px.C(back.r, back.g, back.b, 255)));
                    c.a = own[i].a;
                    dst[i] = c;
                }
            }
            return dst;
        }

        /// <summary>The Random button, with the two of them: their photos, or null for one that stays as the game's.
        /// What was behind them goes on from its sides: Sherlock's data and Moriarty's red moon.</summary>
        internal static Color32[] Both(string name, Color32[] own, int w, int h, Shot sherlock, Shot moriarty)
        {
            var l = Button;
            At reach = new(0.362f, 134.2f, 25.6f), back = new(0.3212f, -27.7f, -21.6f), panel = new(0.3216f, 250.4f, 12.4f);
            bool faded = !name.StartsWith("BtnRole_Select");
            var his = Grown(w, h, reach, ReachMan, 4f);                         // where the game's Sherlock is, in front of Moriarty
            Fill(his, w, h, Whole, 1f, new[] { new[] { 158f, 138, 180, 138, 180, 184, 158, 184 } });    // (and the end of his coat)
            if (moriarty == null)                                               // the game's Moriarty ends where Sherlock was: in strokes, not in a line
                for (int v = (int)l.top; v < l.bottom; v++)
                    for (int x = 262; x < 370; x++)
                    {
                        float a = x * 0.92f + v * 0.39f, b = v * 0.92f - x * 0.39f, ragged = Noise(a / 22f, b / 6f) * 0.6f + Noise(a / 8f, b / 2.2f) * 0.4f;
                        int i = (h - 1 - v) * w + x;
                        float low = FM.Clamp01((294f + 62f * ragged - x) / 5f) * FM.SmoothStep(0, 1, (v - 104f) / 12f);
                        his[i] = Math.Max(his[i], Math.Max(low, FM.Clamp01((258f + 38f * ragged - x) / 4f)));
                    }
            var gone = new float[w * h];
            if (sherlock != null) for (int i = 0; i < gone.Length; i++) gone[i] = his[i];
            var front = Roster.Blur(his, w, h, 2.5f);                           // (soft where one goes behind the other)
            if (moriarty != null)
            {
                var her = Grown(w, h, panel, BackPanelMan, 4f);
                for (int i = 0; i < gone.Length; i++) gone[i] = Math.Max(gone[i], sherlock != null ? her[i] : her[i] * (1f - front[i]));
            }
            for (int y = 0; y < h; y++)                                         // only inside the frame, past the paper
                for (int x = 0; x < w; x++)
                {
                    float v = h - 1 - y;
                    if (v < l.top || v >= l.bottom || x < l.left || x >= l.right || x + 0.5f < l.slash - v) gone[y * w + x] = 0f;
                }
            gone = Roster.Blur(gone, w, h, 1.6f);
            var behind = Behind(name, own, w, h, l, his, Grown(w, h, panel, BackPanelMan, 4f));
            var dst = (Color32[])own.Clone();
            for (int i = 0; i < dst.Length; i++)
                if (gone[i] > 0f) { var c = Mix(own[i], behind[i], gone[i]); c.a = own[i].a; dst[i] = c; }
            foreach (bool m in new[] { true, false })
            {
                var s = m ? moriarty : sherlock;
                if (s == null) continue;
                var t = m ? Moriarty : Sherlock;
                var fig = Figure(s, w, h, m ? back : reach, m, m ? "back" : "reach");
                if (faded) { bool over = name.StartsWith("BtnRole_MouseOver"); Fade(fig, over ? Px.C(100, 122, 108, 255) : Px.C(64, 72, 72, 255), over ? Px.C(198, 208, 192, 255) : Px.C(140, 146, 146, 255)); }
                else Light(fig, t, 0.45f);
                var halo = Halo(fig, w, h, 3f);
                for (int y = (int)l.top; y < l.bottom; y++)
                    for (int x = l.left; x < l.right; x++)
                    {
                        int i = (h - 1 - y) * w + x;
                        float k = FM.Clamp01(x + 1f - (l.slash - y)) * (y >= l.strip - (faded ? 0f : 1f) ? 0.13f : 1f) * (m && sherlock == null ? 1f - front[i] : 1f);
                        var under = m ? dst[i] : Mix(dst[i], behind[i], fig[i].a / 255f);       // (Sherlock is in front: Moriarty doesn't show through him in the strip)
                        var c = Mix(under, faded ? Px.C(220, 230, 225, 255) : Tint(t.glow, 1f), halo[i] * (faded ? 0.12f : 0.4f) * k);
                        c = Mix(c, fig[i], fig[i].a / 255f * k);
                        c.a = own[i].a;
                        dst[i] = c;
                    }
            }
            return dst;
        }

        /// <summary>A line's portrait, fading out below as the game's do (and Moriarty's hand, at the side). Three times their
        /// size, so it's as sharp as the new characters'.</summary>
        static Color32[] Lines(Color32[] own, int w, int h, Shot s, bool m)
        {
            const int K = 3;
            var fig = Figure(s, w * K, h * K, new At(K, 0f, 0f), m, "lines");
            for (int y = 0; y < h * K; y++)
            {
                float v = 1f - (y + 0.5f) / (h * K), fade = 1f - 0.72f * FM.SmoothStep(0, 1, (v - 0.62f) / 0.14f);
                fade *= 1f - FM.SmoothStep(0, 1, (v - 0.76f) / 0.23f);
                for (int x = 0; x < w * K; x++)
                {
                    float u = (x + 0.5f) / (w * K), side = FM.SmoothStep(0, 1, Math.Min(u, 1f - u) / 0.04f);
                    if (m) side *= 0.5f + 0.5f * FM.SmoothStep(0, 1, (u - 0.16f) / 0.12f);
                    int i = y * w * K + x;
                    fig[i].a = (byte)(fig[i].a * fade * side);
                }
            }
            return fig;
        }

        // ------------------------------------------------------------ what is around the character
        /// <summary>The book Sherlock holds, over him, his hand over it, and the bolts around: the game's.</summary>
        static void Book(Color32[] dst, Color32[] own, Color32[] fig, int w, int h, At at, Shot s)
        {
            var cover = Mask(w, h, at, new[] { Cover }, 1.2f);
            var pages = Mask(w, h, at, new[] { Pages }, 1.2f);
            var bolts = Mask(w, h, at, Bolts, 4f);
            var hand = Hand(s, fig, w, h, at);
            for (int y0 = 0; y0 < h; y0++)
                for (int x = 0; x < w; x++)
                {
                    int i = y0 * w + x;
                    void Put(Color32 c, float k) { if (k > 0f) dst[i] = Mix(dst[i], Px.C(c.r, c.g, c.b, Math.Max(dst[i].a, c.a)), k); }
                    if (cover[i] > 0f)
                    {
                        // the original's glove covered part of it: its pattern goes on, back and forth, and so does its spine
                        const float Spine = 1336f, Shown = 646f;
                        float py = (h - y0 - 0.5f - at.y) / at.k, px = (x + 0.5f - at.x) / at.k, slant = (py - 630f) * 0.57f, left = 1120f + slant, along = px - left;
                        if (along > 70f) { float q = (along - 8f) % 124f; along = 8f + (q < 62f ? q : 124f - q); }
                        var c = Read(own, w, h, at.On(left + along, py).X - 0.5f, h - at.On(0f, py).Y - 0.5f);
                        float on = px - Math.Max(0f, py - Shown) * 0.4f;
                        if (on > Spine - 6f)
                        {
                            float sx = on < 1374f ? on : 1374f - (on - 1374f) * 0.8f, sy = py < Shown ? py : Shown - 1f - (py - Shown) % 8f;
                            var to = at.On(sx, sy);
                            var spine = Read(own, w, h, to.X - 0.5f, h - to.Y - 0.5f);
                            c = Mix(c, Mix(spine, Px.C(8, 24, 44, 255), 0.5f * FM.SmoothStep(0, 1, (on - 1360f) / 50f)), FM.SmoothStep(0, 1, (on - Spine + 6f) / 6f));
                        }
                        Put(c, cover[i]);
                    }
                    if (pages[i] > 0f)
                    {
                        // (and the end of the other cover)
                        float py = (h - y0 - 0.5f - at.y) / at.k, px = (x + 0.5f - at.x) / at.k, k = FM.SmoothStep(0, 1, (py - 600f) / 8f) * FM.SmoothStep(0, 1, (px - 1382f) / 6f) * FM.SmoothStep(0, 1, (1416f + (py - 600f) * 0.15f - px) / 5f);
                        var to = at.On(px + 30f, py - 42f);
                        Put(k > 0f ? Mix(own[i], Read(own, w, h, to.X - 0.5f, h - to.Y - 0.5f), k) : own[i], pages[i]);
                    }
                    if (hand[i] > 0f) Put(fig[i], hand[i] * fig[i].a / 255f);
                    if (bolts[i] > 0f)
                    {
                        var o = own[i];
                        Put(o, bolts[i] * FM.SmoothStep(0, 1, (Math.Min(o.g, o.b) - 175f) / 55f) * FM.Clamp01((o.b - o.r + 24f) / 24f));
                    }
                }
        }

        /// <summary>Flames around the character, rising from its outline.</summary>
        static void Burn(Color32[] dst, Color32[] fig, int w, int h, Tone t)
        {
            var halo = Halo(fig, w, h, h * 0.018f);
            float q = h / 1024f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float best = 0f;
                    for (int k = 0; k < 9; k++)
                    {
                        float up = k * 9f * q, wave = (Noise(x / (34f * q) + k * 0.13f, (y - up * 0.4f) / (46f * q)) - 0.5f) * (10f * q + up) * 0.9f;
                        var c = Read(fig, w, h, x + wave, y - up);
                        float lick = Noise((x - y * 0.3f) / (13f * q) + 50f, y / (40f * q)) * 0.55f + Noise((x - y * 0.4f) / (4.5f * q), y / (20f * q)) * 0.45f;
                        best = Math.Max(best, c.a / 255f * FM.Clamp01((lick * 1.6f - 0.2f - k / 9f) * 1.9f));
                    }
                    int i = y * w + x;
                    float a = Math.Max(best * 0.8f, halo[i] * 0.5f);
                    if (a > 0.01f) dst[i] = Over(Tint(Vector3.Lerp(new Vector3(196, 62, 34), new Vector3(240, 120, 70), best * 0.6f), a * 0.9f), dst[i]);
                }
        }

        /// <summary>Between two colours that may be see-through.</summary>
        static Color32 Blend(Color32 a, Color32 b, float k)
        {
            float x = a.a * (1f - k), y = b.a * k, all = x + y;
            return all <= 0f ? default : Px.C(B((a.r * x + b.r * y) / all), B((a.g * x + b.g * y) / all), B((a.b * x + b.b * y) / all), B(all));
        }

        /// <summary>Which pixels are inside any of the outlines (0 to 1, soft over so many pixels).</summary>
        static float[] Mask(int w, int h, At at, float[][] outlines, float soft)
        {
            var a = new float[w * h];
            foreach (var o in outlines) Fill(a, w, h, at, 1f, new[] { o });
            return soft < 1f ? a : Roster.Blur(a, w, h, soft * 0.5f);
        }

        /// <summary>The same, all of the outlines and soft only outside them.</summary>
        static float[] Grown(int w, int h, At at, float[][] outlines, float soft)
        {
            var a = Mask(w, h, at, outlines, soft);
            var inside = Mask(w, h, at, outlines, 0f);                          // (whole up to the picture's edges too)
            for (int i = 0; i < a.Length; i++) a[i] = Math.Max(inside[i], FM.Clamp01(a[i] * 2f));
            return a;
        }

        /// <summary>Adds a shape to a mask: its outlines, one inside another being holes. flip: -1 turns it over
        /// sideways.</summary>
        static void Fill(float[] a, int w, int h, At at, float flip, float[][] outlines)
        {
            const int Rows = 4;                                                 // (of each pixel, for smooth edges)
            var sides = new System.Collections.Generic.List<(Vector2 p, Vector2 q)>();
            float low = h, high = 0f;
            foreach (var o in outlines)
                for (int k = 0, n = o.Length / 2; k < n; k++)
                {
                    Vector2 p = at.On(o[k * 2] * flip, o[k * 2 + 1]), q = at.On(o[(k + 1) % n * 2] * flip, o[(k + 1) % n * 2 + 1]);
                    sides.Add((p, q));
                    low = Math.Min(low, p.Y); high = Math.Max(high, p.Y);
                }
            var cross = new System.Collections.Generic.List<float>();
            for (int y = Math.Max(0, (int)low); y < Math.Min(h, (int)high + 1); y++)
            {
                int row = (h - 1 - y) * w;
                for (int r = 0; r < Rows; r++)
                {
                    float at0 = y + (r + 0.5f) / Rows;
                    cross.Clear();
                    foreach (var (p, q) in sides)
                        if (p.Y <= at0 != q.Y <= at0) cross.Add(p.X + (at0 - p.Y) / (q.Y - p.Y) * (q.X - p.X));
                    cross.Sort();
                    for (int k = 0; k + 1 < cross.Count; k += 2)
                    {
                        float from = Math.Max(0f, cross[k]), to = Math.Min(w, cross[k + 1]);
                        for (int x = (int)from; x < to; x++) a[row + x] = Math.Min(1f, a[row + x] + (Math.Min(x + 1, to) - Math.Max(x, from)) / Rows);
                    }
                }
            }
        }

        static float Dist(float x, float y, float cx, float cy) => FM.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

        /// <summary>1 inside a box, fading out at its edge.</summary>
        static float In(float x, float y, float x0, float y0, float x1, float y1, float soft) =>
            FM.Clamp01(Math.Min(Math.Min(x - x0, x1 - x), Math.Min(y - y0, y1 - y)) / soft);

        static float Hash(int x, int y) { uint n = (uint)(x * 374761393 + y * 668265263); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }

        static float Noise(float x, float y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = FM.SmoothStep(0, 1, x - ix), fy = FM.SmoothStep(0, 1, y - iy);
            float a = Hash(ix, iy) * (1 - fx) + Hash(ix + 1, iy) * fx, b = Hash(ix, iy + 1) * (1 - fx) + Hash(ix + 1, iy + 1) * fx;
            return a * (1 - fy) + b * fy;
        }

        /// <summary>The paper of the banner, from its clean left end, back and forth.</summary>
        static Color32 Paper(Color32[] own, int w, int y, int x)
        {
            int n = (int)(w * 0.045f), k = x % (2 * n);
            return own[y * w + (k < n ? k : 2 * n - 1 - k)];
        }

        // ------------------------------------------------------------ painting
        /// <summary>The photo on an empty picture: its point from at the point to, k times its size.</summary>
        static Color32[] Draw(Shot s, int w, int h, Vector2 from, Vector2 to, float k)
        {
            var dst = new Color32[w * h];
            float fx = from.X, fy = from.Y, tx = to.X, ty = to.Y;
            for (int y = 0; y < h; y++)
            {
                float sy = fy + (y + 0.5f - ty) / k - 0.5f;
                if (sy < 0f || sy > s.h - 1) continue;
                for (int x = 0; x < w; x++)
                {
                    float sx = fx + (x + 0.5f - tx) / k - 0.5f;
                    if (sx < 0f || sx > s.w - 1) continue;
                    dst[y * w + x] = Roster.Sample(s.px, s.w, s.h, sx, sy, 1f / k);
                }
            }
            return dst;
        }

        static void Light(Color32[] px, Tone t, float k)
        {
            float r = 1 + (t.light.X - 1) * k, g = 1 + (t.light.Y - 1) * k, b = 1 + (t.light.Z - 1) * k;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.a == 0) continue;
                px[i] = Px.C(B(c.r * r), B(c.g * g), B(c.b * b), c.a);
            }
        }

        /// <summary>As in the buttons that aren't picked: between their dark and their light, with a little of its own
        /// colours.</summary>
        static void Fade(Color32[] px, Color32 dark, Color32 light)
        {
            dark = Mix(dark, Px.C(0, 0, 0, 255), 0.4f);
            light = Mix(light, Px.C(255, 255, 255, 255), 0.3f);
            for (int i = 0; i < px.Length; i++)
                if (px[i].a > 0) { byte a = px[i].a; px[i] = Mix(Mix(dark, light, (float)Math.Pow(Lum(px[i]) / 255f, 0.7)), px[i], 0.18f); px[i].a = a; }
        }

        static void TwoTone(Color32[] px, Tone t)
        {
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.a == 0) continue;
                float l = Lum(c) / 255f;
                l = 0.35f * l + 0.65f * l * l * (3f - 2f * l);                  // (strong lights and shadows)
                var v = l < 0.5f ? Vector3.Lerp(t.dark, t.mid, l * 2f) : Vector3.Lerp(t.mid, t.bright, l * 2f - 1f);
                px[i] = Px.C(B(v.X), B(v.Y), B(v.Z), c.a);
            }
        }

        /// <summary>A glow around the character (0 to 1), worked out at a quarter of the size.</summary>
        static float[] Halo(Color32[] fig, int w, int h, float size)
        {
            const int Q = 4;
            int qw = (w + Q - 1) / Q, qh = (h + Q - 1) / Q;
            var a = new float[qw * qh];
            for (int y = 0; y < qh; y++) for (int x = 0; x < qw; x++) a[y * qw + x] = fig[Math.Min(h - 1, y * Q + 1) * w + Math.Min(w - 1, x * Q + 1)].a / 255f;
            a = Roster.Blur(a, qw, qh, size / Q);
            var o = new float[w * h];
            for (int y = 0; y < h; y++)
            {
                float fy = Math.Max(0f, (y - 1.5f) / Q); int y0 = Math.Min(qh - 1, (int)fy), y1 = Math.Min(qh - 1, y0 + 1); fy -= y0;
                for (int x = 0; x < w; x++)
                {
                    float fx = Math.Max(0f, (x - 1.5f) / Q); int x0 = Math.Min(qw - 1, (int)fx), x1 = Math.Min(qw - 1, x0 + 1); fx -= x0;
                    float up = a[y0 * qw + x0] * (1 - fx) + a[y0 * qw + x1] * fx, down = a[y1 * qw + x0] * (1 - fx) + a[y1 * qw + x1] * fx;
                    o[y * w + x] = up * (1 - fy) + down * fy;
                }
            }
            return o;
        }

        static Color32 Read(Color32[] px, int w, int h, float x, float y) =>
            x < 0f || y < 0f || x > w - 1 || y > h - 1 ? Px.C(0, 0, 0, 0) : px[(int)(y + 0.5f) * w + (int)(x + 0.5f)];

        static byte B(float v) => v <= 0f ? (byte)0 : v >= 255f ? (byte)255 : (byte)(v + 0.5f);
        static float Lum(Color32 c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        static Color32 Tint(Vector3 c, float a) => Px.C(B(c.X), B(c.Y), B(c.Z), B(a * 255f));
        static Color32 Mix(Color32 a, Color32 b, float k) =>
            Px.C(B(a.r + (b.r - a.r) * k), B(a.g + (b.g - a.g) * k), B(a.b + (b.b - a.b) * k), B(a.a + (b.a - a.a) * k));

        /// <summary>f over b, both with their transparency.</summary>
        static Color32 Over(Color32 f, Color32 b)
        {
            if (f.a == 255 || b.a == 0) return f;
            if (f.a == 0) return b;
            float fa = f.a / 255f, ba = b.a / 255f * (1f - fa), a = fa + ba;
            return Px.C(B((f.r * fa + b.r * ba) / a), B((f.g * fa + b.g * ba) / a), B((f.b * fa + b.b * ba) / a), B(a * 255f));
        }
    }
}
