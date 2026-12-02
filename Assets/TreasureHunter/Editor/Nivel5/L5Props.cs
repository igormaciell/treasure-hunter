using UnityEngine;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// Prefabs novos do Nível 5, organizados pela progressão da subida: rochas da caverna profunda, peças de
    /// transição (rocha + tijolo + raízes, engrenagens), arquitetura e mobília do templo (coberturas para a
    /// furtividade, esconderijos, chão barulhento), vegetação da superfície, plataformas do parkour (origem no
    /// CENTRO DO TOPO, como no Nível 3), mecanismos (vinhas que queimam, marcas ocultas, porta de luz) e os três
    /// artefatos do nível.
    /// </summary>
    public static class L5Props
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Largura × profundidade do topo das plataformas do parkour (usado pelo gerador da cena).</summary>
        /// <param name="id">Prefab.</param>
        /// <returns>Tamanho do topo.</returns>
        public static Vector2 Footprint(string id)
        {
            switch (id)
            {
                case "Torrao_de_Terra_P": return new Vector2(2.4f, 2.4f);
                case "Torrao_de_Terra_G": return new Vector2(4f, 3.5f);
                case "Galho_Grosso": return new Vector2(3.6f, 1.5f);
                case "Raiz_Ponte": return new Vector2(1.2f, 7f);
                case "Plataforma_do_Templo": return new Vector2(3f, 3f);
                case "Toco_Plataforma": return new Vector2(2.2f, 2.2f);
                default: return L3Parkour.Footprint(id);
            }
        }

        /// <summary>
        /// Cria todos os prefabs do nível.
        /// </summary>
        public static void BuildAll()
        {
            BuildCave();
            BuildTransition();
            BuildTemple();
            BuildVegetation();
            BuildPlatforms();
            BuildMechanisms();
            BuildArtifacts();
        }

        // ================================================================== Auxiliares

        /// <summary>Camada dos objetos interativos.</summary>
        private static int InteractableLayer => L2Core.Layer(CombatLayers.InteractableLayerName);

        /// <summary>
        /// Prefab estático com colisor de caixa um pouco menor que o modelo (peças giradas extrapolam os limites).
        /// </summary>
        /// <param name="id">Identificador.</param>
        /// <param name="display">Nome legível.</param>
        /// <param name="m">Modelo.</param>
        /// <param name="cat">Categoria.</param>
        /// <param name="cover">true para receber a tag Cover (cobertura da furtividade).</param>
        /// <returns>O prefab salvo.</returns>
        private static GameObject Solid(string id, string display, VoxelModel m, AssetCategoryType cat, bool cover = true)
        {
            GameObject go = L2Core.Begin(id, m);
            Bounds b = m.GetBounds();
            Vector3 size = new Vector3(b.size.x * 0.9f, b.size.y * 0.97f, b.size.z * 0.9f);
            L2Core.Box(go, new Vector3(b.center.x, Mathf.Max(0f, b.min.y) + size.y * 0.5f, b.center.z), size);
            if (cover) go.tag = StealthTags.Cover;
            return L2Core.Save(go, cat, display);
        }

        /// <summary>
        /// Prefab só visual (sem colisor).
        /// </summary>
        /// <param name="id">Identificador.</param>
        /// <param name="display">Nome legível.</param>
        /// <param name="m">Modelo.</param>
        /// <param name="cat">Categoria.</param>
        /// <returns>O prefab salvo.</returns>
        private static GameObject Deco(string id, string display, VoxelModel m, AssetCategoryType cat)
        {
            return L2Core.Simple(id, m, cat, display, false);
        }

        // ================================================================== Caverna profunda (Sala 1)

        /// <summary>
        /// Rochedo de basalto (cobertura alta), estalagmite dupla, escombros do túnel desabado, fenda de brasas
        /// (luz quente vinda de baixo) e a ossada de um explorador que chegou antes de John.
        /// </summary>
        private static void BuildCave()
        {
            const AssetCategoryType C = AssetCategoryType.Arquitetura;
            VoxelModel big = new VoxelModel();
            L4Props.Rock(big, V(0, 1.3f, 0), 3.2f, 4, L5Palette.Basalt, L5Palette.BasaltDark);
            L4Props.Rock(big, V(0.9f, 2.5f, 0.2f), 2f, 7, L5Palette.BasaltDark, L5Palette.Basalt);
            L4Props.Rock(big, V(-1.1f, 0.8f, -0.5f), 1.8f, 9, L5Palette.Basalt, L5Palette.Gravel);
            Solid("Rochedo_de_Basalto", "Rochedo de basalto (cobertura alta)", big, C);

            VoxelModel twin = new VoxelModel();
            L3Props.Spike(twin, V(-0.35f, 0, 0), 3.2f, 1.1f, V(0, 10, 4), L5Palette.Basalt);
            L3Props.Spike(twin, V(0.45f, 0, 0.2f), 2.2f, 0.9f, V(0, 40, -6), L5Palette.BasaltDark);
            GameObject tw = L2Core.Begin("Estalagmite_Dupla", twin);
            L2Core.Box(tw, V(0, 1.2f, 0), V(1.6f, 2.4f, 1.1f));
            tw.tag = StealthTags.Cover;
            L2Core.Save(tw, C, "Estalagmite dupla (cobertura)");

            VoxelModel rubble = new VoxelModel();
            for (int i = 0; i < 9; i++)
            {
                float s = 0.5f + (i * 37 % 10) / 10f * 0.9f;
                rubble.Add(V(Mathf.Cos(i * 1.7f) * 1.4f, s * 0.4f + (i % 3) * 0.35f, Mathf.Sin(i * 1.7f) * 0.8f), V(s, s * 0.75f, s * 0.9f),
                    i % 3 == 0 ? L5Palette.BasaltDark : (i % 3 == 1 ? L5Palette.Basalt : L5Palette.TempleDark), V(i * 13, i * 29, i * 7));
            }
            Solid("Escombros_do_Tunel", "Escombros do túnel desabado", rubble, C);

            VoxelModel crack = new VoxelModel()
                .Add(V(0, 0.02f, 0), V(2.6f, 0.04f, 0.35f), L5Palette.Ember, V(0, 8, 0))
                .Add(V(0.9f, 0.02f, 0.3f), V(1.2f, 0.04f, 0.2f), L5Palette.Ember, V(0, 40, 0))
                .Add(V(-1f, 0.03f, -0.25f), V(1f, 0.06f, 0.18f), L5Palette.Ember, V(0, -30, 0));
            GameObject cr = L2Core.Begin("Fenda_de_Brasas", crack);
            L2Core.PointLight(cr, "Luz", V(0, 0.6f, 0), new Color(1f, 0.42f, 0.12f), 6f, 1.6f, true, LightmapBakeType.Mixed);
            L5Core.AddFx(cr, "FX5_Brasas_da_Caverna", V(0, 0.1f, 0));
            L2Core.Save(cr, AssetCategoryType.Iluminacao, "Fenda de brasas (luz quente vinda de baixo)");

            VoxelModel bones = new VoxelModel()
                .Add(V(0, 0.18f, 0), V(0.5f, 0.3f, 0.7f), L5Palette.Bone, V(0, 10, 0))          // costelas
                .Add(V(0, 0.22f, 0.5f), V(0.26f, 0.26f, 0.26f), L5Palette.Bone)                   // crânio
                .Add(V(0.2f, 0.08f, -0.55f), V(0.1f, 0.1f, 0.7f), L5Palette.Bone, V(0, 20, 0))
                .Add(V(-0.25f, 0.08f, -0.5f), V(0.1f, 0.1f, 0.7f), L5Palette.Bone, V(0, -15, 0))
                .Add(V(0.05f, 0.42f, 0.55f), V(0.5f, 0.06f, 0.5f), L5Palette.WoodDark)             // aba do chapéu
                .Add(V(0.05f, 0.5f, 0.55f), V(0.3f, 0.14f, 0.3f), L5Palette.WoodDark)
                .Add(V(0.55f, 0.04f, 0.1f), V(0.4f, 0.02f, 0.3f), L5Palette.Plaster, V(0, 25, 0)); // mapa
            Deco("Ossada_de_Explorador", "Ossada de um explorador anterior", bones, AssetCategoryType.Props);

            VoxelModel note = new VoxelModel()
                .Add(V(0, 0.45f, 0), V(0.6f, 0.9f, 0.4f), L5Palette.WoodDark)
                .Add(V(0, 0.92f, 0), V(0.5f, 0.06f, 0.36f), L5Palette.Plaster, V(-15, 0, 0));
            GameObject n = L2Core.Begin("Diario_do_Explorador_Anterior", note);
            n.layer = InteractableLayer;
            L2Core.Box(n, V(0, 0.5f, 0), V(0.7f, 1f, 0.5f));
            SkillTablet st = n.AddComponent<SkillTablet>();
            st.prompt = "Ler o diário";
            st.highlightLight = L2Core.PointLight(n, "Destaque", V(0, 1.2f, 0), new Color(1f, 0.85f, 0.5f), 2f, 0.6f);
            L2Core.Save(n, AssetCategoryType.Inscricoes, "Diário do explorador anterior (leitura)");
        }

        // ================================================================== Transição (Sala 2)

        /// <summary>
        /// Bloco rachado com raízes (rocha virando muro), degraus quebrados, engrenagem antiga que gira
        /// (tecnologia dos construtores) e a estátua de Añang.
        /// </summary>
        private static void BuildTransition()
        {
            VoxelModel chunk = new VoxelModel()
                .Add(V(0, 1.2f, 0), V(2.4f, 2.4f, 1.6f), L5Palette.TransitionWall)
                .Add(V(0.3f, 2.7f, 0.1f), V(1.6f, 0.8f, 1.3f), L5Palette.MossBrick, V(0, 8, 4))
                .Add(V(-0.9f, 2.2f, 0.75f), V(0.25f, 2.2f, 0.25f), L5Palette.RootWood, V(0, 0, 12))
                .Add(V(0.6f, 1.6f, 0.82f), V(0.2f, 2.8f, 0.2f), L5Palette.RootWood, V(0, 0, -8))
                .Add(V(0f, 3.1f, 0.2f), V(2.2f, 0.12f, 1.1f), L5Palette.Moss);
            Solid("Bloco_Rachado_com_Raizes", "Bloco rachado com raízes (rocha e tijolo)", chunk, AssetCategoryType.Arquitetura);

            VoxelModel steps = new VoxelModel();
            for (int i = 0; i < 4; i++)
                steps.Add(V(((i * 7) % 3 - 1) * 0.08f, 0.15f + i * 0.3f, -i * 0.45f), V(3f - i * 0.2f, 0.3f, 0.5f), i % 2 == 0 ? L5Palette.TempleDark : L5Palette.TransitionWall, V(0, (i * 13) % 7 - 3, (i * 5) % 4 - 2));
            Deco("Degraus_Quebrados", "Degraus quebrados", steps, AssetCategoryType.Arquitetura);

            VoxelModel gear = new VoxelModel().Add(Vector3.zero, V(1.6f, 1.6f, 0.25f), L5Palette.Bronze)
                .Add(Vector3.zero, V(0.5f, 0.5f, 0.4f), L5Palette.WoodDark);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                Vector3 p = Quaternion.Euler(0, 0, a) * V(0, 0.95f, 0);
                gear.Add(p, V(0.35f, 0.35f, 0.25f), L5Palette.Bronze, V(0, 0, a));
            }
            GameObject gearGo = new GameObject("Engrenagem_Antiga");
            GameObject wheel = L2Core.Child(gearGo, "Roda", V(0, 1.4f, 0), gear);
            Spinner spin = wheel.AddComponent<Spinner>();
            spin.degreesPerSecond = V(0, 0, 25f);
            spin.bobAmplitude = 0f;
            L2Core.Child(gearGo, "Suporte", Vector3.zero, new VoxelModel().Add(V(0, 0.7f, -0.25f), V(0.3f, 1.4f, 0.3f), L5Palette.TempleDark));
            L2Core.Save(gearGo, AssetCategoryType.Mecanismos, "Engrenagem antiga (gira sem parar)");

            VoxelModel statue = new VoxelModel()
                .Add(V(0, 0.4f, 0), V(1.8f, 0.8f, 1.8f), L5Palette.TempleDark)
                .Add(V(0, 1.7f, 0), V(1f, 1.8f, 0.7f), L5Palette.TransitionWall)
                .Add(V(0, 2.95f, 0), V(0.8f, 0.7f, 0.7f), L5Palette.TempleStone)
                .Add(V(0, 2.95f, 0.36f), V(0.6f, 0.12f, 0.04f), L5Palette.GlyphGlow)      // olhos
                .Add(V(-0.75f, 2.2f, 0.2f), V(0.3f, 1.2f, 0.3f), L5Palette.TransitionWall, V(0, 0, -25))
                .Add(V(0.75f, 2.2f, 0.2f), V(0.3f, 1.2f, 0.3f), L5Palette.TransitionWall, V(0, 0, 25))
                .Add(V(0, 3.45f, 0), V(1.2f, 0.25f, 0.9f), L5Palette.Gold);
            Solid("Estatua_de_Anang", "Estátua de Añang (olhos brilhantes)", statue, AssetCategoryType.Arquitetura);
        }

        // ================================================================== Templo (Sala 3)

        /// <summary>
        /// Arquitetura e mobília do templo: parede entalhada, pilar entalhado, coluna tombada, arco, mureta, altar do
        /// sol, caixotes (coberturas), cacos de cerâmica (chão barulhento), vaso com samambaia (esconderijo), tapete,
        /// estandarte, vaso cerimonial, mural e lampadário.
        /// </summary>
        private static void BuildTemple()
        {
            const AssetCategoryType A = AssetCategoryType.Arquitetura;
            VoxelModel wall = new VoxelModel()
                .Add(V(0, 2.5f, 0), V(4f, 5f, 0.6f), L5Palette.TempleStone)
                .Add(V(0, 2.4f, 0.32f), V(3.6f, 0.6f, 0.06f), L5Palette.CarvedBand)
                .Add(V(0, 4.85f, 0.1f), V(4.2f, 0.3f, 0.8f), L5Palette.TempleDark)
                .Add(V(0, 0.15f, 0.1f), V(4.2f, 0.3f, 0.8f), L5Palette.TempleDark);
            Solid("Parede_do_Templo", "Parede entalhada do templo", wall, A);

            VoxelModel pillar = new VoxelModel()
                .Add(V(0, 0.25f, 0), V(1.5f, 0.5f, 1.5f), L5Palette.TempleDark)
                .Add(V(0, 3.5f, 0), V(1.1f, 6f, 1.1f), L5Palette.TempleStone)
                .Add(V(0, 2.2f, 0), V(1.16f, 0.5f, 1.16f), L5Palette.CarvedBand)
                .Add(V(0, 4.8f, 0), V(1.16f, 0.5f, 1.16f), L5Palette.CarvedBand)
                .Add(V(0, 6.75f, 0), V(1.6f, 0.5f, 1.6f), L5Palette.TempleDark);
            GameObject pl = L2Core.Begin("Pilar_Entalhado", pillar);
            L2Core.Box(pl, V(0, 3.5f, 0), V(1.2f, 7f, 1.2f));
            pl.tag = StealthTags.Cover;
            L2Core.Save(pl, A, "Pilar entalhado do templo (cobertura)");

            VoxelModel fallen = new VoxelModel()
                .Add(V(0, 0.5f, 0), V(4.2f, 1f, 1f), L5Palette.TempleStone, V(0, 0, 3))
                .Add(V(-1.4f, 0.52f, 0), V(0.5f, 1.06f, 1.06f), L5Palette.CarvedBand, V(0, 0, 3))
                .Add(V(2.4f, 0.4f, 0.2f), V(0.8f, 0.8f, 0.8f), L5Palette.TempleDark, V(10, 30, 0));
            Solid("Coluna_Tombada", "Coluna tombada (cobertura baixa)", fallen, A);

            VoxelModel arch = new VoxelModel()
                .Add(V(-2f, 2f, 0), V(1f, 4f, 1.2f), L5Palette.TempleStone)
                .Add(V(2f, 2f, 0), V(1f, 4f, 1.2f), L5Palette.TempleStone)
                .Add(V(0, 4.4f, 0), V(5f, 0.8f, 1.3f), L5Palette.TempleDark)
                .Add(V(0, 4.4f, 0.66f), V(3f, 0.4f, 0.04f), L5Palette.CarvedBand);
            GameObject ar = L2Core.Begin("Arco_do_Templo", arch);
            L2Core.Box(ar, V(-2f, 2f, 0), V(1f, 4f, 1.2f));
            L2Core.Box(ar, V(2f, 2f, 0), V(1f, 4f, 1.2f));
            L2Core.Box(ar, V(0, 4.4f, 0), V(5f, 0.8f, 1.3f));
            L2Core.Save(ar, A, "Arco do templo");

            VoxelModel low = new VoxelModel()
                .Add(V(0, 0.55f, 0), V(3f, 1.1f, 0.6f), L5Palette.TempleStone)
                .Add(V(0, 1.15f, 0), V(3.2f, 0.12f, 0.7f), L5Palette.TempleDark)
                .Add(V(0, 0.55f, 0.31f), V(2.6f, 0.4f, 0.04f), L5Palette.CarvedBand);
            Solid("Mureta_Entalhada", "Mureta entalhada (cobertura agachado)", low, A);

            VoxelModel altar = new VoxelModel()
                .Add(V(0, 0.45f, 0), V(2.2f, 0.9f, 1.2f), L5Palette.TempleDark)
                .Add(V(0, 0.95f, 0), V(2.4f, 0.1f, 1.4f), L5Palette.Gold)
                .Add(V(0, 0.45f, 0.61f), V(1.6f, 0.5f, 0.04f), L5Palette.CarvedBand);
            Solid("Altar_do_Sol", "Altar do sol", altar, A, false);

            VoxelModel crate = L3Props.CrateModel(1.4f);
            GameObject cg = L2Core.Begin("Caixote_do_Templo", crate);
            L2Core.Box(cg, V(0, 0.7f, 0), V(1.4f, 1.4f, 1.4f));
            cg.tag = StealthTags.Cover;
            L2Core.Save(cg, AssetCategoryType.Props, "Caixote do templo (cobertura e degrau)");

            VoxelModel stack = new VoxelModel()
                .Add(V(-0.75f, 0.7f, 0), V(1.4f, 1.4f, 1.4f), L5Palette.Wood)
                .Add(V(0.75f, 0.7f, 0.1f), V(1.4f, 1.4f, 1.4f), L5Palette.WoodDark, V(0, 6, 0))
                .Add(V(0f, 2.1f, 0), V(1.4f, 1.4f, 1.4f), L5Palette.Wood, V(0, -8, 0));
            GameObject sk = L2Core.Begin("Pilha_de_Caixotes_do_Templo", stack);
            L2Core.Box(sk, V(0, 0.7f, 0.05f), V(2.9f, 1.4f, 1.5f));
            L2Core.Box(sk, V(0, 2.1f, 0), V(1.4f, 1.4f, 1.4f));
            sk.tag = StealthTags.Cover;
            L2Core.Save(sk, AssetCategoryType.Props, "Pilha de caixotes (cobertura alta)");

            // Cacos de cerâmica: chão barulhento (NoisyFloor).
            VoxelModel shards = new VoxelModel();
            for (int i = 0; i < 14; i++)
            {
                float s = 0.12f + (i * 31 % 10) / 10f * 0.2f;
                shards.Add(V(Mathf.Cos(i * 2.3f) * (0.4f + i % 4 * 0.3f), 0.03f, Mathf.Sin(i * 2.3f) * (0.4f + i % 3 * 0.35f)), V(s, 0.05f, s * 0.8f), L5Palette.Clay, V(i * 9, i * 47, i * 5));
            }
            GameObject sh = L2Core.Begin("Cacos_de_Ceramica", shards);
            sh.layer = 2;
            L2Core.Box(sh, V(0, 0.6f, 0), V(2.6f, 1.2f, 2.6f), true);
            NoisyFloor nf = sh.AddComponent<NoisyFloor>();
            nf.label = "Cacos de cerâmica";
            nf.noiseMultiplier = 2.4f;
            nf.crouchedMultiplier = 3f;
            nf.stepClips = L5Core.Clips("ceramic_crunch_1", "ceramic_crunch_2");
            nf.stepEffects = L5Core.FindAll("FX4_Cascalho");
            L2Core.Save(sh, AssetCategoryType.Armadilhas, "Cacos de cerâmica (chão barulhento)");

            // Vaso com samambaia: esconderijo para quem está agachado (HidingSpot).
            VoxelModel pot = new VoxelModel()
                .Add(V(0, 0.4f, 0), V(1.2f, 0.8f, 1.2f), L5Palette.Clay)
                .Add(V(0, 0.82f, 0), V(1.3f, 0.08f, 1.3f), L5Palette.TempleDark);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f;
                pot.Add(Quaternion.Euler(0, a, 0) * V(0, 1.3f, 0.35f), V(0.35f, 1.1f, 0.06f), L5Palette.Leaves, V(-35, a, 0));
            }
            GameObject pt = L2Core.Begin("Vaso_com_Samambaia", pot);
            L2Core.Box(pt, V(0, 0.4f, 0), V(1.2f, 0.8f, 1.2f));
            GameObject hide = new GameObject("Esconderijo");
            hide.transform.SetParent(pt.transform, false);
            hide.layer = 2;
            L2Core.Box(hide, V(0, 0.8f, 0), V(2.6f, 1.6f, 2.6f), true);
            HidingSpot hs = hide.AddComponent<HidingSpot>();
            hs.label = "Atrás da samambaia";
            hs.rustleClip = L5Core.Clip("foliage_rustle");
            hide.tag = StealthTags.HidingSpot;
            L2Core.Save(pt, AssetCategoryType.Vegetacao, "Vaso com samambaia (esconderijo)");

            VoxelModel rug = new VoxelModel().Add(V(0, 0.02f, 0), V(2.4f, 0.04f, 4f), L5Palette.Cloth)
                .Add(V(0, 0.03f, 0), V(1.6f, 0.04f, 3.2f), L5Palette.ClothGold);
            Deco("Tapete_Rasgado", "Tapete cerimonial rasgado", rug, AssetCategoryType.Props);

            VoxelModel banner = new VoxelModel()
                .Add(V(0, -0.05f, 0), V(1.6f, 0.12f, 0.12f), L5Palette.WoodDark)
                .Add(V(0, -1.5f, 0.02f), V(1.3f, 2.8f, 0.04f), L5Palette.Cloth)
                .Add(V(0, -1.3f, 0.05f), V(0.6f, 0.6f, 0.02f), L5Palette.Gold);
            Deco("Estandarte_do_Sol", "Estandarte do sol", banner, AssetCategoryType.Props);

            VoxelModel vase = new VoxelModel()
                .Add(V(0, 0.35f, 0), V(0.6f, 0.7f, 0.6f), L5Palette.Clay)
                .Add(V(0, 0.75f, 0), V(0.4f, 0.12f, 0.4f), L5Palette.Clay)
                .Add(V(0, 0.4f, 0), V(0.64f, 0.12f, 0.64f), L5Palette.Gold);
            Solid("Vaso_Cerimonial", "Vaso cerimonial", vase, AssetCategoryType.Props, false);

            VoxelModel mural = new VoxelModel()
                .Add(V(0, 0, 0), V(3.2f, 2.2f, 0.12f), L5Palette.Plaster)
                .Add(V(0, 0.2f, 0.07f), V(0.9f, 0.9f, 0.04f), L5Palette.Gold)
                .Add(V(0, -0.75f, 0.07f), V(2.6f, 0.3f, 0.04f), L5Palette.CarvedBand);
            for (int i = 0; i < 8; i++)
                mural.Add(Quaternion.Euler(0, 0, i * 45f) * V(0, 0.75f, 0) + V(0, 0.2f, 0.07f), V(0.12f, 0.4f, 0.03f), L5Palette.Gold, V(0, 0, i * 45f));
            Deco("Mural_da_Fuga", "Mural do sol (a luz como saída)", mural, AssetCategoryType.Inscricoes);

            VoxelModel lamp = new VoxelModel()
                .Add(V(0, 0.1f, 0), V(0.7f, 0.2f, 0.7f), L5Palette.Bronze)
                .Add(V(0, 1f, 0), V(0.14f, 1.8f, 0.14f), L5Palette.Bronze)
                .Add(V(0, 1.95f, 0), V(0.6f, 0.15f, 0.6f), L5Palette.Bronze)
                .Add(V(0, 2.1f, 0), V(0.3f, 0.2f, 0.3f), L5Palette.Ember);
            GameObject lp = L2Core.Begin("Lampadario_do_Templo", lamp);
            L2Core.Box(lp, V(0, 1f, 0), V(0.6f, 2f, 0.6f));
            Light ll = L2Core.PointLight(lp, "Chama", V(0, 2.4f, 0), new Color(1f, 0.72f, 0.38f), 8f, 1.8f, true, LightmapBakeType.Mixed);
            ll.shadows = LightShadows.Soft;
            L5Core.AddFx(lp, "FX_Fire", V(0, 2.15f, 0));
            L2Core.Save(lp, AssetCategoryType.Iluminacao, "Lampadário do templo (luz mista)");
        }

        // ================================================================== Vegetação da superfície (Sala 4)

        /// <summary>
        /// Árvore anciã (tronco com copa), folhagem, raiz grossa, raízes verdes pendentes, arbusto florido, capim alto,
        /// flores, samambaia grande, toco musgoso, cogumelos, trepadeira de parede e folhas no chão.
        /// </summary>
        private static void BuildVegetation()
        {
            const AssetCategoryType G = AssetCategoryType.Vegetacao;
            VoxelModel tree = new VoxelModel()
                .Add(V(0, 5f, 0), V(1.5f, 10f, 1.5f), L5Palette.Bark)
                .Add(V(0.9f, 0.5f, 0), V(1.2f, 1f, 0.5f), L5Palette.RootWood, V(0, 0, -25))
                .Add(V(-0.8f, 0.5f, 0.4f), V(1.1f, 0.9f, 0.5f), L5Palette.RootWood, V(0, 30, 25))
                .Add(V(0, 0.5f, -0.9f), V(0.5f, 0.9f, 1.1f), L5Palette.RootWood, V(25, 0, 0))
                .Add(V(1.4f, 8f, 0), V(2.6f, 0.5f, 0.5f), L5Palette.Bark, V(0, 0, 25))
                .Add(V(-1.3f, 9f, 0.3f), V(2.2f, 0.45f, 0.45f), L5Palette.Bark, V(0, 20, -28))
                .Add(V(0, 11f, 0), V(5f, 2.2f, 5f), L5Palette.Leaves)
                .Add(V(1.2f, 12.4f, 0.5f), V(3.6f, 1.6f, 3.4f), L5Palette.LeavesLight)
                .Add(V(-1.6f, 10.2f, -1f), V(2.8f, 1.6f, 2.6f), L5Palette.Leaves)
                .Add(V(2.6f, 9.4f, 0.4f), V(2f, 1.4f, 2.2f), L5Palette.LeavesLight);
            GameObject tr = L2Core.Begin("Arvore_Ancia", tree);
            L2Core.Box(tr, V(0, 5f, 0), V(1.4f, 10f, 1.4f));
            L5Core.AddFx(tr, "FX5_Folhas_Caindo", V(0, 10f, 0));
            L2Core.Save(tr, G, "Árvore anciã (tronco e copa)");

            VoxelModel leaf = new VoxelModel()
                .Add(V(0, 0.3f, 0), V(1.8f, 0.7f, 1.4f), L5Palette.Leaves, V(0, 10, 0))
                .Add(V(0.5f, 0.6f, 0.2f), V(1.1f, 0.6f, 1f), L5Palette.LeavesLight, V(0, -20, 0))
                .Add(V(-0.6f, 0.2f, -0.3f), V(0.9f, 0.5f, 0.8f), L5Palette.Leaves, V(0, 35, 0));
            Deco("Folhagem", "Folhagem", leaf, G);

            VoxelModel root = new VoxelModel();
            for (int i = 0; i < 5; i++)
                root.Add(V(i * 0.9f - 1.8f, 0.25f + Mathf.Sin(i * 1.3f) * 0.12f, Mathf.Sin(i * 0.9f) * 0.25f), V(1.1f, 0.45f - i * 0.04f, 0.5f - i * 0.04f), L5Palette.RootWood, V(0, i * 9 - 18, Mathf.Sin(i) * 10f));
            Deco("Raiz_Grossa", "Raiz grossa", root, G);

            VoxelModel hang = new VoxelModel();
            for (int i = 0; i < 6; i++)
            {
                float len = 1.2f + (i * 37 % 10) / 10f * 2.2f;
                hang.Add(V((i - 2.5f) * 0.3f, -len * 0.5f, ((i * 7) % 3 - 1) * 0.15f), V(0.07f, len, 0.07f), L5Palette.RootWood);
                hang.Add(V((i - 2.5f) * 0.3f, -len * 0.7f, ((i * 7) % 3 - 1) * 0.15f), V(0.25f, 0.18f, 0.2f), L5Palette.Leaves);
            }
            Deco("Raizes_Verdes_Pendentes", "Raízes pendentes com folhas", hang, G);

            VoxelModel bush = new VoxelModel()
                .Add(V(0, 0.45f, 0), V(1.4f, 0.9f, 1.2f), L5Palette.Leaves)
                .Add(V(0.3f, 0.85f, 0.1f), V(0.9f, 0.5f, 0.8f), L5Palette.LeavesLight);
            for (int i = 0; i < 6; i++) bush.Add(V(Mathf.Cos(i * 1.1f) * 0.6f, 0.7f + (i % 2) * 0.3f, Mathf.Sin(i * 1.1f) * 0.5f), V(0.14f, 0.14f, 0.14f), i % 2 == 0 ? L5Palette.FlowerRed : L5Palette.FlowerYellow);
            Deco("Arbusto_Florido", "Arbusto florido", bush, G);

            VoxelModel grass = new VoxelModel();
            for (int i = 0; i < 12; i++)
            {
                float h = 0.5f + (i * 13 % 10) / 10f * 0.7f;
                grass.Add(V(Mathf.Cos(i * 2.4f) * 0.5f, h * 0.5f, Mathf.Sin(i * 2.4f) * 0.5f), V(0.06f, h, 0.06f), i % 3 == 0 ? L5Palette.LeavesLight : L5Palette.Grass, V((i % 5 - 2) * 6, i * 30, (i % 3 - 1) * 8));
            }
            Deco("Capim_Alto", "Capim alto", grass, G);

            VoxelModel flowers = new VoxelModel();
            Material[] fm = { L5Palette.FlowerYellow, L5Palette.FlowerRed, L5Palette.FlowerViolet };
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = V(Mathf.Cos(i * 2.1f) * 0.7f, 0, Mathf.Sin(i * 2.1f) * 0.6f);
                flowers.Add(p + V(0, 0.2f, 0), V(0.04f, 0.4f, 0.04f), L5Palette.Grass);
                flowers.Add(p + V(0, 0.42f, 0), V(0.16f, 0.08f, 0.16f), fm[i % 3]);
            }
            Deco("Flores_Silvestres", "Flores silvestres", flowers, G);

            VoxelModel fern = new VoxelModel();
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                fern.Add(Quaternion.Euler(0, a, 0) * V(0, 0.45f, 0.5f), V(0.35f, 0.08f, 1.2f), L5Palette.Leaves, V(-30, a, 0));
            }
            Deco("Samambaia_Grande", "Samambaia grande", fern, G);

            VoxelModel stump = new VoxelModel()
                .Add(V(0, 0.4f, 0), V(1f, 0.8f, 1f), L5Palette.Bark)
                .Add(V(0, 0.82f, 0), V(0.9f, 0.06f, 0.9f), L5Palette.Wood)
                .Add(V(0.2f, 0.86f, 0.1f), V(0.5f, 0.06f, 0.5f), L5Palette.Moss);
            Solid("Toco_Musgoso", "Toco musgoso", stump, G, false);

            VoxelModel shroom = new VoxelModel();
            for (int i = 0; i < 4; i++)
            {
                float h = 0.25f + i * 0.12f;
                Vector3 p = V(Mathf.Cos(i * 1.9f) * 0.3f, 0, Mathf.Sin(i * 1.9f) * 0.3f);
                shroom.Add(p + V(0, h * 0.5f, 0), V(0.07f, h, 0.07f), L5Palette.Plaster);
                shroom.Add(p + V(0, h, 0), V(0.25f, 0.08f, 0.25f), L5Palette.Mushroom);
            }
            Deco("Cogumelos_da_Superficie", "Cogumelos da superfície", shroom, G);

            VoxelModel creeper = new VoxelModel();
            for (int i = 0; i < 7; i++)
                creeper.Add(V((i - 3) * 0.45f, 1.4f + Mathf.Sin(i * 1.7f) * 0.6f, 0.03f), V(0.5f, 2.6f - (i % 3) * 0.5f, 0.06f), i % 2 == 0 ? L5Palette.Vine : L5Palette.VineDark);
            Deco("Trepadeira_de_Parede", "Trepadeira de parede", creeper, G);

            VoxelModel litter = new VoxelModel();
            for (int i = 0; i < 16; i++)
                litter.Add(V(Mathf.Cos(i * 2.7f) * (0.3f + i % 5 * 0.25f), 0.01f, Mathf.Sin(i * 2.7f) * (0.3f + i % 4 * 0.3f)), V(0.2f, 0.02f, 0.12f), i % 3 == 0 ? L5Palette.FlowerYellow : L5Palette.Leaves, V(0, i * 37, 0));
            Deco("Folhas_no_Chao", "Folhas no chão", litter, G);
        }

        // ================================================================== Plataformas do parkour (origem no topo)

        /// <summary>
        /// Plataformas da última sala, todas com a origem no centro do topo (onde John pisa) e o corpo descendo para
        /// o vazio: torrões de terra com grama (P e G), galho grosso, ponte de raiz, plataforma do templo e toco.
        /// </summary>
        private static void BuildPlatforms()
        {
            const AssetCategoryType C = AssetCategoryType.Arquitetura;
            Clod("Torrao_de_Terra_P", "Torrão de terra flutuante (pequeno)", 2.4f, 2.4f, 2.6f);
            Clod("Torrao_de_Terra_G", "Torrão de terra flutuante (grande)", 4f, 3.5f, 3.4f);

            VoxelModel branch = new VoxelModel()
                .Add(V(0, -0.3f, 0), V(3.6f, 0.6f, 1.5f), L5Palette.Bark)
                .Add(V(0, -0.02f, 0), V(3.4f, 0.06f, 1.3f), L5Palette.Moss)
                .Add(V(-2.1f, -0.25f, 0), V(0.8f, 0.5f, 1.1f), L5Palette.Bark, V(0, 0, 18))
                .Add(V(1.5f, 0.2f, 0.75f), V(0.9f, 0.45f, 0.5f), L5Palette.Leaves)
                .Add(V(-1.2f, 0.18f, -0.75f), V(0.8f, 0.4f, 0.4f), L5Palette.LeavesLight);
            GameObject br = L2Core.Begin("Galho_Grosso", branch);
            L2Core.Box(br, V(0, -0.3f, 0), V(3.6f, 0.6f, 1.5f));
            L2Core.Save(br, AssetCategoryType.Vegetacao, "Galho grosso (plataforma)");

            VoxelModel rootBridge = new VoxelModel()
                .Add(V(0, -0.35f, 0), V(1.2f, 0.7f, 7f), L5Palette.RootWood)
                .Add(V(0.3f, -0.6f, 1.5f), V(0.5f, 0.5f, 3f), L5Palette.RootWood, V(0, 8, 10))
                .Add(V(-0.25f, -0.55f, -2f), V(0.45f, 0.45f, 2.6f), L5Palette.RootWood, V(0, -6, -8))
                .Add(V(0, -0.01f, 0), V(1f, 0.04f, 6.6f), L5Palette.Moss);
            for (int i = 0; i < 4; i++) rootBridge.Add(V(((i % 2) - 0.5f) * 0.9f, -1.2f, -2.5f + i * 1.7f), V(0.08f, 1.2f, 0.08f), L5Palette.RootWood);
            GameObject rb = L2Core.Begin("Raiz_Ponte", rootBridge);
            L2Core.Box(rb, V(0, -0.35f, 0), V(1.2f, 0.7f, 7f));
            L2Core.Save(rb, AssetCategoryType.Vegetacao, "Ponte de raiz (equilíbrio)");

            VoxelModel templeTop = new VoxelModel()
                .Add(V(0, -3f, 0), V(3f, 6f, 3f), L5Palette.TempleStone)
                .Add(V(0, -0.15f, 0), V(3.2f, 0.3f, 3.2f), L5Palette.TempleDark)
                .Add(V(0, -1.2f, 1.52f), V(2.6f, 0.4f, 0.04f), L5Palette.CarvedBand)
                .Add(V(0.9f, 0.04f, -0.8f), V(1f, 0.08f, 0.9f), L5Palette.Moss)
                .Add(V(-1.6f, -2f, 0.5f), V(0.2f, 3.6f, 0.2f), L5Palette.Vine);
            GameObject tt = L2Core.Begin("Plataforma_do_Templo", templeTop);
            L2Core.Box(tt, V(0, -3f, 0), V(3f, 6f, 3f));
            L2Core.Save(tt, C, "Plataforma do templo em ruínas");

            VoxelModel stumpTop = new VoxelModel()
                .Add(V(0, -2f, 0), V(2.2f, 4f, 2.2f), L5Palette.Bark)
                .Add(V(0, -0.03f, 0), V(2f, 0.06f, 2f), L5Palette.Wood)
                .Add(V(1.2f, -3.5f, 0.3f), V(0.9f, 1.5f, 0.6f), L5Palette.RootWood, V(0, 0, -20))
                .Add(V(-1.1f, -3.6f, -0.4f), V(0.8f, 1.4f, 0.6f), L5Palette.RootWood, V(0, 20, 20));
            GameObject sp = L2Core.Begin("Toco_Plataforma", stumpTop);
            L2Core.Box(sp, V(0, -2f, 0), V(2.2f, 4f, 2.2f));
            L2Core.Save(sp, AssetCategoryType.Vegetacao, "Toco gigante (plataforma)");
        }

        /// <summary>
        /// Torrão de terra flutuante: topo de grama, corpo de terra afunilando e raízes penduradas.
        /// </summary>
        /// <param name="id">Prefab.</param>
        /// <param name="display">Nome legível.</param>
        /// <param name="w">Largura do topo.</param>
        /// <param name="d">Profundidade do topo.</param>
        /// <param name="h">Altura do corpo.</param>
        private static void Clod(string id, string display, float w, float d, float h)
        {
            VoxelModel m = new VoxelModel()
                .Add(V(0, -0.2f, 0), V(w, 0.4f, d), L5Palette.Grass)
                .Add(V(0, -0.4f - h * 0.25f, 0), V(w * 0.95f, h * 0.5f, d * 0.95f), L5Palette.Soil)
                .Add(V(0, -0.4f - h * 0.7f, 0), V(w * 0.6f, h * 0.45f, d * 0.6f), L5Palette.Soil, V(0, 20, 0));
            for (int i = 0; i < 4; i++)
                m.Add(V(Mathf.Cos(i * 1.6f) * w * 0.3f, -h - 0.4f - i * 0.2f, Mathf.Sin(i * 1.6f) * d * 0.3f), V(0.08f, 1.2f + i * 0.3f, 0.08f), L5Palette.RootWood);
            m.Add(V(w * 0.25f, 0.15f, d * 0.2f), V(0.5f, 0.3f, 0.4f), L5Palette.Grass, V(0, 30, 0));
            GameObject go = L2Core.Begin(id, m);
            L2Core.Box(go, V(0, -0.2f - h * 0.25f, 0), V(w, 0.4f + h * 0.5f, d));
            L2Core.Save(go, AssetCategoryType.Terreno, display);
        }

        // ================================================================== Mecanismos

        /// <summary>
        /// Vinhas que queimam (larga e estreita), marca oculta (só aparece com a luz), marca do totem (indica lugares
        /// seguros para o checkpoint), raio de sol, cristal rosado e a porta de luz (saída da masmorra).
        /// </summary>
        private static void BuildMechanisms()
        {
            Vines("Vinhas_Queimaveis", "Vinhas que bloqueiam a passagem (queimam)", 4.2f, 3.6f);
            Vines("Vinhas_Queimaveis_Estreitas", "Vinhas do nicho secreto (queimam)", 2.8f, 2.6f);

            // Marca oculta: glifo dourado que só aparece com a luz da tocha (TorchRevealable).
            GameObject mark = new GameObject("Marca_Oculta");
            GameObject glyph = L2Core.Child(mark, "Glifo", V(0, 0, 0.02f), new VoxelModel()
                .Add(V(0, 0, 0), V(0.9f, 0.12f, 0.03f), L5Palette.GlyphGlow)
                .Add(V(0, 0, 0), V(0.12f, 0.9f, 0.03f), L5Palette.GlyphGlow)
                .Add(V(0.3f, 0.3f, 0), V(0.3f, 0.12f, 0.03f), L5Palette.GlyphGlow, V(0, 0, 45))
                .Add(V(-0.3f, -0.3f, 0), V(0.3f, 0.12f, 0.03f), L5Palette.GlyphGlow, V(0, 0, 45)));
            TorchRevealable tr = mark.AddComponent<TorchRevealable>();
            tr.targets = new Renderer[] { glyph.GetComponent<MeshRenderer>() };
            tr.requiredSignals = 99;
            L2Core.Save(mark, AssetCategoryType.Inscricoes, "Marca oculta (revelada pela tocha)");

            // Marca do totem: anel de musgo brilhante no chão — superfícies estratégicas para o checkpoint.
            VoxelModel ring = new VoxelModel();
            for (int i = 0; i < 8; i++)
                ring.Add(Quaternion.Euler(0, i * 45f, 0) * V(0, 0.015f, 0.55f), V(0.4f, 0.03f, 0.12f), L5Palette.TotemMark, V(0, i * 45f, 0));
            GameObject rg = L2Core.Begin("Marca_do_Totem", ring);
            L2Core.PointLight(rg, "Brilho", V(0, 0.4f, 0), new Color(0.4f, 1f, 0.6f), 2.2f, 0.7f);
            L2Core.Save(rg, AssetCategoryType.Mecanismos, "Marca do totem (lugar firme para o checkpoint)");

            // Raio de sol: feixe translúcido inclinado com luz e pólen.
            GameObject beam = new GameObject("Feixe_de_Sol");
            L2Core.Child(beam, "Feixe", V(0, -4f, 0), new VoxelModel().Add(Vector3.zero, V(1.6f, 8f, 1.6f), L5Palette.SunBeam, V(8, 0, 6)));
            Light sun = L2Core.PointLight(beam, "Luz", V(0, -6f, 0), new Color(1f, 0.93f, 0.72f), 9f, 1.4f, false, LightmapBakeType.Mixed);
            sun.shadows = LightShadows.None;
            L5Core.AddFx(beam, "FX5_Polen", V(0, -5f, 0));
            L2Core.Save(beam, AssetCategoryType.Iluminacao, "Raio de sol (feixe com pólen)");

            VoxelModel crystal = new VoxelModel();
            L3Props.Spike(crystal, Vector3.zero, 1.4f, 0.45f, V(0, 0, 8), L5Palette.CrystalPink);
            L3Props.Spike(crystal, V(0.35f, 0, 0.1f), 0.9f, 0.3f, V(0, 30, -22), L5Palette.CrystalPink);
            L3Props.Spike(crystal, V(-0.3f, 0, -0.15f), 0.7f, 0.25f, V(0, -20, 25), L5Palette.CrystalPink);
            GameObject cy = L2Core.Begin("Cristal_Rosado", crystal);
            L2Core.PointLight(cy, "Luz", V(0, 0.9f, 0), new Color(1f, 0.55f, 0.8f), 5f, 1.1f, false, LightmapBakeType.Mixed);
            L2Core.Save(cy, AssetCategoryType.Iluminacao, "Cristal rosado (luz)");

            BuildExitDoor();
        }

        /// <summary>
        /// Cortina de vinhas que bloqueia a passagem (BurnableVines): colisor sólido na raiz e o visual com o pivô
        /// no topo (assim ele encolhe para cima ao queimar).
        /// </summary>
        /// <param name="id">Prefab.</param>
        /// <param name="display">Nome legível.</param>
        /// <param name="w">Largura.</param>
        /// <param name="h">Altura.</param>
        private static void Vines(string id, string display, float w, float h)
        {
            GameObject go = new GameObject(id);
            VoxelModel m = new VoxelModel();
            int strands = Mathf.RoundToInt(w / 0.3f);
            for (int i = 0; i < strands; i++)
            {
                float x = -w * 0.5f + (i + 0.5f) * (w / strands);
                float len = h * (0.88f + (i * 37 % 10) / 100f);
                m.Add(V(x, -len * 0.5f, ((i * 7) % 3 - 1) * 0.06f), V(0.22f, len, 0.12f), i % 3 == 0 ? L5Palette.VineDark : L5Palette.Vine);
                if (i % 2 == 0) m.Add(V(x + 0.05f, -len * (0.3f + (i % 4) * 0.15f), 0.08f), V(0.32f, 0.22f, 0.08f), L5Palette.Leaves);
            }
            m.Add(V(0, -0.1f, 0), V(w + 0.2f, 0.25f, 0.3f), L5Palette.RootWood);
            GameObject visual = L2Core.Child(go, "Visual", V(0, h, 0), m);
            BoxCollider block = L2Core.Box(go, V(0, h * 0.5f, 0), V(w, h, 0.5f));
            BurnableVines bv = go.AddComponent<BurnableVines>();
            bv.prompt = "Queimar as vinhas";
            bv.blockers = new Collider[] { block };
            bv.visual = visual.transform;
            bv.renderers = new Renderer[] { visual.GetComponent<MeshRenderer>() };
            bv.burnEffects = L5Core.FindAll("FX5_Fogo_das_Vinhas", "FX5_Fogo_das_Vinhas", "FX5_Fumaca_das_Vinhas", "FX5_Cinzas");
            bv.effectCount = Mathf.RoundToInt(w * 1.5f);
            bv.effectArea = V(w, h, 0.3f);
            bv.burnClip = L5Core.Clip("vine_burn");
            bv.firstTimeTip = "Vinhas secas bloqueiam a passagem. Com a tocha acesa [F], aproxime-se e queime-as [E].";
            L2Core.Save(go, AssetCategoryType.Mecanismos, display);
        }

        /// <summary>
        /// Porta de luz branca (ExitLightDoor): moldura de pedra clara com faixa de glifos e degraus, plano de luz
        /// branca intensa, luzes pontual e spot, partículas de luz, som contínuo e um gatilho de interação na frente.
        /// A frente fica no +Z local.
        /// </summary>
        private static void BuildExitDoor()
        {
            VoxelModel frame = new VoxelModel()
                .Add(V(-2f, 2.5f, 0), V(1f, 5f, 1.2f), L5Palette.ExitFrame)
                .Add(V(2f, 2.5f, 0), V(1f, 5f, 1.2f), L5Palette.ExitFrame)
                .Add(V(0, 5.4f, 0), V(5.2f, 0.9f, 1.3f), L5Palette.ExitFrame)
                .Add(V(0, 5.4f, 0.66f), V(3.4f, 0.4f, 0.04f), L5Palette.CarvedBand)
                .Add(V(0, 6.05f, 0), V(1.4f, 0.4f, 0.8f), L5Palette.Gold)
                .Add(V(0, 0.1f, 1f), V(5f, 0.2f, 1f), L5Palette.TempleDark)
                .Add(V(-2.4f, 3.5f, 0.62f), V(0.3f, 3f, 0.08f), L5Palette.Vine)
                .Add(V(2.3f, 4.2f, 0.62f), V(0.3f, 2f, 0.08f), L5Palette.Vine);
            GameObject go = L2Core.Begin("Porta_da_Luz", frame);
            L2Core.Box(go, V(-2f, 2.5f, 0), V(1f, 5f, 1.2f));
            L2Core.Box(go, V(2f, 2.5f, 0), V(1f, 5f, 1.2f));
            L2Core.Box(go, V(0, 5.4f, 0), V(5.2f, 0.9f, 1.3f));
            GameObject glow = L2Core.Child(go, "LuzBranca", V(0, 2.5f, -0.1f), new VoxelModel().Add(Vector3.zero, V(3f, 5f, 0.2f), L5Palette.ExitLight));
            L2Core.Box(glow, Vector3.zero, V(3f, 5f, 0.4f));

            Light point = L2Core.PointLight(go, "LuzPontual", V(0, 2.5f, 1.8f), new Color(1f, 0.98f, 0.92f), 16f, 3.5f, false, LightmapBakeType.Mixed);
            point.shadows = LightShadows.Soft;
            GameObject spotGo = new GameObject("LuzSpot");
            spotGo.transform.SetParent(go.transform, false);
            spotGo.transform.localPosition = V(0, 3.2f, 0.4f);
            spotGo.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            Light spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = Color.white;
            spot.range = 22f;
            spot.spotAngle = 70f;
            spot.intensity = 5f;
            spot.shadows = LightShadows.None;
            L5Core.AddFx(go, "FX5_Luz_da_Saida", V(0, 2.5f, 0.2f));

            AudioSource hum = go.AddComponent<AudioSource>();
            hum.clip = L5Core.Clip("light_hum");
            hum.loop = true;
            hum.playOnAwake = true;
            hum.volume = 0.5f;
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = 2f;
            hum.maxDistance = 22f;

            GameObject burst = new GameObject("PontoDoClarao");
            burst.transform.SetParent(go.transform, false);
            burst.transform.localPosition = V(0, 2.2f, 0.6f);

            GameObject use = new GameObject("Interacao");
            use.transform.SetParent(go.transform, false);
            use.layer = InteractableLayer;
            L2Core.Box(use, V(0, 1.5f, 1.4f), V(3f, 3f, 2.2f), true);

            ExitLightDoor door = go.AddComponent<ExitLightDoor>();
            door.prompt = "Atravessar a luz";
            door.lights = new[] { point, spot };
            door.burstEffects = L5Core.FindAll("FX5_Explosao_de_Luz", "FX_Sparkle");
            door.burstPoint = burst.transform;
            door.hum = hum;
            door.crossClip = L5Core.Clip("exit_light");
            L2Core.Save(go, AssetCategoryType.Mecanismos, "Porta de luz branca (saída da masmorra)");
        }

        // ================================================================== Artefatos

        /// <summary>
        /// Os três artefatos opcionais do nível: a Coroa de Añang (nicho atrás das vinhas), o Disco Solar (templo) e o
        /// Cetro do Líder (galho alto da última sala).
        /// </summary>
        private static void BuildArtifacts()
        {
            VoxelModel crown = new VoxelModel().Add(V(0, 0, 0), V(0.6f, 0.18f, 0.6f), L5Palette.Gold);
            for (int i = 0; i < 6; i++)
                crown.Add(Quaternion.Euler(0, i * 60f, 0) * V(0, 0.18f, 0.27f), V(0.1f, 0.22f, 0.06f), L5Palette.Gold, V(0, i * 60f, 0));
            crown.Add(V(0, 0.05f, 0.31f), V(0.14f, 0.12f, 0.04f), L5Palette.CrystalPink);
            Artifact("Coroa_de_Anang", "Coroa de Añang", crown, new Color(1f, 0.8f, 0.4f));

            VoxelModel disc = new VoxelModel().Add(Vector3.zero, V(0.75f, 0.75f, 0.08f), L5Palette.Gold);
            for (int i = 0; i < 8; i++)
                disc.Add(Quaternion.Euler(0, 0, i * 45f) * V(0, 0.48f, 0), V(0.1f, 0.22f, 0.06f), L5Palette.Gold, V(0, 0, i * 45f));
            disc.Add(V(0, 0, 0.05f), V(0.25f, 0.25f, 0.04f), L5Palette.Ember);
            Artifact("Disco_Solar", "Disco Solar", disc, new Color(1f, 0.75f, 0.3f));

            VoxelModel scepter = new VoxelModel()
                .Add(V(0, 0, 0), V(0.08f, 1f, 0.08f), L5Palette.Gold)
                .Add(V(0, 0.55f, 0), V(0.22f, 0.22f, 0.22f), L5Palette.CrystalPink, V(45, 0, 45))
                .Add(V(0, 0.4f, 0), V(0.3f, 0.06f, 0.06f), L5Palette.Gold);
            Artifact("Cetro_do_Lider", "Cetro do Líder Espiritual", scepter, new Color(1f, 0.55f, 0.8f));
        }

        /// <summary>
        /// Artefato coletável (gira, brilha fraco), no mesmo formato dos níveis anteriores.
        /// </summary>
        /// <param name="id">Prefab.</param>
        /// <param name="artifactName">Nome do artefato.</param>
        /// <param name="model">Modelo.</param>
        /// <param name="glow">Cor do brilho.</param>
        private static void Artifact(string id, string artifactName, VoxelModel model, Color glow)
        {
            GameObject go = new GameObject(id);
            go.tag = GameTags.Artifact;
            go.layer = InteractableLayer;
            GameObject visual = L2Core.Child(go, "Visual", V(0, 0.7f, 0), model);
            Spinner spin = visual.AddComponent<Spinner>();
            spin.degreesPerSecond = V(0, 70f, 0);
            spin.bobAmplitude = 0.08f;
            L2Core.Sphere(go, V(0, 0.7f, 0), 0.6f, true);
            Collectible c = go.AddComponent<Collectible>();
            c.type = CollectibleType.Artifact;
            c.artifactName = artifactName;
            c.pickupEffect = L5Core.Find("FX_Sparkle");
            L5Core.AddFx(go, "FX_Glint", V(0, 0.7f, 0));
            L2Core.PointLight(go, "Brilho", V(0, 1f, 0), glow, 2.8f, 1f);
            L2Core.Save(go, AssetCategoryType.Tesouros, artifactName + " (artefato)");
        }
    }
}
