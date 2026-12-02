using UnityEngine;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// Texturas (pixel art em PNG), normal maps e materiais do Nível 5 — A Rota para a Superfície.
    /// A paleta acompanha a subida: basalto escuro e cascalho (caverna profunda), rocha com tijolos e musgo
    /// (transição), pedra trabalhada ocre com faixas de glifos e detalhes dourados (templo) e, perto da superfície,
    /// grama, terra, casca de árvore, folhas e flores. Usa as ferramentas do L2Core apontadas para Generated_Nivel5.
    /// </summary>
    public static class L5Palette
    {
        public static Material Basalt, BasaltDark, CaveFloor, CaveCeiling, Gravel;
        public static Material TransitionWall, MossBrick, RootWood;
        public static Material TempleStone, TempleDark, TempleFloor, CarvedBand, Gold, Plaster;
        public static Material Wood, WoodDark, Cloth, ClothGold, Clay, Bronze;
        public static Material Grass, Soil, Bark, Leaves, LeavesLight, Moss, Vine, VineDark, FlowerYellow, FlowerRed, FlowerViolet, Mushroom;
        public static Material ExitLight, ExitFrame, GlyphGlow, TotemMark, SunBeam, CrystalPink, Ember, Bone;

        private static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>
        /// Cria todos os materiais do nível (e as texturas com normal maps usadas por eles).
        /// </summary>
        public static void Build()
        {
            // ---------------------------------------------------------------- Caverna profunda (Sala 1)
            Texture2D basalt = L2Core.Tex("tex5_basalto", 16, (x, y, r) =>
            {
                if ((x * 3 + y * 5) % 17 == 0) return C(0.05f, 0.05f, 0.06f);
                if ((x + y * 4) % 23 == 0) return C(0.3f, 0.29f, 0.31f);
                Color b = C(0.17f, 0.16f, 0.18f) * (0.85f + 0.15f * ((x / 3 + y / 4) % 3) / 2f);
                return r.NextDouble() < 0.12 ? b * 0.7f : L2Core.Jitter(b, r, 0.1f);
            });
            Texture2D basaltN = L2Core.NormalMap("tex5_basalto_normal", basalt, 5f);
            Basalt = L2Core.Lit("mat5_basalto", basalt, Color.white, 0.12f, 0f, basaltN, 1.5f);
            BasaltDark = L2Core.Lit("mat5_basalto_escuro", basalt, C(0.6f, 0.58f, 0.62f), 0.1f, 0f, basaltN, 1.5f);
            CaveCeiling = L2Core.Lit("mat5_teto_da_caverna", basalt, C(0.4f, 0.38f, 0.42f), 0.06f, 0f, basaltN, 1.1f);

            Texture2D floor = L2Core.Tex("tex5_chao_da_caverna", 16, (x, y, r) =>
            {
                double v = r.NextDouble();
                if (v < 0.2) return L2Core.Jitter(C(0.32f, 0.3f, 0.28f), r, 0.15f);
                if (v < 0.3) return C(0.06f, 0.05f, 0.05f);
                return L2Core.Jitter(C(0.16f, 0.14f, 0.13f), r, 0.08f);
            });
            CaveFloor = L2Core.Lit("mat5_chao_da_caverna", floor, Color.white, 0.06f, 0f, L2Core.NormalMap("tex5_chao_da_caverna_normal", floor, 3.5f), 1.1f);
            Texture2D gravel = L2Core.Tex("tex5_cascalho", 16, (x, y, r) =>
            {
                double v = r.NextDouble();
                if (v < 0.35) return L2Core.Jitter(C(0.45f, 0.42f, 0.38f), r, 0.15f);
                if (v < 0.5) return C(0.1f, 0.09f, 0.08f);
                return L2Core.Jitter(C(0.27f, 0.25f, 0.23f), r, 0.12f);
            });
            Gravel = L2Core.Lit("mat5_cascalho", gravel, Color.white, 0.05f, 0f, L2Core.NormalMap("tex5_cascalho_normal", gravel, 4.5f), 1.2f);

            // ---------------------------------------------------------------- Transição (Sala 2): rocha + tijolo + musgo
            Texture2D trans = L2Core.Tex("tex5_rocha_e_tijolo", 16, (x, y, r) =>
            {
                bool brick = y >= 8;
                if (brick)
                {
                    bool mortar = y % 4 == 0 || (x + (y / 4 % 2) * 4) % 8 == 0;
                    if (mortar) return C(0.2f, 0.18f, 0.15f);
                    if (r.NextDouble() < 0.18) return L2Core.Jitter(C(0.2f, 0.32f, 0.16f), r, 0.12f);
                    return L2Core.Jitter(C(0.46f, 0.4f, 0.32f), r, 0.08f);
                }
                if (r.NextDouble() < 0.1) return C(0.08f, 0.08f, 0.09f);
                return L2Core.Jitter(C(0.24f, 0.23f, 0.25f), r, 0.1f);
            });
            TransitionWall = L2Core.Lit("mat5_rocha_e_tijolo", trans, Color.white, 0.1f, 0f, L2Core.NormalMap("tex5_rocha_e_tijolo_normal", trans, 4f), 1.3f);
            Texture2D mossBrick = L2Core.Tex("tex5_tijolo_musgo", 16, (x, y, r) =>
            {
                bool mortar = y % 4 == 0 || (x + (y / 4 % 2) * 4) % 8 == 0;
                if (mortar) return C(0.17f, 0.16f, 0.13f);
                double v = r.NextDouble();
                if (v < 0.3 + 0.03 * (15 - y)) return L2Core.Jitter(C(0.2f, 0.36f, 0.17f), r, 0.12f);
                return L2Core.Jitter(C(0.44f, 0.4f, 0.33f), r, 0.08f);
            });
            MossBrick = L2Core.Lit("mat5_tijolo_com_musgo", mossBrick, Color.white, 0.1f, 0f, L2Core.NormalMap("tex5_tijolo_musgo_normal", mossBrick, 3.5f), 1.2f);
            Texture2D root = L2Core.Tex("tex5_raiz", 16, (x, y, r) =>
            {
                bool groove = (x + y / 3) % 5 == 0;
                return groove ? C(0.15f, 0.1f, 0.06f) : L2Core.Jitter(C(0.36f, 0.26f, 0.17f), r, 0.1f);
            });
            RootWood = L2Core.Lit("mat5_raiz", root, Color.white, 0.08f, 0f, L2Core.NormalMap("tex5_raiz_normal", root, 3f), 1f);

            // ---------------------------------------------------------------- Templo (Sala 3)
            Texture2D temple = L2Core.Tex("tex5_pedra_do_templo", 16, (x, y, r) =>
            {
                bool mortar = y % 8 == 0 || (x + (y / 8 % 2) * 8) % 16 == 0;
                if (mortar) return C(0.36f, 0.31f, 0.24f);
                if ((x * 7 + y * 3) % 31 == 0) return C(0.42f, 0.36f, 0.28f);
                return L2Core.Jitter(C(0.66f, 0.58f, 0.45f), r, 0.06f);
            });
            Texture2D templeN = L2Core.NormalMap("tex5_pedra_do_templo_normal", temple, 3.5f);
            TempleStone = L2Core.Lit("mat5_pedra_do_templo", temple, Color.white, 0.12f, 0f, templeN, 1.2f);
            TempleDark = L2Core.Lit("mat5_pedra_do_templo_escura", temple, C(0.6f, 0.56f, 0.52f), 0.1f, 0f, templeN, 1.2f);
            Texture2D slabs = L2Core.Tex("tex5_lajes_do_templo", 16, (x, y, r) =>
            {
                if (x % 8 == 0 || y % 8 == 0) return C(0.3f, 0.26f, 0.2f);
                return L2Core.Jitter(C(0.56f, 0.5f, 0.4f), r, 0.06f);
            });
            TempleFloor = L2Core.Lit("mat5_lajes_do_templo", slabs, Color.white, 0.18f, 0f, L2Core.NormalMap("tex5_lajes_do_templo_normal", slabs, 3f), 1f);
            Texture2D band = L2Core.Tex("tex5_faixa_de_glifos", 16, (x, y, r) =>
            {
                bool glyph = (y > 3 && y < 12) && (((x / 4) % 2 == 0) ? (x % 4 == 1 || y == 7) : (y % 4 == 1 || x % 4 == 2));
                if (y == 1 || y == 14) return C(0.75f, 0.58f, 0.25f);
                return glyph ? C(0.3f, 0.24f, 0.16f) : L2Core.Jitter(C(0.62f, 0.54f, 0.42f), r, 0.05f);
            });
            CarvedBand = L2Core.Lit("mat5_faixa_de_glifos", band, Color.white, 0.15f, 0f, L2Core.NormalMap("tex5_faixa_de_glifos_normal", band, 4f), 1.4f);
            Gold = L2Core.Lit("mat5_ouro", L2Core.Tex("tex5_ouro", 16, (x, y, r) => L2Core.Jitter(C(0.95f, 0.72f, 0.25f), r, 0.12f)), Color.white, 0.75f, 0.9f);
            Plaster = L2Core.Lit("mat5_reboco", null, C(0.72f, 0.64f, 0.52f), 0.1f);

            // ---------------------------------------------------------------- Madeira, tecido, cerâmica, metal
            Texture2D wood = L2Core.Tex("tex5_madeira", 16, (x, y, r) =>
            {
                if (y % 5 == 0) return C(0.18f, 0.11f, 0.06f);
                if (x == 0 || x == 15) return C(0.22f, 0.14f, 0.08f);
                return L2Core.Jitter(C(0.5f, 0.35f, 0.2f), r, 0.08f);
            });
            Texture2D woodN = L2Core.NormalMap("tex5_madeira_normal", wood, 3f);
            Wood = L2Core.Lit("mat5_madeira", wood, Color.white, 0.06f, 0f, woodN, 1.1f);
            WoodDark = L2Core.Lit("mat5_madeira_escura", wood, C(0.6f, 0.52f, 0.46f), 0.05f, 0f, woodN, 1.1f);
            Cloth = L2Core.Lit("mat5_tecido_vermelho", L2Core.Tex("tex5_tecido", 16, (x, y, r) => (x + y) % 4 == 0 ? C(0.4f, 0.08f, 0.06f) : L2Core.Jitter(C(0.62f, 0.14f, 0.1f), r, 0.08f)), Color.white, 0.1f);
            ClothGold = L2Core.Lit("mat5_tecido_dourado", null, C(0.85f, 0.65f, 0.25f), 0.2f);
            Clay = L2Core.Lit("mat5_ceramica", null, C(0.66f, 0.38f, 0.22f), 0.2f);
            Bronze = L2Core.Lit("mat5_bronze", null, C(0.55f, 0.4f, 0.22f), 0.45f, 0.75f);
            Bone = L2Core.Lit("mat5_osso", null, C(0.82f, 0.78f, 0.66f), 0.2f);

            // ---------------------------------------------------------------- Superfície (Sala 4)
            Texture2D grass = L2Core.Tex("tex5_grama", 16, (x, y, r) =>
            {
                double v = r.NextDouble();
                if (v < 0.12) return C(0.42f, 0.62f, 0.22f);
                if (v < 0.2) return C(0.12f, 0.28f, 0.1f);
                return L2Core.Jitter(C(0.24f, 0.46f, 0.17f), r, 0.1f);
            });
            Grass = L2Core.Lit("mat5_grama", grass, Color.white, 0.12f, 0f, L2Core.NormalMap("tex5_grama_normal", grass, 2.5f), 0.8f);
            Texture2D soil = L2Core.Tex("tex5_terra", 16, (x, y, r) =>
            {
                double v = r.NextDouble();
                if (y > 12 && v < 0.6) return L2Core.Jitter(C(0.24f, 0.44f, 0.17f), r, 0.1f);
                if (v < 0.1) return C(0.15f, 0.1f, 0.06f);
                return L2Core.Jitter(C(0.36f, 0.25f, 0.15f), r, 0.08f);
            });
            Soil = L2Core.Lit("mat5_terra_com_grama", soil, Color.white, 0.06f, 0f, L2Core.NormalMap("tex5_terra_normal", soil, 3f), 1f);
            Texture2D bark = L2Core.Tex("tex5_casca", 16, (x, y, r) =>
            {
                bool crack = x % 4 == 0 || (x + y * 2) % 9 == 0;
                return crack ? C(0.16f, 0.11f, 0.07f) : L2Core.Jitter(C(0.38f, 0.27f, 0.17f), r, 0.1f);
            });
            Bark = L2Core.Lit("mat5_casca_de_arvore", bark, Color.white, 0.06f, 0f, L2Core.NormalMap("tex5_casca_normal", bark, 4.5f), 1.4f);
            Texture2D leaves = L2Core.Tex("tex5_folhas", 16, (x, y, r) =>
            {
                double v = r.NextDouble();
                if (v < 0.15) return C(0.1f, 0.22f, 0.08f);
                if (v < 0.25) return C(0.45f, 0.66f, 0.25f);
                return L2Core.Jitter(C(0.2f, 0.42f, 0.14f), r, 0.12f);
            });
            Texture2D leavesN = L2Core.NormalMap("tex5_folhas_normal", leaves, 2f);
            Leaves = L2Core.Lit("mat5_folhas", leaves, Color.white, 0.15f, 0f, leavesN, 0.7f);
            LeavesLight = L2Core.Lit("mat5_folhas_claras", leaves, C(1.15f, 1.2f, 0.85f), 0.15f, 0f, leavesN, 0.7f);
            Moss = L2Core.Lit("mat5_musgo", null, C(0.22f, 0.42f, 0.16f), 0.1f);
            Vine = L2Core.Lit("mat5_vinha", L2Core.Tex("tex5_vinha", 16, (x, y, r) =>
            {
                bool stem = (x + y / 2) % 6 == 0;
                if (stem) return C(0.22f, 0.16f, 0.08f);
                return r.NextDouble() < 0.2 ? C(0.12f, 0.25f, 0.08f) : L2Core.Jitter(C(0.2f, 0.4f, 0.13f), r, 0.12f);
            }), Color.white, 0.1f);
            VineDark = L2Core.Lit("mat5_vinha_escura", null, C(0.12f, 0.24f, 0.08f), 0.08f);
            FlowerYellow = L2Core.Emissive("mat5_flor_amarela", null, C(0.95f, 0.82f, 0.2f), C(0.15f, 0.12f, 0f));
            FlowerRed = L2Core.Lit("mat5_flor_vermelha", null, C(0.85f, 0.18f, 0.15f), 0.2f);
            FlowerViolet = L2Core.Lit("mat5_flor_violeta", null, C(0.55f, 0.3f, 0.8f), 0.2f);
            Mushroom = L2Core.Lit("mat5_cogumelo", null, C(0.72f, 0.3f, 0.2f), 0.25f);

            // ---------------------------------------------------------------- Luz e efeitos
            ExitLight = L2Core.Emissive("mat5_luz_da_saida", null, Color.white, new Color(6f, 6f, 5.6f));
            ExitFrame = L2Core.Lit("mat5_moldura_da_saida", temple, C(0.9f, 0.86f, 0.78f), 0.2f, 0f, templeN, 1f);
            GlyphGlow = L2Core.Emissive("mat5_glifo_oculto", null, C(1f, 0.7f, 0.3f), new Color(2.2f, 1.3f, 0.35f));
            TotemMark = L2Core.Emissive("mat5_marca_do_totem", null, C(0.3f, 0.9f, 0.55f), new Color(0.2f, 1.1f, 0.5f));
            SunBeam = L2Core.Transparent("mat5_raio_de_sol", new Color(1f, 0.95f, 0.75f, 0.12f));
            CrystalPink = L2Core.Emissive("mat5_cristal_rosado", null, C(0.95f, 0.55f, 0.75f), new Color(1.2f, 0.4f, 0.8f));
            CrystalPink.SetFloat("_Smoothness", 0.85f);
            Ember = L2Core.Emissive("mat5_brasa", null, C(1f, 0.45f, 0.1f), new Color(2.4f, 0.8f, 0.1f));
        }
    }
}
