using System;
using System.Security.Cryptography;
using UnityEngine;

namespace CrachaTidy
{
    public static class PortraitArt
    {
        public static readonly string[] Options = { "Head shape", "Skin tone", "Hair style", "Hair color", "Eye shape",
            "Eyebrow shape", "Shirt color", "Accessory", "Eye color", "Eyebrow color", "Nose shade", "Lip color",
            "Accessory color", "Background color" };
        private static readonly int[] Counts = { 4, 6, 6, 6, 4, 4, 8, 3, 4, 4, 4, 4, 4, 4 };
        private static readonly Color32[] Skin = { new(254, 219, 183, 255), new(238, 185, 139, 255), new(209, 151, 105, 255), new(178, 117, 77, 255), new(137, 87, 63, 255), new(91, 57, 49, 255) };
        private static readonly Color32[] Hair = { new(36, 30, 45, 255), new(83, 48, 37, 255), new(126, 76, 50, 255), new(184, 125, 67, 255), new(213, 177, 113, 255), new(136, 139, 158, 255) };
        private static readonly Color32[] Shirts = { new(32, 92, 99, 255), new(42, 66, 118, 255), new(120, 50, 82, 255), new(161, 84, 56, 255), new(171, 129, 48, 255), new(59, 113, 66, 255), new(216, 208, 185, 255), new(83, 73, 116, 255) };
        private static readonly Color32[] Eyes = { new(35, 30, 41, 255), new(37, 95, 125, 255), new(47, 114, 78, 255), new(109, 69, 39, 255) };
        private static readonly Color32[] Brows = { default, new(39, 31, 33, 255), new(122, 68, 45, 255), new(172, 139, 88, 255) };
        private static readonly Color32[] Nose = { new(135, 82, 69, 255), new(109, 63, 57, 255), new(174, 112, 94, 255), new(205, 145, 123, 255) };
        private static readonly Color32[] Lips = { new(112, 49, 64, 255), new(144, 61, 81, 255), new(174, 80, 75, 255), new(92, 49, 66, 255) };
        private static readonly Color32[] Accessories = { default, new(225, 83, 72, 255), new(43, 114, 141, 255), new(199, 157, 73, 255) };
        private static readonly Color32[] Backgrounds = { new(179, 210, 207, 255), new(216, 199, 226, 255), new(232, 208, 173, 255), new(184, 206, 230, 255) };

        public const int Size = 48;
        public const int BaseRecipeCount = 331776;
        public const int RecipeCount = BaseRecipeCount * 4096;
        public static int Count(int option) => Counts[option];

        public static int Encode(int[] options)
        {
            int code = 0;
            for (int i = Counts.Length - 1; i >= 0; i--)
                code = code * Counts[i] + options[i];
            return code + 1;
        }

        public static int[] Decode(int recipe)
        {
            int value = recipe - 1;
            var layers = new int[Counts.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i] = value % Counts[i];
                value /= Counts[i];
            }
            return layers;
        }

        public static Color32[] Render(int recipe)
        {
            int[] layers = Decode(recipe);
            int head = layers[0], hair = layers[2], eyes = layers[4], brows = layers[5], accessory = layers[7];
            int width = 12 + head;
            var pixels = new Color32[Size * Size];
            Color32 skin = Skin[layers[1]], hairColor = Hair[layers[3]], shirt = Shirts[layers[6]];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int dx = x - 24, dy = y - 26, ax = Mathf.Abs(dx);
                Color32 color = Backgrounds[layers[13]];
                if (Mathf.Abs(dx) < 18 + y / 3 && y < 12 - ax / 4)
                    color = shirt;
                if (ax < 5 && y >= 8 && y < 17)
                    color = skin;
                if ((float)(dx * dx) / (width * width) + (float)(dy * dy) / 196 <= 1f)
                    color = skin;
                if ((ax <= width - 1 && y >= 34 && y <= 37 + hair) ||
                    (y >= 26 + hair && y < 35 && ax >= width - 4 && ax <= width - 2))
                    color = hairColor;
                int eyeX = Mathf.Abs(ax - (5 + eyes % 2));
                if (eyeX <= 1 && y == 25 + eyes / 2)
                    color = Eyes[layers[8]];
                if (Mathf.Abs(ax - 6) <= 2 && y == 29 + brows / 2 + (brows % 2 == 1 && ax > 6 ? 1 : 0))
                    color = layers[9] == 0 ? hairColor : Brows[layers[9]];
                if (dx == 1 && y == 22)
                    color = Nose[layers[10]];
                if (ax <= 2 && y == 19)
                    color = Lips[layers[11]];
                if (accessory == 1 && ((ax >= 3 && ax <= 9 && (y == 23 || y == 28)) ||
                     ((ax == 3 || ax == 9) && y > 23 && y < 28) || (ax < 3 && y == 26)))
                    color = layers[12] == 0 ? Eyes[0] : Accessories[layers[12]];
                if (accessory == 2 && ax == width - 2 && (y == 20 || y == 21))
                    color = layers[12] == 0 ? new Color32(246, 184, 58, 255) : Accessories[layers[12]];
                pixels[y * Size + x] = color;
            }
            return pixels;
        }

        public static Sprite Create(int recipe)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = $"Portrait {recipe}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(Render(recipe));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f);
        }

        public static string Fingerprint(int recipe)
        {
            var pixels = Render(recipe);
            var bytes = new byte[pixels.Length * 4];
            for (int i = 0; i < pixels.Length; i++)
            {
                bytes[i * 4] = pixels[i].r;
                bytes[i * 4 + 1] = pixels[i].g;
                bytes[i * 4 + 2] = pixels[i].b;
                bytes[i * 4 + 3] = pixels[i].a;
            }
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(bytes));
        }
    }
}
