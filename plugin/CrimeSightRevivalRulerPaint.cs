// CRIMESIGHT Revival - Sherlock's and Moriarty's banner at the start with another model: the painting (pixels only, on another
// thread).
//
// The game's picture with the model (RulerPictures.Announced) where the original was. The banner, the emblem and the
// letters stay the game's, and what the character covered of them is drawn whole, from its outlines.
using System;
using System.Collections.Generic;
using Color32 = UnityEngine.Color32;
using Vector2 = System.Numerics.Vector2;      // .NET's, not the game's: those call into the game, which closes it from another thread
using Vector3 = System.Numerics.Vector3;

namespace CrimeSightRevival.Mods
{
    static class RulerPaint
    {
        // ------------------------------------------------------------ the game's drawing
        // What is where, in the pixels (from the top left) of the panel of their Profile, where the same drawing is whole.

        /// <summary>Where a drawing falls in a picture: k times its size, moved by x, y.</summary>
        readonly struct At
        {
            public readonly float k, x, y;
            public At(float k, float x, float y) { this.k = k; this.x = x; this.y = y; }
            public Vector2 On(float px, float py) => new(px * k + x, py * k + y);
        }

        // Moriarty from behind, in their Profile's panel
        static readonly float[][] BackPanelMan = {
            new[] { 50f, 115, 90, 122, 94, 78, 120, 72, 140, 45, 165, 45, 188, 78, 208, 50, 228, 0, 250, 50, 262, 105, 300, 103, 325, 113, 348, 130, 376, 82, 388, 138, 432, 138,
                    446, 180, 440, 290, 408, 338, 378, 330, 372, 388, 430, 398, 462, 440, 462, 1024, 50, 1024 } };

