using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// Interface do Nível 5: junta as interfaces que o jogador já conhece — o HUD de combate do Nível 2 (munição,
    /// mira, inimigos restantes da sala), a camada da furtividade do Nível 4 (olho e borda de perigo) e os avisos do
    /// totem/queda do Nível 3 — e acrescenta a tela de conclusão do jogo (clarão branco, mensagem de fuga, resumo e
    /// os botões de reiniciar). Também acrescenta o botão "Nível 5" ao menu principal.
    /// </summary>
    public static class L5UI
    {
        /// <summary>
        /// Monta o Canvas do Nível 5.
        /// </summary>
        /// <param name="combat">Combate do jogador.</param>
        /// <param name="stealth">Furtividade do jogador.</param>
        /// <param name="torch">Tocha.</param>
        /// <param name="totem">Totem de checkpoint.</param>
        /// <param name="parkour">Parkour.</param>
        /// <param name="defeatTitle">Saída: texto do título da tela de derrota (o Level5Director troca conforme a causa).</param>
        /// <param name="screen">Saída: tela de conclusão do jogo.</param>
        /// <returns>O UIManager.</returns>
        public static UIManager BuildHUD(PlayerCombat combat, PlayerStealth stealth, StealthTorch torch, TotemAbility totem, ParkourController parkour,
                                         out Text defeatTitle, out GameCompletionScreen screen)
        {
            UIManager ui = L2UI.BuildHUD(combat);
            Transform c = ui.transform;

            Transform help = c.Find("Controles/Texto");
            if (help != null)
                help.GetComponent<Text>().text = "WASD mover · Shift correr · Espaço pular · E interagir · F tocha · Clique atirar · Botão dir. mirar · R recarregar · V golpe · G pedra · 1/2 arma · C/Ctrl agachar · T (segurar) totem · Esc pausa";
            RectTransform helpRt = c.Find("Controles") as RectTransform;
            if (helpRt != null) helpRt.sizeDelta = new Vector2(1900, 40);

            defeatTitle = null;
            Transform defeat = c.Find("TelaDeDerrota/Caixa/Titulo/Texto");
            if (defeat != null)
            {
                defeatTitle = defeat.GetComponent<Text>();
                if (defeatTitle != null)
                {
                    defeatTitle.supportRichText = true;
                    defeatTitle.text = "John caiu!\n<size=28>Volte ao começo da sala e tente outra estratégia.</size>";
                }
            }

            // Furtividade (Nível 4): olho de visibilidade, borda de perigo e batimento.
            L4UI.AddStealthLayer(ui, stealth, torch);

            // Parkour (Nível 3): aviso de posição do totem, aviso de queda e dicas.
            ParkourHUD ph = ui.gameObject.AddComponent<ParkourHUD>();
            ph.totem = totem;
            ph.parkour = parkour;
            RectTransform placement = UIFactory.Rect(c, "PosicaoDoTotem", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 360), new Vector2(1100, 90), new Vector2(0.5f, 0));
            ph.placementText = UIFactory.Label(placement, "Texto", "", 30, TextAnchor.MiddleCenter, Color.white);
            ph.placementText.fontStyle = FontStyle.Bold;
            ph.placementText.supportRichText = true;
            RectTransform info = UIFactory.Rect(c, "Checkpoint", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -240), new Vector2(560, 60), new Vector2(1, 1));
            ph.checkpointText = UIFactory.Label(info, "Texto", "Checkpoint: Início", 22, TextAnchor.UpperRight, UIFactory.Accent);
            RectTransform warn = UIFactory.Rect(c, "AvisoDeQueda", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(900, 70), new Vector2(0.5f, 0.5f));
            ph.voidWarning = warn.gameObject.AddComponent<CanvasGroup>();
            ph.voidWarning.blocksRaycasts = false;
            UIFactory.Label(warn, "Texto", "Caindo no vazio... voltando ao checkpoint", 34, TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 0.8f)).fontStyle = FontStyle.Bold;
            RectTransform hint = UIFactory.Rect(c, "DicaDoParkour", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 220), new Vector2(1100, 56), new Vector2(0.5f, 0));
            ph.hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            ph.hintGroup.blocksRaycasts = false;
            ph.hintText = UIFactory.Label(hint, "Texto", "", 26, TextAnchor.MiddleCenter, new Color(0.7f, 1f, 0.85f));
            ph.hintText.fontStyle = FontStyle.Bold;

            screen = BuildCompletionScreen(c);

            foreach (string menu in new[] { "DiarioDeHabilidades", "MenuDePausa", "TelaDeDerrota", "TelaNivelConcluido", "FlashDeDano", "Escurecimento", "ClaraoBranco", "TelaDeConclusaoDoJogo" })
            {
                Transform m = c.Find(menu);
                if (m != null) m.SetAsLastSibling();
            }

            L2Core.Tag(ui.gameObject, AssetCategoryType.Interface, "HUD do Nível 5 (combate, furtividade e totem)");
            if (ui.pausePanel != null) L2Core.Tag(ui.pausePanel, AssetCategoryType.Interface, "Menu de pausa (reiniciar sala/jogo)");
            if (ui.gameOverPanel != null) L2Core.Tag(ui.gameOverPanel, AssetCategoryType.Interface, "Tela de derrota (voltar ao checkpoint)");
            if (ui.journalPanel != null) L2Core.Tag(ui.journalPanel, AssetCategoryType.Interface, "Diário de habilidades");
            L2Core.Tag(placement.gameObject, AssetCategoryType.Interface, "Mensagem de posição do totem");
            return ui;
        }

        /// <summary>
        /// Tela de conclusão do jogo: clarão branco de tela cheia (abaixo) e o painel com título, mensagem de fuga,
        /// resumo e os botões "Jogar de novo desde o início", "Jogar o Nível 5 de novo" e "Menu principal".
        /// </summary>
        /// <param name="c">Canvas.</param>
        /// <returns>O componente da tela.</returns>
        private static GameCompletionScreen BuildCompletionScreen(Transform c)
        {
            GameCompletionScreen screen = c.gameObject.AddComponent<GameCompletionScreen>();
            screen.fanfare = L5Core.Clip("victory_fanfare");

            RectTransform white = UIFactory.Rect(c, "ClaraoBranco", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            screen.whiteOverlay = white.gameObject.AddComponent<Image>();
            screen.whiteOverlay.color = new Color(1f, 1f, 1f, 0f);
            screen.whiteOverlay.raycastTarget = false;

            RectTransform root = UIFactory.Rect(c, "TelaDeConclusaoDoJogo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            screen.panel = root.gameObject;
            screen.panelGroup = root.gameObject.AddComponent<CanvasGroup>();
            RectTransform box = UIFactory.Panel(root, "Caixa", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 940));
            RectTransform title = UIFactory.Rect(box, "Titulo", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -16), new Vector2(0, 110), new Vector2(0.5f, 1));
            screen.title = UIFactory.Label(title, "Texto", "VOCÊ ESCAPOU DA MASMORRA!", 56, TextAnchor.MiddleCenter, UIFactory.Accent);
            screen.title.fontStyle = FontStyle.Bold;
            RectTransform msg = UIFactory.Rect(box, "Mensagem", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -130), new Vector2(0, 200), new Vector2(0.5f, 1));
            screen.message = UIFactory.Label(msg, "Texto", "", 30, TextAnchor.UpperCenter, Color.white);
            screen.message.fontStyle = FontStyle.Italic;
            RectTransform sum = UIFactory.Rect(box, "Resumo", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -340), new Vector2(0, 300), new Vector2(0.5f, 1));
            screen.summary = UIFactory.Label(sum, "Texto", "", 26, TextAnchor.UpperCenter, UIFactory.TextColor);
            screen.playAgainButton = UIFactory.Button(box, "Jogar de novo desde o início", new Vector2(0, -250), 600f);
            screen.restartLevelButton = UIFactory.Button(box, "Jogar o Nível 5 de novo", new Vector2(-160, -345), 420f);
            screen.menuButton = UIFactory.Button(box, "Menu principal", new Vector2(270, -345), 340f);
            root.gameObject.SetActive(false);

            L2Core.Tag(root.gameObject, AssetCategoryType.Interface, "Tela de conclusão do jogo (fuga, resumo e reiniciar)");
            L2Core.Tag(white.gameObject, AssetCategoryType.Interface, "Clarão branco da saída");
            return screen;
        }

        // ================================================================== Menu principal

        /// <summary>
        /// Acrescenta o botão "Nível 5" ao menu principal (se ainda não existir), reorganiza a coluna e inclui os
        /// controles do Nível 5 na ajuda.
        /// </summary>
        /// <returns>true se a cena foi salva.</returns>
        public static bool PatchMainMenu()
        {
            if (!System.IO.File.Exists(LevelBuilder.MainMenuScenePath)) return false;
            var scene = EditorSceneManager.OpenScene(LevelBuilder.MainMenuScenePath, OpenSceneMode.Single);
            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            if (menu == null) return false;
            menu.level5Scene = "Level5";
            if (menu.level5Button == null && menu.playButton != null)
            {
                Transform col = menu.playButton.transform.parent;
                menu.level5Button = UIFactory.Button(col, "Nível 5", new Vector2(0, -78));
                Reposition(menu.playButton, new Vector2(0, 234));
                Reposition(menu.level2Button, new Vector2(0, 156));
                Reposition(menu.level3Button, new Vector2(0, 78));
                Reposition(menu.level4Button, new Vector2(0, 0));
                Reposition(menu.controlsButton, new Vector2(0, -156));
                Reposition(menu.quitButton, new Vector2(0, -234));
            }
            if (menu.controlsPanel != null)
            {
                Transform list = menu.controlsPanel.transform.Find("Caixa/Lista/Texto");
                Text help = list != null ? list.GetComponent<Text>() : null;
                if (help != null && !help.text.Contains("Nível 5"))
                {
                    help.text += "\nNível 5: todas as habilidades — F tocha (acesa revela símbolos e queima vinhas [E]) · T totem · C agachar";
                    help.fontSize = 21;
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
