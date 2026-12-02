using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TreasureHunter
{
    /// <summary>
    /// Tela de conclusão do jogo (fim do Nível 5): o clarão branco da saída se desfaz, aparece a mensagem de que
    /// John escapou da masmorra, o resumo da última fase e as opções de reiniciar a experiência desde o Nível 1,
    /// jogar o Nível 5 de novo ou voltar ao menu principal.
    /// </summary>
    public class GameCompletionScreen : MonoBehaviour
    {
        /// <summary>Instância da cena.</summary>
        public static GameCompletionScreen Instance { get; private set; }

        /// <summary>Painel da tela final.</summary>
        [Header("Partes")]
        public GameObject panel;
        /// <summary>Transparência do painel (para surgir aos poucos).</summary>
        public CanvasGroup panelGroup;
        /// <summary>Imagem branca de tela cheia (clarão da porta).</summary>
        public Image whiteOverlay;
        /// <summary>Título.</summary>
        public Text title;
        /// <summary>Mensagem de fuga (aparece letra por letra).</summary>
        public Text message;
        /// <summary>Resumo da fase.</summary>
        public Text summary;

        /// <summary>Reiniciar a experiência (Nível 1).</summary>
        [Header("Botões")]
        public Button playAgainButton;
        /// <summary>Jogar o Nível 5 de novo.</summary>
        public Button restartLevelButton;
        /// <summary>Voltar ao menu principal.</summary>
        public Button menuButton;
        /// <summary>Cena do começo da aventura.</summary>
        public string firstLevelScene = "Level1";

        /// <summary>Fanfarra da vitória.</summary>
        [Header("Som")]
        public AudioClip fanfare;
        /// <summary>Velocidade da digitação da mensagem (letras por segundo).</summary>
        public float typeSpeed = 45f;

        [TextArea] public string escapeMessage =
            "A luz branca não era outra armadilha.\nEra o céu.\n\nJohn Craft escapou da masmorra de Añang.";

        /// <summary>
        /// Registra a instância, esconde a tela e liga os botões.
        /// </summary>
        private void Awake()
        {
            Instance = this;
            if (panel != null) panel.SetActive(false);
            SetWhite(0f);
            Bind(playAgainButton, PlayAgain);
            Bind(restartLevelButton, () => { if (GameManager.Instance != null) GameManager.Instance.RestartLevel(); });
            Bind(menuButton, () => { if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu(); });
        }

        /// <summary>
        /// Limpa a instância.
        /// </summary>
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Define a opacidade do clarão branco.
        /// </summary>
        /// <param name="alpha">0 = invisível, 1 = tela branca.</param>
        public void SetWhite(float alpha)
        {
            if (whiteOverlay == null) return;
            whiteOverlay.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            whiteOverlay.raycastTarget = false;
        }

        /// <summary>
        /// Mostra a tela final com o resumo.
        /// </summary>
        /// <param name="levelSummary">Resumo do nível (GameManager.BuildSummary).</param>
        public void Show(string levelSummary)
        {
            StartCoroutine(ShowRoutine(levelSummary ?? ""));
        }

        /// <summary>
        /// Surgimento: a fanfarra toca, o painel aparece enquanto o branco se desfaz e a mensagem é digitada.
        /// </summary>
        /// <param name="levelSummary">Resumo.</param>
        /// <returns>Enumerador da corrotina.</returns>
        private IEnumerator ShowRoutine(string levelSummary)
        {
            GameManager.SetCursorLocked(false);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicMuffled(true);
                AudioManager.Instance.Play2D(fanfare, 1f);
            }
            if (panel != null) panel.SetActive(true);
            if (panel != null) panel.transform.SetAsLastSibling();
            if (summary != null) summary.text = levelSummary + "\n\nObrigado por jogar Treasure Hunter!";
            if (message != null) message.text = "";
            if (panelGroup != null) panelGroup.alpha = 0f;

            for (float t = 0f; t < 1.4f; t += Time.unscaledDeltaTime)
            {
                float k = t / 1.4f;
                if (panelGroup != null) panelGroup.alpha = k;
                SetWhite(Mathf.Lerp(1f, 0.35f, k));
                yield return null;
            }
            if (panelGroup != null) panelGroup.alpha = 1f;
            SetWhite(0.35f);

            if (message != null)
            {
                for (int i = 1; i <= escapeMessage.Length; i++)
                {
                    message.text = escapeMessage.Substring(0, i);
                    yield return new WaitForSecondsRealtime(1f / Mathf.Max(1f, typeSpeed));
                }
            }
        }

        /// <summary>
        /// Recomeça a aventura do Nível 1 (ou o nível atual, se o Nível 1 não estiver no build).
        /// </summary>
        private void PlayAgain()
        {
            Time.timeScale = 1f;
            if (GameManager.IsSceneInBuild(firstLevelScene)) SceneManager.LoadScene(firstLevelScene);
            else if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        }

        /// <summary>
        /// Liga um botão a uma ação, com o som de clique.
        /// </summary>
        /// <param name="button">Botão.</param>
        /// <param name="action">Ação.</param>
        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            button.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.Play2D(AudioManager.Instance.uiClick);
                action();
            });
        }
    }
}
