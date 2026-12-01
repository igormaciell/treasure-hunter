using UnityEngine;
using UnityEngine.UI;

namespace TreasureHunter
{
    /// <summary>
    /// HUD da furtividade (Nível 4). No modo mínimo (padrão) só há um ícone pequeno de olho (a cor mostra o quanto
    /// John está visível) e a BORDA da tela: amarela quando um ogro desconfia, vermelha quando John foi visto e
    /// pulsando enquanto um ogro o persegue — com o batimento cardíaco acompanhando. Fora do modo mínimo também
    /// mostra postura, tocha, ruído, lista dos ogros, setas e o aviso de perigo.
    /// </summary>
    public class StealthHUD : MonoBehaviour
    {
        /// <summary>Instância ativa.</summary>
        public static StealthHUD Instance { get; private set; }

        [Header("Fontes")]
        public PlayerStealth stealth;
        public StealthTorch torch;

        [Header("Visibilidade")]
        public Image eyeIcon;
        public Sprite eyeClosed;
        public Sprite eyeHalf;
        public Sprite eyeOpen;
        public RectTransform visibilityFill;
        public Image visibilityFillImage;
        public Text visibilityText;
        public Text stanceText;
        public Text spotText;

        [Header("Tocha e ruído")]
        public Image torchIcon;
        public Sprite torchOn;
        public Sprite torchOff;
        public Text torchText;
        public RectTransform noiseFill;
        public Image noiseFillImage;
        public Text noiseText;

        [Header("Ogros e perigo")]
        public Text ogreList;
        public CanvasGroup alertGroup;
        public Text alertText;
        public Image vignette;
        public RectTransform[] arrows;
        public float arrowRadius = 210f;
        public AudioSource heartbeat;

        [Header("Dicas")]
        public CanvasGroup hintGroup;
        public Text hintText;

        /// <summary>Modo mínimo: só o olho e a borda colorida (lista, setas e avisos ficam escondidos).</summary>
        [Header("Modo mínimo")]
        public bool minimal = true;
        /// <summary>Pulsos por segundo da borda vermelha durante a perseguição.</summary>
        public float chasePulseRate = 1.6f;
        /// <summary>Cor da borda quando um ogro desconfia.</summary>
        public Color suspiciousColor = new Color(1f, 0.8f, 0.12f);
        /// <summary>Cor da borda quando John foi visto / está sendo perseguido.</summary>
        public Color spottedColor = new Color(0.9f, 0.05f, 0.03f);

        private float noiseLevel;
        private float hintUntil;
        private float danger;
        private float suspicionLevel;
        private float chaseLevel;
        private float lastNoiseTimeSeen = -100f;
        private Image[] arrowImages;

