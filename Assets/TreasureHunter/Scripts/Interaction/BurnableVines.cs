using System.Collections;
using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// Cortina de vinhas que BLOQUEIA uma passagem e só some queimada pela tocha acesa (E perto dela).
    /// Implementa a mecânica do GDD "a tocha queima vinhas que bloqueiam caminhos": ao queimar, solta fogo,
    /// fumaça e cinzas em pontos sorteados (vetor de prefabs + posições aleatórias), escurece, encolhe, libera o
    /// colisor e avisa os mecanismos ligados (SignalReceiver).
    /// </summary>
    public class BurnableVines : Interactable
    {
        /// <summary>Colisores que bloqueiam a passagem enquanto as vinhas existem.</summary>
        [Header("Partes")]
        public Collider[] blockers;
        /// <summary>Visual das vinhas (encolhe enquanto queima).</summary>
        public Transform visual;
        /// <summary>Renderizadores que escurecem (carbonizam) durante a queima.</summary>
        public Renderer[] renderers;

        /// <summary>Efeitos possíveis (fogo, fumaça, cinzas): cada ponto sorteia um deles.</summary>
        [Header("Queima")]
        public GameObject[] burnEffects;
        /// <summary>Quantos pontos de fogo surgem na cortina.</summary>
        public int effectCount = 5;
        /// <summary>Caixa local (largura, altura, espessura) onde os pontos de fogo são sorteados.</summary>
        public Vector3 effectArea = new Vector3(3f, 3f, 0.3f);
        /// <summary>Som da queima.</summary>
        public AudioClip burnClip;
        /// <summary>Duração da queima, em segundos.</summary>
        public float burnTime = 1.8f;

        /// <summary>Mecanismos avisados quando a passagem fica livre (opcional).</summary>
        [Header("Ao queimar")]
        public SignalReceiver[] targets;
        /// <summary>Habilidade desbloqueada (opcional).</summary>
        public string skillOnBurn = "";
        /// <summary>Fala de John (opcional).</summary>
        public string lineOnBurn = "";

        /// <summary>As vinhas já foram queimadas.</summary>
        public bool Burned { get; private set; }

        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private bool burning;
        private MaterialPropertyBlock block;

        /// <summary>
        /// Só aceita interação enquanto as vinhas estiverem inteiras.
        /// </summary>
        /// <param name="interactor">Quem interage.</param>
        /// <returns>true se ainda dá para queimar.</returns>
        public override bool CanInteract(PlayerInteractor interactor)
        {
            return base.CanInteract(interactor) && !Burned && !burning;
        }

        /// <summary>
        /// Texto do prompt (avisa quando a tocha está apagada).
        /// </summary>
        /// <returns>Texto sem a tecla.</returns>
        public override string GetPrompt()
        {
            if (GameManager.Instance != null && GameManager.Instance.player != null)
            {
                StealthTorch t = GameManager.Instance.player.GetComponent<StealthTorch>();
                if (t != null && !t.Lit) return prompt + " (acenda a tocha [F])";
            }
            return prompt;
        }

        /// <summary>
        /// Queima as vinhas se a tocha de John estiver acesa; senão, avisa.
        /// </summary>
        /// <param name="interactor">Quem interage.</param>
        public override void Interact(PlayerInteractor interactor)
        {
            if (!Brazier.PlayerTorchLit(interactor))
            {
                if (GameManager.Instance != null && GameManager.Instance.ui != null)
                    GameManager.Instance.ui.ShowLineNow("As vinhas não cedem com as mãos... só o fogo da tocha [F] resolve.");
                return;
            }
            StartCoroutine(Burn());
        }

        /// <summary>
        /// Queima: efeitos e som, as vinhas escurecem e encolhem para cima, o colisor some no meio da queima e,
        /// no fim, o visual é desligado e os mecanismos são avisados.
        /// </summary>
        /// <returns>Enumerador da corrotina.</returns>
        private IEnumerator Burn()
        {
            burning = true;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayAt(burnClip != null ? burnClip : AudioManager.Instance.fireIgnite, transform.position + Vector3.up, 1f);
            SpawnEffects();
            if (block == null) block = new MaterialPropertyBlock();
            Vector3 baseScale = visual != null ? visual.localScale : Vector3.one;
            bool opened = false;
            for (float t = 0f; t < burnTime; t += Time.deltaTime)
            {
                float k = t / burnTime;
                Tint(Color.Lerp(Color.white, new Color(0.08f, 0.05f, 0.03f), Mathf.Clamp01(k * 1.6f)));
                if (visual != null) visual.localScale = new Vector3(baseScale.x, baseScale.y * Mathf.Lerp(1f, 0.05f, k * k), baseScale.z);
                if (!opened && k > 0.4f)
                {
                    opened = true;
                    SetBlocking(false);
                }
                yield return null;
            }
            SetBlocking(false);
            if (visual != null) visual.gameObject.SetActive(false);
            Burned = true;
            burning = false;
            SignalReceiver.Broadcast(targets, true, this);
            if (!string.IsNullOrEmpty(skillOnBurn) && SkillManager.Instance != null) SkillManager.Instance.Unlock(skillOnBurn);
            if (!string.IsNullOrEmpty(lineOnBurn) && GameManager.Instance != null && GameManager.Instance.ui != null)
                GameManager.Instance.ui.ShowLine(lineOnBurn);
        }

        /// <summary>
        /// Spawn de efeitos por função: sorteia um prefab do vetor e uma posição dentro da área da cortina,
        /// várias vezes.
        /// </summary>
        private void SpawnEffects()
        {
            if (burnEffects == null || burnEffects.Length == 0) return;
            for (int i = 0; i < effectCount; i++)
            {
                GameObject fx = burnEffects[Random.Range(0, burnEffects.Length)];
                if (fx == null) continue;
                Vector3 local = new Vector3(Random.Range(-0.5f, 0.5f) * effectArea.x, Random.Range(0.1f, 0.9f) * effectArea.y, Random.Range(-0.5f, 0.5f) * effectArea.z);
                Instantiate(fx, transform.TransformPoint(local), Quaternion.identity);
            }
        }

        /// <summary>
        /// Liga ou desliga os colisores que bloqueiam a passagem.
        /// </summary>
        /// <param name="on">true para bloquear.</param>
        private void SetBlocking(bool on)
        {
            if (blockers == null) return;
            foreach (Collider c in blockers) if (c != null) c.enabled = on;
        }

        /// <summary>
        /// Aplica uma cor (multiplicada) aos renderizadores sem criar materiais novos (MaterialPropertyBlock).
        /// </summary>
        /// <param name="c">Cor.</param>
        private void Tint(Color c)
        {
            if (renderers == null) return;
            block.SetColor(ColorId, c);
            foreach (Renderer r in renderers) if (r != null) r.SetPropertyBlock(block);
        }
    }
}
