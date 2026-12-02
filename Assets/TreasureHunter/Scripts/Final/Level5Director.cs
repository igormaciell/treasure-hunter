using UnityEngine;
using UnityEngine.UI;

namespace TreasureHunter
{
    /// <summary>
    /// Início e regras gerais do Nível 5 — A Rota para a Superfície. Entrega o que John conquistou nos níveis
    /// anteriores: o revólver com a munição do nível, a faca (se ela foi coletada antes; fica salva em
    /// PlayerProgress) e o Totem de Checkpoint do Nível 3. Também troca o texto da tela de derrota conforme a causa
    /// (golpe de ogro ou vida zerada no combate).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class Level5Director : MonoBehaviour
    {
        /// <summary>Balas do revólver para o nível inteiro (tambor + reserva).</summary>
        [Header("Arsenal")]
        public int startingShots = 24;
        /// <summary>Começa com a faca se ela já foi coletada em outra partida (Nível 2).</summary>
        public bool giveSavedKnife = true;
        /// <summary>Entrega o totem do Nível 3 (o Nível 5 sempre precisa dele na última sala).</summary>
        public bool grantTotem = true;

        /// <summary>Fala de abertura.</summary>
        [Header("Textos")]
        public string openingLine = "Sinto uma brisa vindo de cima... A saída está perto. Só preciso usar tudo o que aprendi.";
        /// <summary>Título da tela de derrota (texto do componente).</summary>
        public Text defeatTitle;
        /// <summary>Texto da derrota no combate e nas armadilhas.</summary>
        [TextArea] public string defaultDefeatText = "John caiu!\n<size=28>Volte ao começo da sala e tente outra estratégia.</size>";
        /// <summary>Texto da derrota pelo golpe de um ogro.</summary>
        [TextArea] public string ogreDefeatText = "O guardião te esmagou!\n<size=28>Um golpe basta. Observe as patrulhas e use as sombras.</size>";

        private bool defeatShown;

        /// <summary>
        /// Entrega revólver, faca e totem e mostra a fala de abertura. Roda antes da interface (ordem −50) para a barra
        /// de itens já nascer com as armas certas.
        /// </summary>
        private void Start()
        {
            GameManager gm = GameManager.Instance;
            PlayerCombat combat = PlayerCombat.Instance;
            if (combat != null)
            {
                combat.startingShots = startingShots;
                combat.GiveRevolver(startingShots);
                if (giveSavedKnife && PlayerProgress.HasKnife) combat.GiveKnife();
                combat.Equip(WeaponSlot.Revolver);
            }
            if (grantTotem && gm != null && gm.player != null)
            {
                TotemAbility totem = gm.player.GetComponent<TotemAbility>();
                if (totem != null && !totem.Unlocked) totem.Unlock(true);
            }
            if (gm != null && gm.ui != null && !string.IsNullOrEmpty(openingLine)) gm.ui.ShowLine(openingLine, 5f);
        }

        /// <summary>
        /// Quando a tela de derrota abre, escolhe o texto pela causa da morte.
        /// </summary>
        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;
            bool over = gm.State == GameState.GameOver;
            if (over && !defeatShown)
            {
                defeatShown = true;
                bool ogre = PlayerStealth.Instance != null && PlayerStealth.Instance.IsDead;
                if (defeatTitle != null) defeatTitle.text = ogre ? ogreDefeatText : defaultDefeatText;
            }
            else if (!over) defeatShown = false;
        }
    }
}