        /// <summary>Registra o singleton e, no modo mínimo, esconde os indicadores extras.</summary>
        private void Awake()
        {
            Instance = this;
            if (arrows != null)
            {
                arrowImages = new Image[arrows.Length];
                for (int i = 0; i < arrows.Length; i++) arrowImages[i] = arrows[i] != null ? arrows[i].GetComponent<Image>() : null;
            }
            if (minimal)
            {
                Hide(ogreList);
                Hide(alertText);
                if (alertGroup != null) alertGroup.alpha = 0f;
                if (arrows != null) foreach (RectTransform a in arrows) if (a != null) a.gameObject.SetActive(false);
                Hide(visibilityText); Hide(stanceText); Hide(spotText); Hide(torchText); Hide(noiseText);
                Hide(torchIcon); Hide(noiseFillImage); Hide(visibilityFillImage);
                if (visibilityFill != null && visibilityFill.parent != null) visibilityFill.parent.gameObject.SetActive(false);
                if (noiseFill != null && noiseFill.parent != null) noiseFill.parent.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Esconde um elemento (se existir).
        /// </summary>
        /// <param name="g">Elemento gráfico.</param>
        private static void Hide(Graphic g)
        {
            if (g != null) g.gameObject.SetActive(false);
        }

        /// <summary>Libera o singleton.</summary>
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Mostra uma dica curta.
        /// </summary>
        /// <param name="text">Texto.</param>
        public void ShowHint(string text)
        {
            if (hintText == null) return;
            hintText.text = text;
            hintUntil = Time.unscaledTime + 3.2f;
        }

        /// <summary>
        /// Atualiza todos os indicadores.
        /// </summary>
        private void Update()
        {
            if (stealth == null) stealth = PlayerStealth.Instance;
            if (stealth == null) return;
            UpdateVisibility();
            if (!minimal) UpdateTorchAndNoise();
            UpdateOgres();
            if (hintGroup != null)
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, Time.unscaledTime < hintUntil ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        }

        /// <summary>
        /// Olho, barra de visibilidade, postura e lugar atual.
        /// </summary>
        private void UpdateVisibility()
        {
            float v = Mathf.Clamp01(stealth.VisibilityFactor / 1.1f);
            string label;
            Color color;
            Sprite eye;
            if (stealth.InSafeZone) { label = "SEGURO"; color = new Color(0.45f, 0.9f, 1f); eye = eyeClosed; }
            else if (stealth.IsHidden || v < 0.08f) { label = "ESCONDIDO"; color = new Color(0.45f, 1f, 0.55f); eye = eyeClosed; }
            else if (v < 0.3f) { label = "NAS SOMBRAS"; color = new Color(0.75f, 0.95f, 0.5f); eye = eyeHalf; }
            else if (v < 0.65f) { label = "VISÍVEL"; color = new Color(1f, 0.8f, 0.3f); eye = eyeOpen; }
            else { label = "ILUMINADO"; color = new Color(1f, 0.4f, 0.25f); eye = eyeOpen; }
            if (visibilityText != null) { visibilityText.text = label; visibilityText.color = color; }
            if (eyeIcon != null) { if (eye != null) eyeIcon.sprite = eye; eyeIcon.color = color; }
            if (minimal) return;
            if (visibilityFill != null) visibilityFill.localScale = new Vector3(Mathf.Max(0.02f, v), 1f, 1f);
            if (visibilityFillImage != null) visibilityFillImage.color = color;
            if (stanceText != null)
                stanceText.text = stealth.IsCrouched ? "Agachado  <color=#9a9a9a>[C / Ctrl]</color>" : "De pé  <color=#9a9a9a>[C] agachar</color>";
            if (spotText != null) spotText.text = stealth.CurrentSpotLabel;
        }

        /// <summary>
        /// Tocha e medidor de ruído (o último ruído de John, que vai sumindo).
        /// </summary>
        private void UpdateTorchAndNoise()
        {
            bool lit = torch != null && torch.Lit;
            if (torchIcon != null)
            {
                Sprite s = lit ? torchOn : torchOff;
                if (s != null) torchIcon.sprite = s;
                torchIcon.color = lit ? new Color(1f, 0.75f, 0.35f) : new Color(0.6f, 0.6f, 0.65f);
            }
            if (torchText != null) torchText.text = lit ? "Tocha ACESA  <color=#9a9a9a>[F]</color>" : "Tocha apagada  <color=#9a9a9a>[F]</color>";

            if (NoiseSystem.LastPlayerNoiseTime > lastNoiseTimeSeen)
            {
                lastNoiseTimeSeen = NoiseSystem.LastPlayerNoiseTime;
                float n = Mathf.Clamp01(NoiseSystem.LastPlayerNoise.radius / 12f);
                if (NoiseSystem.LastPlayerNoise.type == NoiseType.Gunshot) n = 1f;
                noiseLevel = Mathf.Max(noiseLevel, n);
            }
            noiseLevel = Mathf.MoveTowards(noiseLevel, 0f, Time.deltaTime * 0.8f);
            if (noiseFill != null) noiseFill.localScale = new Vector3(Mathf.Max(0.02f, noiseLevel), 1f, 1f);
            Color nc = noiseLevel < 0.2f ? new Color(0.5f, 0.9f, 0.6f) : noiseLevel < 0.55f ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.25f);
            if (noiseFillImage != null) noiseFillImage.color = nc;
            if (noiseText != null)
                noiseText.text = noiseLevel < 0.08f ? "Ruído: silêncio" : noiseLevel < 0.2f ? "Ruído: baixo" : noiseLevel < 0.55f ? "Ruído: médio" : "Ruído: ALTO";
        }

        /// <summary>
        /// Lista dos ogros, aviso de perigo, vinheta, setas e batimento.
        /// </summary>
        private void UpdateOgres()
        {
            float target = 0f;
            float suspicion = 0f;
            bool chased = false;
            string worst = "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int arrowIndex = 0;
            Camera cam = Camera.main;
            foreach (OgreAI o in OgreAI.All)
            {
                if (o == null || o.Dormant) continue;
                OgreAI.State s = o.CurrentState;
                float d = StealthUtil.FlatDistance(o.transform.position, stealth.transform.position);
                string col = "#cfcfcf";
                float level = o.Awareness * 0.45f;
                if (s == OgreAI.State.Chasing || s == OgreAI.State.Attacking || s == OgreAI.State.Staggered) { level = 1f; col = "#ff5a45"; chased = true; }
                else if (s == OgreAI.State.Suspicious) { level = 0.55f + o.Awareness * 0.3f; col = "#ffd84a"; suspicion = Mathf.Max(suspicion, 0.55f + o.Awareness * 0.45f); }
                else if (s == OgreAI.State.Investigating) { level = 0.5f; col = "#ffa040"; suspicion = Mathf.Max(suspicion, 0.45f); }
                else if (o.Awareness > 0.05f) suspicion = Mathf.Max(suspicion, o.Awareness * 0.8f);   // está começando a notar
                level *= Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((d - 8f) / 25f));
                if (level > target)
                {
                    target = level;
                    worst = s == OgreAI.State.Chasing || s == OgreAI.State.Attacking || s == OgreAI.State.Staggered ? o.displayName + " te viu! CORRA e se esconda!"
                          : s == OgreAI.State.Suspicious ? o.displayName + " desconfiou de algo... fique imóvel."
                          : s == OgreAI.State.Investigating ? o.displayName + " está procurando. Saia de perto."
                          : "";
                }
                sb.Append("<color=").Append(col).Append('>').Append(o.displayName).Append(" — ").Append(OgreAI.StateName(s))
                  .Append("</color>  <color=#8a8a8a>").Append(Mathf.RoundToInt(d)).Append(" m</color>\n");

                if (minimal) continue;
                // Setas para ogros alertados.
                bool alerted = s != OgreAI.State.Patrolling && s != OgreAI.State.Returning;
                if (alerted && arrows != null && arrowIndex < arrows.Length && arrows[arrowIndex] != null && cam != null && d < 30f)
                {
                    Vector3 to = o.transform.position - cam.transform.position;
                    Vector3 f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                    Vector3 r = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
                    Vector2 dir2 = new Vector2(Vector3.Dot(to, r), Vector3.Dot(to, f));
                    if (dir2.sqrMagnitude > 0.01f)
                    {
                        dir2.Normalize();
                        RectTransform a = arrows[arrowIndex];
                        a.gameObject.SetActive(true);
                        a.anchoredPosition = dir2 * arrowRadius;
                        a.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir2.y, dir2.x) * Mathf.Rad2Deg - 90f);
                        if (arrowImages != null && arrowImages[arrowIndex] != null)
                        {
                            ColorUtility.TryParseHtmlString(col, out Color c);
                            arrowImages[arrowIndex].color = c;
                        }
                        arrowIndex++;
                    }
                }
            }
            if (!minimal)
            {
                if (arrows != null)
                    for (int i = arrowIndex; i < arrows.Length; i++) if (arrows[i] != null && arrows[i].gameObject.activeSelf) arrows[i].gameObject.SetActive(false);
                if (ogreList != null) ogreList.text = sb.ToString();
            }

