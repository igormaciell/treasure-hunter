using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// Saída da sala de furtividade do Nível 5. Ao passar por ela, John ganha a habilidade da infiltração e, se não
    /// foi visto por nenhum guardião desde que entrou na sala (conta a partir do último reinício), também a de
    /// "Fantasma do Templo".
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class InfiltrationExit : MonoBehaviour
    {
        /// <summary>Trecho de furtividade (a sala).</summary>
        public StealthSector sector;
        /// <summary>Habilidade ao atravessar.</summary>
        public string skillOnExit = "infiltracao";
        /// <summary>Habilidade extra se nunca foi visto.</summary>
        public string ghostSkill = "fantasma_templo";
        /// <summary>Fala de John ao sair.</summary>
        public string line = "Passei por eles... Agora é só subir.";

        private int spottedAtStart;
        private int lastRestarts = -1;
        private bool done;

        /// <summary>
        /// Guarda quantas vezes John já tinha sido visto quando a sala começou (ou recomeçou).
        /// </summary>
        private void Update()
        {
            if (done || sector == null || !sector.Entered || sector.Restarts == lastRestarts) return;
            lastRestarts = sector.Restarts;
            spottedAtStart = PlayerStealth.Instance != null ? PlayerStealth.Instance.TimesSpotted : 0;
        }

        /// <summary>
        /// Ao sair da sala: habilidades e aviso.
        /// </summary>
        /// <param name="other">Colisor que entrou.</param>
        private void OnTriggerEnter(Collider other)
        {
            if (done || !other.CompareTag(GameTags.Player)) return;
            done = true;
            StealthUtil.UnlockSkill(skillOnExit);
            int spotted = PlayerStealth.Instance != null ? PlayerStealth.Instance.TimesSpotted - spottedAtStart : 0;
            UIManager ui = GameManager.Instance != null ? GameManager.Instance.ui : null;
            if (spotted <= 0)
            {
                StealthUtil.UnlockSkill(ghostSkill);
                if (ui != null) ui.ShowToast("Infiltração perfeita!", "Nenhum guardião viu John atravessar o templo.", 3.5f);
            }
            if (ui != null && !string.IsNullOrEmpty(line)) ui.ShowLine(line);
        }
    }
}
