using UnityEngine;

namespace TreasureHunter
{
    /// <summary>
    /// Gatilho que troca a atmosfera (luz ambiente, neblina, sol e som ambiente — AtmosphereController) e,
    /// opcionalmente, a música quando John entra numa área. O Nível 5 usa um por sala para a progressão visual e
    /// sonora: caverna escura → transição → templo → superfície iluminada.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AtmosphereZone : MonoBehaviour
    {
        /// <summary>Índice do perfil em AtmosphereController.profiles.</summary>
        public int profileIndex;
        /// <summary>Música da área (nulo = mantém a atual).</summary>
        public AudioClip music;

        /// <summary>
        /// Garante que o colisor seja um gatilho.
        /// </summary>
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        /// <summary>
        /// Quando o jogador entra, aplica o perfil e troca a música.
        /// </summary>
        /// <param name="other">Colisor que entrou.</param>
        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(GameTags.Player)) return;
            if (AtmosphereController.Instance != null) AtmosphereController.Instance.Apply(profileIndex);
            if (music != null && AudioManager.Instance != null) AudioManager.Instance.SetMusic(music);
        }
    }
}