            if (stealth.IsDead) { target = 1f; chased = true; worst = "Um golpe de ogro é fatal..."; }
            danger = Mathf.MoveTowards(danger, target, Time.deltaTime * (target > danger ? 2.5f : 0.6f));
            if (!minimal)
            {
                if (alertGroup != null) alertGroup.alpha = Mathf.MoveTowards(alertGroup.alpha, string.IsNullOrEmpty(worst) ? 0f : 1f, Time.deltaTime * 4f);
                if (alertText != null && !string.IsNullOrEmpty(worst))
                {
                    alertText.text = worst;
                    alertText.color = target >= 0.95f ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.8f, 0.35f);
                }
            }
            UpdateBorder(chased, suspicion);
            if (heartbeat != null)
            {
                heartbeat.volume = Mathf.Clamp01((danger - 0.25f) * 1.2f);
                heartbeat.pitch = 0.9f + danger * 0.45f + chaseLevel * 0.15f;
                if (heartbeat.volume > 0.01f && !heartbeat.isPlaying) heartbeat.Play();
                else if (heartbeat.volume <= 0.01f && heartbeat.isPlaying) heartbeat.Stop();
            }
        }

        /// <summary>
        /// Borda da tela: amarela quando um ogro desconfia (mais forte quanto mais ele nota John), vermelha quando
        /// John foi visto, pulsando enquanto um ogro o persegue. Some aos poucos quando o perigo passa.
        /// </summary>
        /// <param name="chased">Algum ogro está perseguindo/atacando.</param>
        /// <param name="suspicion">Nível de desconfiança (0..1).</param>
        private void UpdateBorder(bool chased, float suspicion)
        {
            float dt = Time.deltaTime;
            chaseLevel = Mathf.MoveTowards(chaseLevel, chased ? 1f : 0f, dt * (chased ? 4f : 0.8f));
            suspicionLevel = Mathf.MoveTowards(suspicionLevel, Mathf.Clamp01(suspicion), dt * (suspicion > suspicionLevel ? 2.5f : 0.7f));
            if (vignette == null) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * chasePulseRate * 2f * Mathf.PI);
            float redAlpha = chaseLevel * (0.42f + 0.43f * pulse);
            float yellowAlpha = suspicionLevel * 0.55f;
            Color c = redAlpha >= yellowAlpha ? spottedColor : suspiciousColor;
            c.a = Mathf.Clamp01(Mathf.Max(redAlpha, yellowAlpha));
            vignette.color = c;
        }
    }
}
