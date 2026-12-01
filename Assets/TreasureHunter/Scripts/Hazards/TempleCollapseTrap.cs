using System.Collections;
using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// Armadilha da introdução: o templo treme, a porta se fecha, sobe poeira
    /// e o piso desaba (cada bloco recebe AddForce e AddTorque), derrubando John
    /// no complexo subterrâneo.
    /// </summary>
    public class TempleCollapseTrap : MonoBehaviour
    {
        /// <summary>Blocos do piso que desabam.</summary>
        public Rigidbody[] floorTiles;
        /// <summary>Porta do templo que se fecha ao disparar.</summary>
        public StoneDoor entranceDoor;
        /// <summary>Poeira/fumaça do desabamento.</summary>
        public ParticleSystem[] dustEffects;
        /// <summary>Ponto acima do poço usado como checkpoint depois da armadilha (renascer = cair de novo no poço).</summary>
        public Transform respawnAbovePit;
        /// <summary>Tempo de tremor antes do piso cair.</summary>
        public float delayBeforeCollapse = 2.2f;
        /// <summary>Força para baixo aplicada aos blocos.</summary>
        public float downForce = 4f;
        /// <summary>Torque aleatório aplicado aos blocos.</summary>
        public float torque = 6f;

        private bool triggered;

        /// <summary>
        /// Dispara a armadilha (apenas uma vez).
        /// </summary>
        public void Trigger()
        {
            if (triggered) return;
            triggered = true;
            // A partir daqui, renascer leva o jogador para cima do poço (e não para fora do templo fechado).
            if (respawnAbovePit != null && GameManager.Instance != null)
                GameManager.Instance.SetCheckpoint(respawnAbovePit.position, respawnAbovePit.rotation, 0);
            StartCoroutine(CollapseRoutine());
        }

        /// <summary>
        /// Sequência temporizada da armadilha: tremor, porta, poeira e queda do piso.
        /// </summary>
        /// <returns>Enumerador da corrotina.</returns>
        private IEnumerator CollapseRoutine()
        {
            UIManager ui = GameManager.Instance != null ? GameManager.Instance.ui : null;
            AudioManager am = AudioManager.Instance;
            ComputePit();

            // 1) Tremor, estrondo e porta fechando. O jogador perde o controle durante a cena.
            if (GameManager.Instance != null) GameManager.Instance.SetCutscene(true);
            if (am != null) am.Play2D(am.rumble);
            if (ThirdPersonCamera.Instance != null) ThirdPersonCamera.Instance.Shake(delayBeforeCollapse + 0.8f, 0.12f);
            if (entranceDoor != null) entranceDoor.SetOpen(false);
            if (ui != null) ui.ShowLine("O chão está tremendo... a porta está se fechando!");
            foreach (ParticleSystem p in dustEffects)
            {
                if (p != null) p.Play();
            }

            yield return new WaitForSeconds(delayBeforeCollapse);

            // 2) O piso desaba: cada bloco vira corpo dinâmico com força e torque aleatórios.
            foreach (Rigidbody tile in floorTiles)
            {
                if (tile == null) continue;
                tile.isKinematic = false;
                tile.AddForce(Vector3.down * downForce * Random.Range(0.6f, 1.4f), ForceMode.VelocityChange);
                tile.AddTorque(Random.insideUnitSphere * torque, ForceMode.VelocityChange);
                Destroy(tile.gameObject, 6f);
            }
            if (am != null) am.Play2D(am.rockExplosion, 0.8f);

            // 3) Garante a queda: se John não estiver caindo dentro do poço (ficou na soleira da porta, num canto,
            //    em cima de algo ou do lado de fora), ele é levado para cima do buraco e cai. O controle só volta
            //    quando ele já está bem abaixo do piso — assim não dá para se agarrar de volta à beirada.
            float timer = 0f;
            float nextCheck = 0.35f;
            while (timer < 3f)
            {
                timer += Time.deltaTime;
                Transform player = PlayerTransform();
                if (player == null) break;
                bool falling = InsidePit(player.position);
                if (falling && player.position.y < pitTop - 2.5f) break;
                if (!falling && timer >= nextCheck)
                {
                    DropIntoPit(player);
                    nextCheck = timer + 0.6f;
                }
                yield return null;
            }
            if (GameManager.Instance != null) GameManager.Instance.SetCutscene(false);
        }

        // Área do poço (calculada a partir dos blocos do piso).
        private Bounds pitBounds;
        private float pitTop;
        private bool pitReady;

        /// <summary>
        /// Calcula a área do poço (blocos do piso que desabam).
        /// </summary>
        private void ComputePit()
        {
            pitReady = false;
            foreach (Rigidbody tile in floorTiles)
            {
                if (tile == null) continue;
                Collider col = tile.GetComponentInChildren<Collider>();
                Bounds b = col != null ? col.bounds : new Bounds(tile.position, Vector3.one);
                if (!pitReady) { pitBounds = b; pitReady = true; }
                else pitBounds.Encapsulate(b);
            }
            pitTop = pitReady ? pitBounds.max.y : transform.position.y;
        }

        /// <summary>
        /// true se o ponto está sobre o buraco do piso (no plano) e abaixo do nível do piso.
        /// </summary>
        /// <param name="p">Posição de John (pés).</param>
        /// <returns>true se ele está caindo dentro do poço.</returns>
        private bool InsidePit(Vector3 p)
        {
            if (!pitReady) return true;
            return p.x > pitBounds.min.x + 0.1f && p.x < pitBounds.max.x - 0.1f
                && p.z > pitBounds.min.z + 0.1f && p.z < pitBounds.max.z - 0.1f
                && p.y < pitTop - 0.4f;
        }

        /// <summary>
        /// Leva John para cima do buraco (ponto de renascer ou centro do poço) e o empurra para baixo.
        /// </summary>
        /// <param name="player">Transform do jogador.</param>
        private void DropIntoPit(Transform player)
        {
            Vector3 target = respawnAbovePit != null ? respawnAbovePit.position
                : new Vector3(pitBounds.center.x, pitTop + 0.5f, pitBounds.center.z);
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = target;
                rb.linearVelocity = Vector3.down * 3f;
            }
            player.position = target;
        }

        /// <summary>
        /// Transform do jogador (via GameManager).
        /// </summary>
        /// <returns>O transform ou nulo.</returns>
        private static Transform PlayerTransform()
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.player != null ? gm.player.transform : null;
        }
    }
}
