using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// Interface do Nível 4: reaproveita o HUD de combate do Nível 2 (munição, mira, pedras) e acrescenta o
    /// painel da furtividade (olho de visibilidade, postura, tocha, ruído, lugar), a lista de ogros, o aviso de
    /// perigo com vinheta e as setas. Também cria a cena provisória do Nível 5 e o botão "Nível 4" no menu.
    /// </summary>
    public static class L4UI
    {
        private static Sprite eyeClosed, eyeHalf, eyeOpen, torchOn, torchOff, arrow, ear;

        /// <summary>
        /// Ícones em pixel art.
        /// </summary>
        public static void BuildSprites()
        {
            var pal = new Dictionary<char, Color>
            {
                { 'K', new Color(0.06f, 0.06f, 0.07f) }, { 'W', Color.white }, { 'G', new Color(0.7f, 0.7f, 0.72f) },
                { 'B', new Color(0.45f, 0.3f, 0.16f) }, { 'b', new Color(0.3f, 0.2f, 0.1f) }, { 'Y', new Color(1f, 0.85f, 0.35f) },
                { 'O', new Color(1f, 0.55f, 0.15f) }, { 'R', new Color(1f, 0.3f, 0.15f) }
            };
            eyeOpen = L2Core.PixelSprite("ui4_olho_aberto", new[]
            {
                "................",
                ".....KKKKKK.....",
                "...KKWWWWWWKK...",
                "..KWWWWKKWWWWK..",
                ".KWWWWKKKKWWWWK.",
                "KWWWWKKWWKKWWWWK",
                ".KWWWWKKKKWWWWK.",
                "..KWWWWKKWWWWK..",
                "...KKWWWWWWKK...",
                ".....KKKKKK.....",
                "................"
            }, pal);
            eyeHalf = L2Core.PixelSprite("ui4_olho_meio", new[]
            {
                "................",
                "................",
                "................",
                ".KKKKKKKKKKKKKK.",
                "KWWWWWKKKKWWWWWK",
                "KWWWWKKWWKKWWWWK",
                ".KWWWWKKKKWWWWK.",
                "..KWWWWKKWWWWK..",
                "...KKWWWWWWKK...",
                ".....KKKKKK.....",
                "................"
            }, pal);
            eyeClosed = L2Core.PixelSprite("ui4_olho_fechado", new[]
            {
                "................",
                "................",
                "................",
                "................",
                "................",
                "KKKKKKKKKKKKKKKK",
                ".KWWWWWWWWWWWWK.",
                "..KKWWWWWWWWKK..",
                ".K..KKKKKKKK..K.",
                "K...K..K...K...K",
                "................"
            }, pal);
            torchOn = L2Core.PixelSprite("ui4_tocha_acesa", new[]
            {
                "....R.....",
                "...ROR....",
                "...OYOR...",
                "..ROYYO...",
                "..OYYYO...",
                "...KbbK...",
                "....BK....",
                "....BK....",
                "....bK....",
                "....BK....",
                "....bK....",
                "....KK...."
            }, pal);
            torchOff = L2Core.PixelSprite("ui4_tocha_apagada", new[]
            {
                "...G......",
                "....G.....",
                "...G......",
                "..........",
                "...KKKK...",
                "...KbbK...",
                "....BK....",
                "....BK....",
                "....bK....",
                "....BK....",
                "....bK....",
                "....KK...."
            }, pal);
            arrow = L2Core.PixelSprite("ui4_seta", new[]
            {
                "......KK......",
                ".....KWWK.....",
                "....KWWWWK....",
                "...KWWWWWWK...",
                "..KWWWWWWWWK..",
                ".KKKKWWWWKKKK.",
                "....KWWWWK....",
                "....KWWWWK....",
                "....KKKKKK...."
            }, pal);
            ear = L2Core.PixelSprite("ui4_ruido", new[]
            {
                "......K.....K.",
                "...KK..K..K..K",
                "..KWWK..K..K.K",
                ".KWWWK..K..K.K",
                "KWWWWK..K..K.K",
                ".KWWWK..K..K.K",
                "..KWWK..K..K.K",
                "...KK..K..K..K",
                "......K.....K."
            }, pal);
        }

        // ================================================================== HUD

        /// <summary>
        /// Monta o Canvas do Nível 4.
        /// </summary>
        /// <param name="combat">Combate (revólver e pedras).</param>
        /// <param name="stealth">Furtividade do jogador.</param>
        /// <param name="torch">Tocha.</param>
        /// <returns>O UIManager.</returns>
        public static UIManager BuildHUD(PlayerCombat combat, PlayerStealth stealth, StealthTorch torch)
        {
            UIManager ui = L2UI.BuildHUD(combat);
            Transform c = ui.transform;
            Transform enemies = c.Find("InimigosDaSala");
            if (enemies != null) Object.DestroyImmediate(enemies.gameObject);
            CombatHUD ch = ui.GetComponent<CombatHUD>();
            if (ch != null) { ch.enemyPanel = null; ch.enemyText = null; }

            Transform help = c.Find("Controles/Texto");
            if (help != null)
                help.GetComponent<Text>().text = "WASD mover · Shift correr · C/Ctrl agachar · F tocha · E interagir (apagar chamas, pegar pedras) · G pedra · Clique atirar · Botão dir. mirar · Esc pausa";
            RectTransform helpRt = c.Find("Controles") as RectTransform;
            if (helpRt != null) helpRt.sizeDelta = new Vector2(1600, 40);

            Transform defeat = c.Find("TelaDeDerrota/Caixa/Titulo/Texto");
            if (defeat != null)
            {
                Text dt = defeat.GetComponent<Text>();
                if (dt != null) dt.text = "O ogro te esmagou!\n<size=28>Um golpe basta. Volte ao começo do trecho e tente outro caminho.</size>";
            }

            AddStealthLayer(ui, stealth, torch);
            L2Core.Tag(ui.gameObject, AssetCategoryType.Interface, "HUD mínimo da furtividade (olho e borda de perigo)");
            if (ui.pausePanel != null) L2Core.Tag(ui.pausePanel, AssetCategoryType.Interface, "Menu de pausa (reiniciar sala/jogo)");
            if (ui.gameOverPanel != null) L2Core.Tag(ui.gameOverPanel, AssetCategoryType.Interface, "Tela de derrota (voltar ao checkpoint)");
            if (ui.completePanel != null) L2Core.Tag(ui.completePanel, AssetCategoryType.Interface, "Tela de nível concluído (próximo nível)");
            if (ui.journalPanel != null) L2Core.Tag(ui.journalPanel, AssetCategoryType.Interface, "Diário de habilidades");
            return ui;
        }

        /// <summary>
        /// Acrescenta a um HUD já montado a camada da furtividade: o olho de visibilidade (canto inferior esquerdo),
        /// a borda de perigo (amarela/vermelha, pulsando) com o batimento cardíaco e a linha de dicas rápidas.
        /// Usada pelo Nível 4 e reaproveitada pelo Nível 5 (sala de furtividade). Precisa de BuildSprites antes.
        /// </summary>
        /// <param name="ui">HUD do nível.</param>
        /// <param name="stealth">Furtividade do jogador.</param>
        /// <param name="torch">Tocha.</param>
        /// <returns>O StealthHUD criado.</returns>
        public static StealthHUD AddStealthLayer(UIManager ui, PlayerStealth stealth, StealthTorch torch)
        {
            Transform c = ui.transform;
            StealthHUD hud = ui.gameObject.AddComponent<StealthHUD>();
            hud.stealth = stealth;
            hud.torch = torch;
            hud.eyeClosed = eyeClosed;
            hud.eyeHalf = eyeHalf;
            hud.eyeOpen = eyeOpen;
            hud.torchOn = torchOn;
            hud.torchOff = torchOff;

            // Interface mínima: só um olho pequeno (a cor mostra a visibilidade de John) no canto inferior esquerdo.
            // O perigo aparece só na borda da tela (amarela / vermelha, pulsando na perseguição). Tocha, revólver e
            // pedras ficam na barra de itens (criada em tempo de execução pelo UIManager).
            hud.minimal = true;
            RectTransform eye = UIFactory.Rect(c, "OlhoDeVisibilidade", new Vector2(0, 0), new Vector2(0, 0), new Vector2(26, 22), new Vector2(64, 44), new Vector2(0, 0));
            hud.eyeIcon = eye.gameObject.AddComponent<Image>();
            hud.eyeIcon.sprite = eyeClosed;
            hud.eyeIcon.preserveAspect = true;
            hud.eyeIcon.raycastTarget = false;
            Shadow eyeShadow = eye.gameObject.AddComponent<Shadow>();
            eyeShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            eyeShadow.effectDistance = new Vector2(2, -2);

            // Vinheta de perigo (bordas da tela).
            RectTransform vig = UIFactory.Rect(c, "VinhetaDePerigo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            hud.vignette = vig.gameObject.AddComponent<Image>();
            hud.vignette.sprite = VignetteSprite();
            hud.vignette.color = new Color(0.7f, 0.05f, 0.02f, 0f);
            hud.vignette.raycastTarget = false;
            vig.SetAsFirstSibling();

            // Dicas rápidas.
            RectTransform hint = UIFactory.Rect(c, "DicaDaFurtividade", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(1200, 50), new Vector2(0.5f, 0));
            hud.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hud.hintGroup.alpha = 0f;
            hud.hintGroup.blocksRaycasts = false;
            hud.hintText = UIFactory.Label(hint, "Texto", "", 24, TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 1f));
            hud.hintText.fontStyle = FontStyle.Bold;

            // Batimento cardíaco (volume controlado pelo HUD).
            AudioSource hb = ui.gameObject.AddComponent<AudioSource>();
            hb.clip = L2Core.Clip("heartbeat");
            hb.loop = true;
            hb.playOnAwake = false;
            hb.volume = 0f;
            hb.spatialBlend = 0f;
            hud.heartbeat = hb;

            foreach (string menu in new[] { "DiarioDeHabilidades", "MenuDePausa", "TelaDeDerrota", "TelaNivelConcluido", "FlashDeDano", "Escurecimento" })
            {
                Transform m = c.Find(menu);
                if (m != null) m.SetAsLastSibling();
            }

            L2Core.Tag(eye.gameObject, AssetCategoryType.Interface, "Ícone de visibilidade (olho)");
            L2Core.Tag(vig.gameObject, AssetCategoryType.Interface, "Borda de perigo (amarela/vermelha, pulsando) com batimento");
            return hud;
        }

        /// <summary>
        /// Barra horizontal (fundo + preenchimento com pivô à esquerda).
        /// </summary>
        /// <param name="parent">Pai.</param>
        /// <param name="name">Nome.</param>
        /// <param name="pos">Posição (canto superior esquerdo).</param>
        /// <param name="width">Largura.</param>
        /// <param name="fillImage">Saída: imagem do preenchimento.</param>
        /// <returns>O preenchimento (escala X = valor).</returns>
        private static RectTransform Bar(RectTransform parent, string name, Vector2 pos, float width, out Image fillImage)
        {
            RectTransform back = UIFactory.Rect(parent, name, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(width, 14), new Vector2(0, 1));
            Image b = back.gameObject.AddComponent<Image>();
            b.color = new Color(0f, 0f, 0f, 0.6f);
            b.raycastTarget = false;
            RectTransform fill = UIFactory.Rect(back, "Preenchimento", new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, new Vector2(0, 0.5f));
            fill.offsetMin = new Vector2(2, 2);
            fill.offsetMax = new Vector2(-2, -2);
            fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = new Color(0.45f, 1f, 0.55f);
            fillImage.raycastTarget = false;
            return fill;
        }

        /// <summary>
        /// Textura de vinheta (transparente no centro, opaca nas bordas).
        /// </summary>
        /// <returns>O sprite.</returns>
        private static Sprite VignetteSprite()
        {
            // Só a moldura da tela: ~6% da largura nas laterais e ~10% da altura em cima e embaixo, sumindo para dentro.
            const int size = 128;
            const float bandX = 0.12f, bandY = 0.2f;
            Color[] c = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / size * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    float ax = Mathf.Clamp01(1f - (1f - dx) / bandX);
                    float ay = Mathf.Clamp01(1f - (1f - dy) / bandY);
                    float a = Mathf.Max(ax, ay);
                    c[y * size + x] = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                }
            Texture2D tex = L2Core.SavePng("ui4_vinheta", c, size, size, false, true, FilterMode.Bilinear, true);
            string path = AssetDatabase.GetAssetPath(tex);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ================================================================== Nível 5 provisório

        /// <summary>
        /// Cena "Level5": saída das galerias com a mensagem de que o Nível 5 está em construção (o totem do
        /// Nível 3 espera por ele), com botões para jogar o Nível 4 de novo ou voltar ao menu.
        /// </summary>
        public static void BuildLevel5Placeholder()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.08f, 0.1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.03f, 0.03f, 0.04f);
            RenderSettings.fogDensity = 0.05f;
            RenderSettings.skybox = null;

            GameObject set = new GameObject("Cenario");
            Place(set, "Saida_das_Galerias", new Vector3(0, 0, 4f), 180f);
            Place(set, "Rocha_Escura_G", new Vector3(-3.5f, 0, 3f), 20f);
            Place(set, "Rocha_Escura_M", new Vector3(3.2f, 0, 2.5f), -30f);
            Place(set, "Cogumelos_Altos", new Vector3(2.4f, 0, 5.5f), 0f);
            Place(set, "Fenda_de_Luz", new Vector3(0, 0, 6f), 0f);
            Place(set, "Restos_de_Minerador", new Vector3(-1.5f, 0, 1.5f), 40f);
            Place(set, "Pedregulhos_Soltos", new Vector3(1f, 0, 0.5f), 0f);
            Place(set, "FX4_Poeira_no_Ar", new Vector3(0, 1.5f, 3f), 0f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Chao";
            floor.transform.SetParent(set.transform, false);
            floor.transform.position = new Vector3(0, -0.5f, 4f);
            floor.transform.localScale = new Vector3(14f, 1f, 14f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = L4Palette.Dirt;

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 2f, -5f);
            camGo.transform.LookAt(new Vector3(0, 1.4f, 4f));
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.fieldOfView = 55f;
            camGo.AddComponent<AudioListener>();

            GameObject managers = new GameObject("Menu");
            AudioSource music = managers.AddComponent<AudioSource>();
            music.clip = L2Core.Clip("cave_ambience_ogres");
            music.loop = true;
            music.playOnAwake = true;
            music.volume = 0.5f;
            AudioSource click = managers.AddComponent<AudioSource>();
            click.clip = L2Core.Clip("ui_click");
            click.playOnAwake = false;
            SimpleSceneMenu menu = managers.AddComponent<SimpleSceneMenu>();
            menu.clickSource = click;

            GameObject canvas = UIFactory.Canvas("Interface");
            Transform c = canvas.transform;
            RectTransform box = UIFactory.Panel(c, "Caixa", new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(980, 560));
            RectTransform title = UIFactory.Rect(box, "Titulo", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -20), new Vector2(0, 120), new Vector2(0.5f, 1));
            UIFactory.Label(title, "Texto", "Nível 5 — Em breve", 52, TextAnchor.MiddleCenter, UIFactory.Accent).fontStyle = FontStyle.Bold;
            RectTransform body = UIFactory.Rect(box, "Corpo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            body.offsetMin = new Vector2(50, 210);
            body.offsetMax = new Vector2(-50, -150);
            UIFactory.Label(body, "Texto",
                "John escapou das galerias sem acordar a fúria dos ogros.\n" +
                "O Totem de Checkpoint do Nível 3 continua guardado para a próxima fase.\n\n<i>Esta fase ainda está em construção.</i>", 28, TextAnchor.UpperCenter, UIFactory.TextColor).supportRichText = true;
            Button again = UIFactory.Button(box, "Jogar o Nível 4 de novo", new Vector2(0, -150), 520f);
            Button toMenu = UIFactory.Button(box, "Menu principal", new Vector2(0, -235), 520f);
            menu.buttons = new[]
            {
                new SimpleSceneMenu.SceneButton { button = again, sceneName = "Level4" },
                new SimpleSceneMenu.SceneButton { button = toMenu, sceneName = "MainMenu" }
            };
            L2Core.Tag(canvas, AssetCategoryType.Interface, "Tela provisória do Nível 5");
            UIFactory.EventSystem();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Level4Builder.Level5ScenePath);
        }

        /// <summary>
        /// Instancia um prefab como filho de um grupo.
        /// </summary>
        /// <param name="parent">Grupo.</param>
        /// <param name="id">Prefab.</param>
        /// <param name="pos">Posição.</param>
        /// <param name="yaw">Rotação.</param>
        private static void Place(GameObject parent, string id, Vector3 pos, float yaw)
        {
            GameObject prefab = L2Core.Get(id);
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // ================================================================== Menu principal

        /// <summary>
        /// Acrescenta o botão "Nível 4" ao menu principal (se ainda não existir), reorganiza a coluna de botões
        /// e inclui os controles da furtividade na ajuda.
        /// </summary>
        /// <returns>true se a cena foi salva.</returns>
        public static bool PatchMainMenu()
        {
            if (!System.IO.File.Exists(LevelBuilder.MainMenuScenePath)) return false;
            var scene = EditorSceneManager.OpenScene(LevelBuilder.MainMenuScenePath, OpenSceneMode.Single);
            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            if (menu == null) return false;
            menu.level4Scene = "Level4";
            if (menu.level4Button == null && menu.playButton != null)
            {
                Transform col = menu.playButton.transform.parent;
                menu.level4Button = UIFactory.Button(col, "Nível 4", new Vector2(0, -39));
                Reposition(menu.playButton, new Vector2(0, 195));
                Reposition(menu.level2Button, new Vector2(0, 117));
                Reposition(menu.level3Button, new Vector2(0, 39));
                Reposition(menu.controlsButton, new Vector2(0, -117));
                Reposition(menu.quitButton, new Vector2(0, -195));
            }
            if (menu.controlsPanel != null)
            {
                Transform list = menu.controlsPanel.transform.Find("Caixa/Lista/Texto");
                Text help = list != null ? list.GetComponent<Text>() : null;
                if (help != null && !help.text.Contains("Nível 4"))
                {
                    help.text += "\nNível 4: C/Ctrl agachar · F acender/apagar a tocha · G pedra (distração)";
                    help.fontSize = 22;
                    EditorUtility.SetDirty(help);
                }
            }
            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
            return EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// Muda a posição de um botão existente.
        /// </summary>
        /// <param name="b">Botão.</param>
        /// <param name="pos">Posição.</param>
        private static void Reposition(Button b, Vector2 pos)
        {
            if (b == null) return;
            RectTransform rt = (RectTransform)b.transform;
            rt.anchoredPosition = pos;
            EditorUtility.SetDirty(rt);
        }
    }
}
