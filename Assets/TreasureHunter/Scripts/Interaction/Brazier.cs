using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// Braseiro antigo que o jogador acende com a tocha (E). Ao acender, liga fogo,
    /// fumaça e luz, e envia sinal (por exemplo, para revelar os símbolos da Sala 3).
    /// </summary>
    public class Brazier : Interactable
    {
        /// <summary>Partículas de fogo.</summary>
        public ParticleSystem fire;
        /// <summary>Partículas de fumaça.</summary>
        public ParticleSystem smoke;
        /// <summary>Luz do fogo.</summary>
        public Light fireLight;
        /// <summary>Receptores avisados quando o braseiro acende.</summary>
        public SignalReceiver[] targets;
        /// <summary>Começa aceso (decoração).</summary>
        public bool startLit = false;
        /// <summary>Habilidade desbloqueada ao acender (opcional).</summary>
        public string skillOnLight = "";
        /// <summary>
        /// Só acende com a tocha de John acesa (Nível 5, onde a tocha pode estar apagada). Desligado por padrão:
        /// no Nível 1 a tocha está sempre acesa.
        /// </summary>
        public bool requireLitTorch = false;

        /// <summary>Indica se o braseiro está aceso.</summary>
        public bool IsLit { get; private set; }

        private float baseIntensity = 3f;
        private float noiseSeed;

        /// <summary>
        /// Aplica o estado inicial (aceso ou apagado).
        /// </summary>
        private void Start()
        {
            noiseSeed = Random.value * 10f;
            if (fireLight != null) baseIntensity = fireLight.intensity;
            SetLitVisuals(startLit);
            IsLit = startLit;
        }

        /// <summary>
        /// Faz a luz do fogo tremeluzir.
        /// </summary>
        private void Update()
        {
            if (!IsLit || fireLight == null) return;
            float n = Mathf.PerlinNoise(Time.time * 6f, noiseSeed);
            fireLight.intensity = baseIntensity * (0.75f + n * 0.5f);
        }

        /// <summary>
        /// Só pode ser aceso uma vez.
        /// </summary>
        /// <param name="interactor">Quem está interagindo.</param>
        /// <returns>true se ainda estiver apagado.</returns>
        public override bool CanInteract(PlayerInteractor interactor)
        {
            return base.CanInteract(interactor) && !IsLit;
        }

        /// <summary>
        /// Acende o braseiro com a tocha.
        /// </summary>
        /// <param name="interactor">Quem está interagindo.</param>
        public override void Interact(PlayerInteractor interactor)
        {
            if (requireLitTorch && !PlayerTorchLit(interactor))
            {
                if (GameManager.Instance != null && GameManager.Instance.ui != null)
                    GameManager.Instance.ui.ShowLineNow("Preciso acender a tocha primeiro [F].");
                return;
            }
            IsLit = true;
            SetLitVisuals(true);
            SignalReceiver.Broadcast(targets, true, this);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAt(AudioManager.Instance.fireIgnite, transform.position);
            if (!string.IsNullOrEmpty(skillOnLight) && SkillManager.Instance != null) SkillManager.Instance.Unlock(skillOnLight);
        }

        /// <summary>
        /// Texto do prompt: avisa quando falta acender a tocha.
        /// </summary>
        /// <returns>Texto sem a tecla.</returns>
        public override string GetPrompt()
        {
            if (requireLitTorch && GameManager.Instance != null && GameManager.Instance.player != null)
            {
                StealthTorch t = GameManager.Instance.player.GetComponent<StealthTorch>();
                if (t != null && !t.Lit) return prompt + " (acenda a tocha [F])";
            }
            return prompt;
        }

        /// <summary>
        /// Diz se a tocha de quem interage está acesa. A tocha do Nível 1 (TorchTool) está sempre acesa;
        /// a do Nível 4/5 (StealthTorch) pode estar apagada.
        /// </summary>
        /// <param name="interactor">Quem interage.</param>
        /// <returns>true se há chama para acender o braseiro.</returns>
        public static bool PlayerTorchLit(PlayerInteractor interactor)
        {
            if (interactor == null) return true;
            StealthTorch st = interactor.GetComponent<StealthTorch>();
            if (st != null) return st.Lit;
            return true;
        }

        /// <summary>
        /// Liga ou desliga fogo, fumaça e luz.
        /// </summary>
        /// <param name="lit">true para aceso.</param>
        private void SetLitVisuals(bool lit)
        {
            if (fire != null) { if (lit) fire.Play(); else fire.Stop(); }
            if (smoke != null) { if (lit) smoke.Play(); else smoke.Stop(); }
            if (fireLight != null) fireLight.enabled = lit;
        }
    }
}
