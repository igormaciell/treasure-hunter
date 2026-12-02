using System.Collections;
using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// A porta tomada por luz branca no topo da masmorra — a saída definitiva. Ao interagir (E), John atravessa a
    /// luz: as luzes da porta crescem, partículas explodem, um som de conclusão toca, a tela fica branca e aparece a
    /// tela de conclusão do jogo (GameCompletionScreen) com o resumo e o botão de reiniciar.
    /// </summary>
    public class ExitLightDoor : Interactable
    {
        /// <summary>Luzes da porta (crescem na travessia).</summary>
        [Header("Luz")]
        public Light[] lights;
        /// <summary>Quanto a intensidade das luzes multiplica no fim da travessia.</summary>
        public float lightBoost = 5f;
        /// <summary>Efeitos que surgem ao atravessar (vetor de prefabs).</summary>
        public GameObject[] burstEffects;
        /// <summary>Ponto de onde os efeitos saem (centro da porta).</summary>
        public Transform burstPoint;

        /// <summary>Som contínuo da luz (fonte na própria porta).</summary>
        [Header("Som")]
        public AudioSource hum;
        /// <summary>Som ao atravessar.</summary>
        public AudioClip crossClip;

        /// <summary>Duração do clarão até a tela de conclusão.</summary>
        [Header("Transição")]
        public float transitionTime = 2.6f;
        /// <summary>Tela de conclusão do jogo.</summary>
        public GameCompletionScreen screen;
        /// <summary>Habilidade desbloqueada ao escapar.</summary>
        public string skillOnExit = "sobrevivente";

        private bool used;

        /// <summary>
        /// Só pode ser usada uma vez.
        /// </summary>
        /// <param name="interactor">Quem interage.</param>
        /// <returns>true se ainda não foi usada.</returns>
        public override bool CanInteract(PlayerInteractor interactor)
        {
            return base.CanInteract(interactor) && !used;
        }

        /// <summary>
        /// Começa a travessia da luz.
        /// </summary>
        /// <param name="interactor">Quem interage.</param>
        public override void Interact(PlayerInteractor interactor)
        {
            if (used) return;
            used = true;
            StartCoroutine(Cross());
        }

        /// <summary>
        /// Travessia: trava o controle, toca o som, solta as partículas, aumenta a luz e embranquece a tela;
        /// depois conclui o jogo e mostra a tela final.
        /// </summary>
        /// <returns>Enumerador da corrotina.</returns>
        private IEnumerator Cross()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.SetCutscene(true);
                if (gm.ui != null) gm.ui.HidePrompt();
            }
            if (!string.IsNullOrEmpty(skillOnExit) && SkillManager.Instance != null) SkillManager.Instance.Unlock(skillOnExit);
            if (AudioManager.Instance != null) AudioManager.Instance.Play2D(crossClip, 1f);
            Vector3 p = burstPoint != null ? burstPoint.position : transform.position + Vector3.up * 1.5f;
            if (burstEffects != null)
                foreach (GameObject fx in burstEffects)
                    if (fx != null) Instantiate(fx, p, transform.rotation);
            if (ThirdPersonCamera.Instance != null) ThirdPersonCamera.Instance.Shake(0.6f, 0.08f);

            float[] baseIntensity = new float[lights != null ? lights.Length : 0];
            for (int i = 0; i < baseIntensity.Length; i++) baseIntensity[i] = lights[i] != null ? lights[i].intensity : 0f;
            for (float t = 0f; t < transitionTime; t += Time.deltaTime)
            {
                float k = t / transitionTime;
                for (int i = 0; i < baseIntensity.Length; i++)
                    if (lights[i] != null) lights[i].intensity = baseIntensity[i] * Mathf.Lerp(1f, lightBoost, k);
                if (hum != null) hum.volume = Mathf.Lerp(hum.volume, 1f, Time.deltaTime * 2f);
                if (screen != null) screen.SetWhite(k * k);
                yield return null;
            }
            if (screen != null) screen.SetWhite(1f);
            if (hum != null) hum.Stop();

            PlayerProgress.MarkGameFinished();
            string summary = gm != null ? gm.CompleteGame() : "";
            if (screen != null) screen.Show(summary);
            else if (gm != null) gm.CompleteLevel();
        }
    }
}