        // The emblems' right half (the left one is the same), in the Profile's panel, from their middle
        static readonly float[][] Owl = {
            new[] { 194f, 680.97f, 195f, 681.27f, 195f, 682.27f, 194f, 683.47f, 194f, 685.97f, 188f, 705.47f, 186f, 708.47f, 182.8f, 717.9f, 177f,
                728.79f, 157.8f, 733.94f, 133.8f, 736.79f, 123.2f, 737.12f, 122f, 737.76f, 122.2f, 738.4f, 125.8f, 738.73f, 145.8f, 738.73f, 169.8f,
                737.76f, 170.2f, 737.12f, 171.8f, 737.12f, 170.8f, 740.33f, 167.8f, 743.75f, 166.8f, 746.37f, 152.5f, 765.66f, 124.2f, 765.66f,
                95.2f, 759.8f, 95.5f, 761f, 97.8f, 762f, 100.8f, 762.2f, 101.8f, 763.2f, 110.8f, 765.2f, 112f, 766.2f, 144.5f, 771.86f, 144.2f,
                773.14f, 137.8f, 779.42f, 121.5f, 793.12f, 117.5f, 795.82f, 112f, 794.8f, 96.2f, 785.8f, 95.8f, 784.8f, 93.2f, 783.8f, 76.2f, 771.8f,
                77f, 774f, 88.5f, 784f, 89.8f, 784.2f, 93f, 787.8f, 94.5f, 788f, 97f, 790.8f, 98.8f, 791.2f, 111.2f, 800.2f, 109.8f, 801.8f, 95.5f,
                809.8f, 94f, 809.8f, 85.5f, 813.8f, 78.8f, 815f, 69.5f, 806f, 54.5f, 795f, 52f, 794.2f, 33f, 805.2f, 32f, 806.8f, 20.5f, 814f, 10.2f,
                821.8f, 0f, 831f, 0f, 799.5f, 4f, 799.2f, 11.8f, 795.2f, 17f, 794.2f, 16f, 792f, 12f, 789.8f, 3.8f, 793.8f, 0f, 794.2f, 0f, 790.8f,
                2.8f, 790.8f, 6.5f, 789f, 8.5f, 787f, 11.5f, 786.8f, 18.2f, 788.2f, 24f, 791.2f, 27.2f, 791.2f, 35.2f, 787.2f, 39.8f, 786f, 43f,
                786.2f, 44f, 785.8f, 44f, 784.8f, 38.8f, 780.2f, 37.5f, 780f, 34f, 776.2f, 20f, 783.8f, 18f, 783.8f, 9.8f, 776.8f, 2.8f, 780.8f, 0f,
                780.8f, 0f, 775.2f, 3f, 775.2f, 9f, 771.5f, 16.5f, 779f, 18.8f, 779.2f, 28.5f, 775.2f, 36f, 769.2f, 38.8f, 770.2f, 45.2f, 775.2f,
                47f, 775.2f, 49.2f, 771.8f, 49.8f, 767.5f, 50.8f, 766.5f, 57.8f, 764.2f, 68.8f, 758.8f, 79.5f, 751.5f, 85.2f, 746f, 86.5f, 745.8f,
                92.8f, 740.5f, 93f, 739f, 86f, 736.8f, 81.8f, 733.2f, 116.8f, 720.78f, 117.2f, 719.95f, 121.8f, 718.72f, 131.5f, 713.78f, 133.8f,
                713.58f, 134.5f, 712.55f, 142.2f, 709.67f, 155.5f, 703.47f, 159.5f, 700.47f, 163.8f, 699.27f, 165f, 697.67f, 174.5f, 693.27f },
            new[] { 50.8f, 686f, 52.2f, 686f, 52.2f, 686.8f, 50.2f, 694.5f, 46.8f, 717.8f, 45.8f, 722.2f, 43.2f, 722.2f, 43f, 723.5f, 44.8f, 725.2f,
                47.8f, 731f, 50f, 738.5f, 52.8f, 743.8f, 63.5f, 754.5f, 63.5f, 755.5f, 48f, 762.8f, 39f, 753.2f, 31.8f, 756.8f, 25f, 756.8f, 15.2f,
                748f, 11f, 745.8f, 10.2f, 746f, 9.8f, 750.8f, 8.8f, 752f, 7.8f, 756.8f, 6.8f, 757.2f, 5.8f, 759.8f, 2.8f, 762.8f, 0f, 764.2f, 0f,
                718.5f, 19.5f, 718.2f, 24.2f, 714.5f, 24.5f, 713f, 18.8f, 715.2f, 0f, 715.2f, 0f, 700f, 7f, 701.2f, 21.5f, 707.2f, 27.8f, 708.2f,
                38.8f, 697.8f, 39.2f, 696.2f, 47.5f, 689.8f },
            new[] { 183.8f, 694.67f, 164.8f, 705.97f, 160.8f, 718.72f, 157.8f, 724.89f, 158.5f, 726.12f, 168.2f, 723.86f, 174.5f, 720.78f, 183f,
                700.97f, 184.5f, 695.97f, 184.5f, 694.67f },
            new[] { 20.2f, 724f, 19.8f, 724.8f, 18.2f, 724.8f, 17.8f, 725.8f, 16.2f, 725.8f, 12f, 728f, 12f, 730f, 14.2f, 731f, 18.8f, 732.5f, 21.2f,
                732f, 21.2f, 724.2f },
            new[] { 40.8f, 724f, 33.8f, 729.5f, 30.8f, 736.8f, 27.8f, 740.8f, 26.2f, 741.5f, 23.2f, 741f, 20.2f, 738.8f, 19.8f, 737.2f, 14.2f,
                739.8f, 14.2f, 740.8f, 20.8f, 747.2f, 23.2f, 748.2f, 28.2f, 748f, 31.5f, 746f, 36f, 740.5f, 38.8f, 734.8f },
            new[] { 161.8f, 741.54f, 160.8f, 742.34f, 148.2f, 743.35f, 142.8f, 752.41f, 136.8f, 758.55f, 137f, 760.52f, 143.8f, 760.73f, 150f,
                759.54f, 155.2f, 751.81f, 158f, 749.09f, 158.2f, 747.78f, 159.2f, 747.38f, 160.2f, 744.76f, 161.2f, 744.36f },
            new[] { 124.8f, 771.66f, 113.8f, 781.8f, 109f, 784.2f, 109.2f, 786f, 117f, 789.42f, 119f, 788.12f, 122.8f, 785.82f, 131.2f, 777.82f,
                135.8f, 774.62f, 134.8f, 772.85f },
            new[] { 93.5f, 794.2f, 81.8f, 799.8f, 72.8f, 802.2f, 73.5f, 804f, 76f, 805.2f, 80.2f, 809.2f, 82.5f, 809.2f, 83.2f, 808.2f, 88f, 807.2f,
                101f, 800.8f, 100.8f, 798.8f, 99f, 798.5f, 97.8f, 796.8f },
            new[] { 38.5f, 818.2f, 39.8f, 818.2f, 47f, 822.2f, 48.5f, 822.2f, 49f, 823.2f, 50.5f, 823.2f, 53.2f, 825.2f, 54.8f, 825.2f, 58.2f, 828f,
                66.8f, 832.2f, 86.2f, 846.5f, 88.2f, 849f, 89.2f, 849f, 100.2f, 858.8f, 99.8f, 860f, 97.5f, 860.8f, 89.8f, 861.8f, 71.8f, 867.8f,
                57.5f, 875f, 53.2f, 878.5f, 53.2f, 879.5f, 64.8f, 873.5f, 72f, 871.5f, 73f, 870.5f, 84.2f, 867.5f, 87.8f, 867.5f, 89.5f, 866.2f,
                93.5f, 866.2f, 94.8f, 865.2f, 108.5f, 863.5f, 108.2f, 861.5f, 103.2f, 854f, 97f, 847f, 84f, 834.8f, 95.5f, 840.2f, 96.2f, 841.2f,
                97.5f, 841.2f, 98.2f, 842.2f, 99.5f, 842.2f, 111.5f, 849.2f, 122.5f, 856.82f, 137f, 869.42f, 135f, 869.12f, 134.2f, 870.42f, 110.5f,
                871.8f, 109.8f, 872.5f, 101.5f, 872.8f, 100.2f, 873.8f, 95.5f, 873.8f, 94.2f, 874.8f, 84f, 875.8f, 82.8f, 876.8f, 74.2f, 878f, 73.5f,
                878.8f, 63.5f, 880.8f, 54.8f, 883.8f, 50f, 885.8f, 49.5f, 886.8f, 48f, 886.8f, 46f, 888.5f, 44.2f, 888.2f, 44f, 889.5f, 32f, 896.8f,
                23.2f, 905f, 22.8f, 906.5f, 25.8f, 910.5f, 27.2f, 914.2f, 0f, 940.8f, 0f, 911.5f, 1.5f, 911f, 1.5f, 909f, 3.5f, 906f, 3.2f, 904.8f,
                8.5f, 894f, 16.5f, 881.8f, 29.2f, 868.2f, 41.8f, 859.5f, 55.5f, 853.2f, 69.2f, 850.5f, 68.8f, 848.8f, 51.8f, 833.8f, 40.8f, 826.8f,
                36.8f, 824.8f, 34f, 824.8f, 26.2f, 828.8f, 25.8f, 829.8f, 20.5f, 833f, 10.8f, 842.2f, 5f, 850.2f, 0f, 861.8f, 0f, 844f, 1.2f, 843.8f,
                1.2f, 842.5f, 11.2f, 832.2f, 20.8f, 826.2f, 21.2f, 825.2f, 30.8f, 821.2f, 31.5f, 820.2f, 37.8f, 819f } };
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

