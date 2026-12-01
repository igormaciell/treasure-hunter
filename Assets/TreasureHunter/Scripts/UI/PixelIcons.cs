using System.Collections.Generic;
using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// Ícones em pixel art desenhados em tempo de execução (não dependem de arquivos gerados): tocha, revólver,
    /// faca, pedras e totem. Usados pela <see cref="InventoryBar"/> em todos os níveis.
    /// </summary>
    public static class PixelIcons
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static readonly Dictionary<char, Color> Palette = new Dictionary<char, Color>
        {
            { 'K', new Color(0.07f, 0.06f, 0.06f) },
            { 'W', new Color(0.95f, 0.95f, 0.92f) },
            { 'G', new Color(0.62f, 0.64f, 0.68f) },
            { 'D', new Color(0.36f, 0.37f, 0.40f) },
            { 'S', new Color(0.55f, 0.53f, 0.50f) },
            { 'B', new Color(0.50f, 0.32f, 0.17f) },
            { 'Y', new Color(1.00f, 0.88f, 0.35f) },
            { 'O', new Color(1.00f, 0.55f, 0.15f) },
            { 'R', new Color(0.85f, 0.20f, 0.12f) },
            { 'C', new Color(0.45f, 0.90f, 1.00f) }
        };

        /// <summary>Tocha.</summary>
        public static Sprite Torch => Get("tocha", new[]
        {
            "......KK........",
            ".....KYYK.......",
            "....KYOYK.......",
            "....KOYOK.......",
            "...KOYYYOK......",
            "...KORYROK......",
            "....KKRKK.......",
            "....KGGGK.......",
            ".....KBK........",
            ".....KBK........",
            ".....KBK........",
            ".....KBK........",
            ".....KBK........",
            ".....KKK........"
        });

        /// <summary>Revólver.</summary>
        public static Sprite Revolver => Get("revolver", new[]
        {
            "................",
            "..KKKKKKKKKKKK..",
            ".KGGGGGGGGGGGGK.",
            ".KGWWWWWWWWWGGK.",
            "..KKKKKGDDGGGGK.",
            "......KDDDKKKK..",
            ".....KBBKDK.....",
            "....KBBBKK......",
            "...KBBBK........",
            "...KBBK.........",
            "...KKK.........."
        });

        /// <summary>Faca.</summary>
        public static Sprite Knife => Get("faca", new[]
        {
            ".............KK.",
            "............KWK.",
            "...........KWGK.",
            "..........KWGK..",
            ".........KWGK...",
            "........KWGK....",
            ".......KWGK.....",
            "...KK.KWGK......",
            "...KDKKGK.......",
            "....KDDK........",
            "...KBBKK........",
            "..KBBK..........",
            ".KBBK...........",
            ".KKK............"
        });

        /// <summary>Pedras de arremesso.</summary>
        public static Sprite Stones => Get("pedras", new[]
        {
            "................",
            "......KKKK......",
            ".....KSSSSK.....",
            "....KSWSSSDK....",
            "....KSSSSDDK....",
            "..KKKKSSDDK.....",
            ".KSSSKKKKKKKK...",
            "KSWSSDKKSSSSDK..",
            "KSSSSDKSWSSSDDK.",
            "KSSDDDKSSSSDDDK.",
            ".KKKKK.KKKKKKK.."
        });

        /// <summary>Totem de checkpoint.</summary>
        public static Sprite Totem => Get("totem", new[]
        {
            ".......KK.......",
            "......KCCK......",
            ".....KCWCCK.....",
            ".....KCCCCK.....",
            "......KCCK......",
            ".....KKKKKK.....",
            "....KBBBBBBK....",
            "....KBYBBYBK....",
            "....KBBBBBBK....",
            "....KBBRRBBK....",
            ".....KBBBBK.....",
            ".....KBBBBK.....",
            "....KKKKKKKK....",
            "...KSSSSSSSSK...",
            "...KKKKKKKKKK..."
        });

        /// <summary>
        /// Desenha (uma vez) um sprite a partir de linhas de caracteres; '.' é transparente.
        /// </summary>
        /// <param name="key">Nome no cache.</param>
        /// <param name="rows">Linhas (a primeira é o topo).</param>
        /// <returns>O sprite.</returns>
        private static Sprite Get(string key, string[] rows)
        {
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            int h = rows.Length, w = 0;
            foreach (string r in rows) w = Mathf.Max(w, r.Length);
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    px[y * w + x] = Palette.TryGetValue(ch, out Color c) ? c : new Color(0f, 0f, 0f, 0f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            Cache[key] = s;
            return s;
        }
    }
}
