using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// "John_Craft_Final": o John que reúne as quatro habilidades da aventura, montado a partir do John furtivo do
    /// Nível 4 (revólver, faca, pedras, agachar, tocha que acende/apaga — sem alterá-lo) e acrescido do parkour e do
    /// Totem de Checkpoint do Nível 3 (os mesmos componentes: ParkourController e TotemAbility). A tocha ganha o raio
    /// de revelação dos enigmas de luz do Nível 1. O controller junta locomoção, braços armados, agachar/rastejar e
    /// golpeado (Níveis 2 e 4) com aterrissagem, escalada, colocar o totem e interagir.
    /// </summary>
    public static class L5Characters
    {
        /// <summary>Prefab do jogador do Nível 5.</summary>
        public static GameObject PlayerPrefab;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float[] T(params float[] v) => v;
        private const float Hip = L2Anim.HipHeight;

        /// <summary>
        /// Cria o jogador do Nível 5.
        /// </summary>
        /// <returns>true se o John do Nível 4 foi encontrado.</returns>
        public static bool BuildAll()
        {
            GameObject source = L5Core.Find("John_Craft_Furtivo");
            if (source == null) return false;
            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "John_Craft_Final";
            Transform model = root.transform.Find("Model");
            Animator animator = model.GetComponent<Animator>();

            // Tocha: a mesma do Nível 4, agora também revela símbolos escondidos quando acesa (enigmas do Nível 1).
            StealthTorch torch = root.GetComponent<StealthTorch>();
            if (torch != null)
            {
                torch.revealRadius = 4.5f;
                torch.startLit = false;
            }

            PlayerCombat combat = root.GetComponent<PlayerCombat>();
            if (combat != null) combat.startingShots = 24;

            // Parkour do Nível 3 (escalar bordas, pousos, queda no vazio) e o totem.
            PlayerController pc = root.GetComponent<PlayerController>();
            pc.airControl = 0.6f;
            ParkourController parkour = root.AddComponent<ParkourController>();
            parkour.animator = animator;
            parkour.model = model;
            parkour.landingEffects = L5Core.FindAll("FX3_Poeira_de_Pouso");
            parkour.hardLandingEffects = L5Core.FindAll("FX3_Poeira_de_Pouso", "FX3_Fumaca_de_Queda", "FX3_Pedrinhas");
            TotemAbility totem = root.AddComponent<TotemAbility>();
            totem.totemPrefab = L5Core.Find("Totem_de_Checkpoint");
            totem.ghostPrefab = L5Core.Find("Totem_Fantasma");
            totem.unlocked = false;
            totem.loadSavedProgress = true;

            animator.runtimeAnimatorController = BuildController(model);
            PlayerHealth health = root.GetComponent<PlayerHealth>();
            if (health != null) health.blinkRenderers = model.GetComponentsInChildren<MeshRenderer>(true);
            L2Core.SetLayerRecursive(root, 2);
            PlayerPrefab = L2Core.Save(root, AssetCategoryType.Personagem, "John Craft (final: tocha, combate, furtividade e parkour)");
            return true;
        }

        // ================================================================== Animator

        /// <summary>
        /// Controller final: o do Nível 4 (locomoção, braços armados, agachar, rastejar, golpeado) com os estados do
        /// parkour e da interação, disparados por gatilhos a partir de qualquer estado.
        /// </summary>
        /// <param name="model">Raiz do Animator.</param>
        /// <returns>O controller.</returns>
        private static AnimatorController BuildController(Transform model)
        {
            AnimatorController ctrl = L4Characters.BuildController(model, "John_Craft_Final");
            AnimationClip land = L2Anim.Make("John5_Aterrissando", 0.3f, false, (c, l) => Land(c, l, 0.2f, 45f));
            AnimationClip hardLand = L2Anim.Make("John5_Aterrissagem_Forte", 0.6f, false, (c, l) => Land(c, l, 0.42f, 85f));
            AnimationClip climb = L2Anim.Make("John5_Escalando", 0.5f, false, Climb);
            AnimationClip place = L2Anim.Make("John5_Colocando_Totem", 0.7f, false, PlaceTotem);
            AnimationClip interact = L2Anim.Make("John5_Interagindo", 0.55f, false, Interact);
            foreach (string trig in new[] { "Land", "HardLand", "Mantle", "Place", "Interact" })
                ctrl.AddParameter(trig, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState loco = null;
            foreach (ChildAnimatorState cs in sm.states)
                if (cs.state.name == "Locomocao") loco = cs.state;

            AnimatorState landS = sm.AddState("Aterrissando"); landS.motion = land;
            AnimatorState hardS = sm.AddState("Aterrissagem_Forte"); hardS.motion = hardLand;
            AnimatorState climbS = sm.AddState("Escalando"); climbS.motion = climb;
            AnimatorState placeS = sm.AddState("Colocando_Totem"); placeS.motion = place;
            AnimatorState interactS = sm.AddState("Interagindo"); interactS.motion = interact;
            Any(sm, climbS, "Mantle", 0.05f);
            Any(sm, hardS, "HardLand", 0.04f);
            Any(sm, landS, "Land", 0.04f);
            Any(sm, placeS, "Place", 0.08f);
            Any(sm, interactS, "Interact", 0.08f);
            if (loco != null)
                foreach (AnimatorState s in new[] { landS, hardS, climbS, placeS, interactS })
                    L2Anim.AfterClip(s.AddTransition(loco), 0.1f, 0.9f);
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>
        /// Transição de qualquer estado para um estado, disparada por um gatilho.
        /// </summary>
        /// <param name="sm">Máquina de estados.</param>
        /// <param name="state">Destino.</param>
        /// <param name="trigger">Gatilho.</param>
        /// <param name="duration">Duração da mistura.</param>
        private static void Any(AnimatorStateMachine sm, AnimatorState state, string trigger, float duration)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(state);
            t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            t.canTransitionToSelf = false;
            L2Anim.Instant(t, duration);
        }

        // ================================================================== Clipes

        /// <summary>Aterrissagem: o quadril afunda, os joelhos dobram e os braços equilibram.</summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        /// <param name="dip">Quanto o quadril desce.</param>
        /// <param name="knee">Dobra das pernas (graus).</param>
        private static void Land(AnimationClip c, float l, float dip, float knee)
        {
            float[] t = T(0f, l * 0.25f, l * 0.6f, l);
            L2Anim.HipKeys(c, t, T(Hip - dip * 0.3f, Hip - dip, Hip - dip * 0.8f, Hip));
            L2Anim.Keys(c, L2Anim.Body, t, T(10f, knee * 0.4f, knee * 0.3f, 2f));
            L2Anim.Keys(c, L2Anim.Head, t, T(0f, -knee * 0.25f, -knee * 0.2f, 0f));
            L2Anim.Keys(c, L2Anim.LegL, t, T(-15f, -knee, -knee * 0.8f, 0f), null, T(-4f, -8f, -8f, -2f));
            L2Anim.Keys(c, L2Anim.LegR, t, T(-15f, -knee * 0.9f, -knee * 0.7f, 0f), null, T(4f, 8f, 8f, 2f));
            L2Anim.Keys(c, L2Anim.ArmL, t, T(-60f, -35f, -25f, -4f), null, T(-30f, -20f, -10f, -4f));
            L2Anim.Keys(c, L2Anim.ArmR, t, T(-60f, -35f + dip * 60f, -25f, -4f), null, T(30f, 20f, 10f, 4f));
        }

        /// <summary>Escalada da borda: braços no alto, puxada e a perna sobe por cima.</summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void Climb(AnimationClip c, float l)
        {
            float[] t = T(0f, 0.14f, 0.3f, 0.42f, l);
            L2Anim.HipKeys(c, t, T(Hip, Hip, Hip, Hip - 0.1f, Hip));
            L2Anim.Keys(c, L2Anim.Body, t, T(0f, -5f, 25f, 35f, 5f));
            L2Anim.Keys(c, L2Anim.Head, t, T(-20f, -25f, -10f, 0f, 0f));
            L2Anim.Keys(c, L2Anim.ArmL, t, T(-170f, -175f, -110f, -40f, -5f), null, T(-10f, -10f, -15f, -20f, -4f));
            L2Anim.Keys(c, L2Anim.ArmR, t, T(-170f, -175f, -110f, -40f, -5f), null, T(10f, 10f, 15f, 20f, 4f));
            L2Anim.Keys(c, L2Anim.LegL, t, T(10f, 15f, -90f, -60f, 0f));
            L2Anim.Keys(c, L2Anim.LegR, t, T(5f, 20f, 10f, -30f, 0f));
        }

        /// <summary>Colocar o totem: ajoelha e apoia o totem no chão com a mão esquerda (a direita segura a arma).</summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void PlaceTotem(AnimationClip c, float l)
        {
            float[] t = T(0f, 0.2f, 0.45f, l);
            L2Anim.HipKeys(c, t, T(Hip, Hip - 0.35f, Hip - 0.35f, Hip));
            L2Anim.Keys(c, L2Anim.Body, t, T(0f, 25f, 20f, 0f));
            L2Anim.Keys(c, L2Anim.Head, t, T(0f, 20f, 15f, 0f));
            L2Anim.Keys(c, L2Anim.LegL, t, T(0f, -85f, -85f, 0f));
            L2Anim.Keys(c, L2Anim.LegR, t, T(0f, 40f, 40f, 0f));
            L2Anim.Keys(c, L2Anim.ArmL, t, T(-5f, -70f, -50f, -5f), null, T(-4f, -10f, -10f, -4f));
            L2Anim.Keys(c, L2Anim.ArmR, t, T(-5f, -20f, -20f, -5f), null, T(4f, 15f, 15f, 4f));
        }

        /// <summary>Interagir (alavanca, braseiro, vinhas, botões, porta): o corpo inclina e o braço esquerdo alcança à frente.</summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void Interact(AnimationClip c, float l)
        {
            float[] t = T(0f, 0.15f, 0.3f, l);
            L2Anim.HipKeys(c, t, T(Hip, Hip - 0.08f, Hip - 0.06f, Hip));
            L2Anim.Keys(c, L2Anim.Body, t, T(0f, 14f, 10f, 0f));
            L2Anim.Keys(c, L2Anim.Head, t, T(0f, 8f, 6f, 0f));
            L2Anim.Keys(c, L2Anim.ArmL, t, T(-5f, -85f, -95f, -5f), null, T(-4f, -6f, -10f, -4f));
            L2Anim.Keys(c, L2Anim.ArmR, t, T(-5f, -30f, -20f, -5f), null, T(4f, 10f, 8f, 4f));
            L2Anim.Keys(c, L2Anim.LegL, t, T(0f, -18f, -15f, 0f));
            L2Anim.Keys(c, L2Anim.LegR, t, T(0f, 10f, 8f, 0f));
        }
    }
}