        /// <summary>A banner with the role's name, the character and the emblem: where things are in it (pixels from the top
        /// left). Reach, Back: where Sherlock's drawing and Moriarty's fall in it; OwlAt, EyeAt: where their emblems do, and Middle:
        /// the emblem's; Slash: the slanted edge of the paper crosses x = Slash - y.</summary>
        static readonly At Reach = new(1.4924f, 902f, -182.9f), Back = new(1.3883f, -223.7f, -300.2f), OwlAt = new(2.0865f, 1751f, -1347.2f), EyeAt = new(1.8232f, 1755.2f, -1145.9f);
        const int Top = 114, Bottom = 398, Right = 2048;
        const float Slash = 1324f, Middle = 1750f;

        /// <summary>Where the character goes in it: its eyes (from the top left), and how big its head is.</summary>
        internal static (Vector2 eyes, float head) Place(bool moriarty) => moriarty ? (Back.On(1201.1f, 335f), 312f * Back.k) : (Reach.On(242f, 252f), 325f * Reach.k);

        /// <summary>own: the game's; fig: the character alone, in its place.</summary>
        internal static Color32[] Banner(Color32[] own, int w, int h, Color32[] fig, bool m)
        {
            At emblem = m ? EyeAt : OwlAt;
            float k = m ? Back.k : Reach.k;
            Vector3 glow = m ? new(235, 50, 45) : new(70, 225, 235);
            fig = Joined(fig, w, h, Place(m).eyes);
            var halo = Halo(fig, w, h, 10f * k);
            // the original Moriarty: his outline in the Profile's panel (from where he falls in his splash screen)
            var panel = new At(k / 0.9989f, Back.x + 864.7f * k / 0.9989f, Back.y + 105.6f * k / 0.9989f);
            var gone = m ? Mask(w, h, panel, BackPanelMan, 2.5f * k) : null;
            var dst = (Color32[])own.Clone();
            // the banner's own colour, and the emblem's: the most common ones there
            var mark = new float[w * h];
            Fill(mark, w, h, emblem, -1f, m ? Eye : Owl);
            Dictionary<Color32, int> flat = new(), lit = new();
            for (int y = Top + 2; y < Bottom - 2; y++)
                for (int x = (int)Middle; x < Right; x++)
                {
                    int i = (h - 1 - y) * w + x, over = i + 2 * ((int)Middle - x);
                    var of = mark[over] >= 1f ? lit : mark[over] <= 0f ? flat : null;
                    if (of != null) of[own[i]] = of.GetValueOrDefault(own[i]) + 1;
                }
            Color32 plain = Most(flat), white = Most(lit);
            if (!m) Fill(mark, w, h, new At(emblem.k, 2f * Middle - emblem.x, emblem.y), 1f, Owl);
            // Sherlock's emblem (0 to 1): both halves from the game's right one, and from its outlines where that is out of the
            // banner or has the original's lights over it
            float Owls(float px, int y)
            {
                float off = Math.Abs(px - Middle), from = Middle + off - 0.5f;
                if (from > Right - 2 || off < 50f && y < Top + 50) return mark[(h - 1 - y) * w + (int)px];
                int i = (h - 1 - Math.Clamp(y, Top + 2, Bottom - 3)) * w + (int)from;
                float part = from - (int)from, lum = Lum(own[i]) * (1f - part) + Lum(own[i + 1]) * part;
                return FM.Clamp01(((lum - Lum(plain)) / (Lum(white) - Lum(plain)) - 0.1f) / 0.8f);
            }
            for (int y = Top; y < Bottom; y++)
            {
                float edge = Slash - y - 0.5f;                                  // (the slope is of 45 degrees)
                for (int x = 0; x < Right; x++)
                {
                    int i = (h - 1 - y) * w + x;
                    if (own[i].a == 0) continue;
                    float px = x + 0.5f, over = FM.Clamp01(px - edge + 0.5f);
                    var back = own[i];
                    if (!m)
                    {
                        // clean paper after the name, and a clean banner: the original's lights are all over it
                        if (over < 1f) back = Mix(back, Paper(own, w, h - 1 - y, x), FM.Clamp01((px - w * 0.457f) / 50f));
                        if (over > 0f) back = Mix(back, Mix(plain, white, Owls(px, y)), over);
                    }
                    else
                    {
                        if (over < 1f && px > w * 0.38f)
                        {
                            // his hair over the paper, faint: clean paper, but for the letters of the name
                            var clean = Paper(own, w, h - 1 - y, x);
                            float ink = (Lum(clean) - Lum(own[i])) / Math.Max(1f, Lum(clean) - Lum(plain));
                            float letter = px > w * 0.466f || y < 150 && px > w * 0.4f ? 0f : FM.SmoothStep(0, 1, (ink - 0.4f) / 0.35f);
                            back = Mix(clean, own[i], Math.Max(letter, 1f - FM.Clamp01((px - w * 0.38f) / 60f)));
                        }
                        // what the original covered: the other half of the emblem, and the role's colour
                        float mid = 1f - FM.SmoothStep(0, 1, (px - Middle + 70f * panel.k) / (60f * panel.k)), out0 = Math.Max(gone[i], mid * over);
                        if (out0 > 0f && over > 0f) back = Mix(back, Mix(plain, white, mark[i]), out0 * over);
                    }
                    var f = fig[i];
                    if (m) f.a = (byte)(f.a * over);
                    var c = Over(f, Over(Tint(glow, halo[i] * 0.4f * over), Px.C(back.r, back.g, back.b, 255)));
                    c.a = own[i].a;
                    dst[i] = c;
                }
            }
            if (!m)                                                             // (the same lights, on the glow along its edges)
                for (int d = 1; d <= 4; d++)
                    foreach (int y in new[] { Top - d, Bottom - 1 + d })
                    {
                        int row = (h - 1 - y) * w;
                        for (int x = (int)(w * 0.457f); x < Right; x++) dst[row + x] = own[row + Right - 58];
                    }
            return dst;
        }

