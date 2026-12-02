using UnityEditor;
using UnityEngine;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// Busca de assets do Nível 5: o nível final reaproveita prefabs, efeitos e sons de TODOS os níveis anteriores
    /// (é a integração das habilidades). Procura primeiro nos prefabs criados nesta geração (Generated_Nivel5) e
    /// depois nas pastas dos Níveis 4, 3, 2 e 1.
    /// </summary>
    public static class L5Core
    {
        /// <summary>Pastas de prefabs, da mais nova para a mais antiga.</summary>
        private static readonly string[] PrefabFolders =
        {
            BuilderCore.Root + "/Generated_Nivel4/Prefabs",
            BuilderCore.Root + "/Generated_Nivel3/Prefabs",
            BuilderCore.Root + "/Generated_Nivel2/Prefabs",
            BuilderCore.PrefabsPath
        };

        /// <summary>Pastas de sons, da mais nova para a mais antiga.</summary>
        private static readonly string[] AudioFolders =
        {
            BuilderCore.AudioPath + "/Nivel5", BuilderCore.AudioPath + "/Nivel4", BuilderCore.AudioPath + "/Nivel3",
            BuilderCore.AudioPath + "/Nivel2", BuilderCore.AudioPath
        };

        /// <summary>
        /// Encontra um prefab pelo nome: Nível 5 (esta geração), depois 4, 3, 2 e 1.
        /// </summary>
        /// <param name="id">Nome do prefab.</param>
        /// <returns>O prefab ou nulo.</returns>
        public static GameObject Find(string id)
        {
            if (L2Core.Prefabs.TryGetValue(id, out GameObject p) && p != null) return p;
            foreach (string folder in PrefabFolders)
            {
                GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + id + ".prefab");
                if (g != null) return g;
            }
            return null;
        }

        /// <summary>
        /// Vetor de prefabs (nomes não encontrados são ignorados).
        /// </summary>
        /// <param name="ids">Nomes.</param>
        /// <returns>Os prefabs encontrados.</returns>
        public static GameObject[] FindAll(params string[] ids)
        {
            System.Collections.Generic.List<GameObject> list = new System.Collections.Generic.List<GameObject>();
            foreach (string id in ids)
            {
                GameObject g = Find(id);
                if (g != null) list.Add(g);
            }
            return list.ToArray();
        }

        /// <summary>
        /// Encontra um som pelo nome (Audio/Nivel5, depois 4, 3, 2 e os do Nível 1).
        /// </summary>
        /// <param name="name">Nome do .wav sem extensão.</param>
        /// <returns>O clipe ou nulo.</returns>
        public static AudioClip Clip(string name)
        {
            foreach (string folder in AudioFolders)
            {
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "/" + name + ".wav");
                if (c != null) return c;
            }
            return null;
        }

        /// <summary>
        /// Vetor de sons (nomes não encontrados são ignorados).
        /// </summary>
        /// <param name="names">Nomes.</param>
        /// <returns>Os clipes.</returns>
        public static AudioClip[] Clips(params string[] names)
        {
            System.Collections.Generic.List<AudioClip> list = new System.Collections.Generic.List<AudioClip>();
            foreach (string n in names)
            {
                AudioClip c = Clip(n);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        /// <summary>
        /// Coloca uma instância de um efeito (de qualquer nível) como filha de um objeto.
        /// </summary>
        /// <param name="parent">Pai.</param>
        /// <param name="fx">Nome do prefab de partículas.</param>
        /// <param name="localPos">Posição local.</param>
        /// <returns>O ParticleSystem (ou nulo).</returns>
        public static ParticleSystem AddFx(GameObject parent, string fx, Vector3 localPos)
        {
            GameObject prefab = Find(fx);
            if (prefab == null) return null;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(parent.transform, false);
            inst.transform.localPosition = localPos;
            return inst.GetComponent<ParticleSystem>();
        }
    }
}