        // ------------------------------------------------------------ painting
        /// <summary>Which pixels are inside any of the outlines (0 to 1, soft over so many pixels).</summary>
        static float[] Mask(int w, int h, At at, float[][] outlines, float soft)
        {
            var a = new float[w * h];
            foreach (var o in outlines) Fill(a, w, h, at, 1f, new[] { o });
            return soft < 1f ? a : Roster.Blur(a, w, h, soft * 0.5f);
        }

        /// <summary>Adds a shape to a mask: its outlines, one inside another being holes. flip: -1 turns it over
        /// sideways.</summary>
        static void Fill(float[] a, int w, int h, At at, float flip, float[][] outlines)
        {
            const int Rows = 4;                                                 // (of each pixel, for smooth edges)
            var sides = new List<(Vector2 p, Vector2 q)>();
            float low = h, high = 0f;
            foreach (var o in outlines)
                for (int k = 0, n = o.Length / 2; k < n; k++)
                {
                    Vector2 p = at.On(o[k * 2] * flip, o[k * 2 + 1]), q = at.On(o[(k + 1) % n * 2] * flip, o[(k + 1) % n * 2 + 1]);
                    sides.Add((p, q));
                    low = Math.Min(low, p.Y); high = Math.Max(high, p.Y);
                }
            var cross = new List<float>();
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

        /// <summary>The paper of the banner, from its clean left end, back and forth.</summary>
        static Color32 Paper(Color32[] own, int w, int y, int x)
        {
            int n = (int)(w * 0.045f), k = x % (2 * n);
            return own[y * w + (k < n ? k : 2 * n - 1 - k)];
        }

        static Color32 Most(Dictionary<Color32, int> all)
        {
            Color32 best = default; int n = 0;
            foreach (var (c, k) in all) if (k > n) { best = c; n = k; }
            return best;
        }

        /// <summary>Only what hangs together with its head, down to the banner's lower edge: no tips of a hand raised below it.</summary>
        static Color32[] Joined(Color32[] fig, int w, int h, Vector2 eyes)
        {
            int low = h - Bottom, at = (h - 1 - (int)eyes.Y) * w + (int)eyes.X;
            if (fig[at].a == 0) return fig;
            var all = new Color32[fig.Length];
            var next = new Stack<int>();
            void Go(int i) { if (fig[i].a > 0 && all[i].a == 0) { all[i] = fig[i]; next.Push(i); } }
            Go(at);
            while (next.Count > 0)
            {
                int i = next.Pop(), x = i % w, y = i / w;
                if (x > 0) Go(i - 1);
                if (x < w - 1) Go(i + 1);
                if (y > low) Go(i - w);
                if (y < h - 1) Go(i + w);
            }
            return all;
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
