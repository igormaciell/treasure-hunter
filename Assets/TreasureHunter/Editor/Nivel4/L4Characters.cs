using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// "John_Craft_Furtivo": parte do John armado do Nível 2 (revólver, pedras, mira — sem alterá-lo), troca a
    /// lanterna do cinto pela tocha do Nível 1 na mão esquerda (agora pode ser apagada), acrescenta a
    /// furtividade (agachar, ruído, visibilidade, morte com um golpe) e um controller com as animações de
    /// agachado (ajoelhado, parado e andando), rastejando (deitado nos túneis baixos) e de queda ao ser golpeado.
    /// </summary>
    public static class L4Characters
    {
        /// <summary>Prefab do jogador do Nível 4.</summary>
        public static GameObject PlayerPrefab;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float[] T(params float[] v) => v;

        /// <summary>Altura do quadril ajoelhado (agachado).</summary>
        private const float CrouchHip = 0.5f;
        /// <summary>Altura do quadril deitado (rastejando).</summary>
        private const float CrawlHip = 0.22f;
        /// <summary>Comprimento da perna (do quadril ao pé).</summary>
        private const float LegLength = 0.95f;
        /// <summary>Inclinação do corpo deitado (graus para a frente).</summary>
        private const float ProneBody = 84f;

        /// <summary>
        /// Cria o jogador do Nível 4.
        /// </summary>
        /// <returns>true se o John do Nível 2 foi encontrado.</returns>
        public static bool BuildAll()
        {
            GameObject source = L2Core.L2Prefab("John_Craft_Combate");
            GameObject torchSource = L2Core.L1("John_Craft");
            if (source == null || torchSource == null) return false;

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "John_Craft_Furtivo";
            Transform model = root.transform.Find("Model");
            Transform body = model.Find("Body");
            Transform armL = body.Find("ArmL");

            // Sem a lanterna do cinto: no escuro, só a tocha (que denuncia John).
            for (int i = body.childCount - 1; i >= 0; i--)
            {
                Transform ch = body.GetChild(i);
                if (ch.name.StartsWith("Lanterna")) Object.DestroyImmediate(ch.gameObject);
            }

            // Tocha do Nível 1, agora na mão esquerda.
            GameObject l1 = (GameObject)PrefabUtility.InstantiatePrefab(torchSource);
            PrefabUtility.UnpackPrefabInstance(l1, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform torch = l1.transform.Find("Model/Body/ArmR/Tocha");
            Transform torchVisual = null;
            Light torchLight = null;
            ParticleSystem flame = null;
            if (torch != null)
            {
                torch.SetParent(armL, false);
                torch.localPosition = V(0f, -0.5f, 0.06f);
                torchVisual = torch.Find("Visual");
                torchLight = torch.GetComponentInChildren<Light>(true);
                flame = torch.GetComponentInChildren<ParticleSystem>(true);
            }
            Object.DestroyImmediate(l1);

            // Luz fraca para o jogador enxergar John no escuro (não conta para a visibilidade).
            GameObject fillGo = new GameObject("LuzDeVisao");
            fillGo.transform.SetParent(root.transform, false);
            fillGo.transform.localPosition = V(0f, 2.3f, -0.6f);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.55f, 0.65f, 0.85f);
            fill.range = 5.5f;
            fill.intensity = 0.45f;
            fill.shadows = LightShadows.None;

            StealthTorch st = root.AddComponent<StealthTorch>();
            st.torchLight = torchLight;
            st.flame = flame;
            st.torchVisual = torchVisual;
            st.armPivot = armL;
            st.startLit = false;
            st.igniteEffects = new[] { L2Core.Get("FX4_Faiscas") };
            st.extinguishEffects = new[] { L2Core.Get("FX4_Fumaca_Apagada") };

            PlayerController pc = root.GetComponent<PlayerController>();
            PlayerStealth ps = root.AddComponent<PlayerStealth>();
            ps.controller = pc;
            ps.animator = model.GetComponent<Animator>();
            ps.torch = st;
            ps.visionFill = fill;
            ps.deathEffects = new[] { L2Core.Get("FX4_Poeira_do_Passo") };

            PlayerCombat combat = root.GetComponent<PlayerCombat>();
            if (combat != null) combat.startingShots = 6;

            L2Core.SetLayerRecursive(root, 2);
            model.GetComponent<Animator>().runtimeAnimatorController = BuildController(model);
            PlayerHealth health = root.GetComponent<PlayerHealth>();
            if (health != null) health.blinkRenderers = model.GetComponentsInChildren<MeshRenderer>(true);
            PlayerPrefab = L2Core.Save(root, AssetCategoryType.Personagem, "John Craft (furtivo: agachar, tocha, revólver)");
            return true;
        }

        // ================================================================== Animações

        /// <summary>
        /// Controller: o mesmo do Nível 2 (locomoção + camada dos braços) com o agachar (ajoelhado, parado e
        /// andando), o rastejar (deitado, parado e se arrastando; parâmetro Crawl) e a queda ao ser golpeado.
        /// </summary>
        /// <param name="model">Raiz do Animator.</param>
        /// <param name="controllerName">Nome do arquivo (o Nível 5 reaproveita esta montagem e acrescenta o parkour).</param>
        /// <returns>O controller.</returns>
        internal static AnimatorController BuildController(Transform model, string controllerName = "John_Craft_Furtivo")
        {
            AnimatorController ctrl = L2Characters.PlayerController(model, controllerName);
            AnimationClip crouchIdle = L2Anim.Make("John4_Agachado", 2f, true, CrouchIdle);
            AnimationClip crouchWalk = L2Anim.Make("John4_Agachado_Andando", 1.1f, true, CrouchWalk);
            AnimationClip crawlIdle = L2Anim.Make("John4_Rastejando_Parado", 2.4f, true, CrawlIdle);
            AnimationClip crawlMove = L2Anim.Make("John4_Rastejando", 1.2f, true, CrawlMove);
            AnimationClip death = L2Anim.Make("John4_Golpeado", 1.1f, false, Death);
            ctrl.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Crawl", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState loco = null, fall = null;
            foreach (ChildAnimatorState cs in sm.states)
            {
                if (cs.state.name == "Locomocao") loco = cs.state;
                if (cs.state.name == "Caindo") fall = cs.state;
            }
            AnimatorState crouch = ctrl.CreateBlendTreeInController("Agachado", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(crouchIdle, 0f);
            tree.AddChild(crouchWalk, 1.6f);
            AnimatorState crawl = ctrl.CreateBlendTreeInController("Rastejando", out BlendTree crawlTree, 0);
            crawlTree.blendType = BlendTreeType.Simple1D;
            crawlTree.blendParameter = "Speed";
            crawlTree.useAutomaticThresholds = false;
            crawlTree.AddChild(crawlIdle, 0f);
            crawlTree.AddChild(crawlMove, 1.2f);
            AnimatorState dead = sm.AddState("Golpeado");
            dead.motion = death;

            AnimatorStateTransition t;
            if (loco != null)
            {
                t = loco.AddTransition(crouch);
                t.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
                L2Anim.Instant(t, 0.2f);
                t = crouch.AddTransition(loco);
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
                L2Anim.Instant(t, 0.2f);
            }
            // Ajoelhado <-> deitado (teto baixo).
            t = crouch.AddTransition(crawl);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Crawl");
            L2Anim.Instant(t, 0.3f);
            t = crawl.AddTransition(crouch);
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crawl");
            L2Anim.Instant(t, 0.3f);
            if (loco != null)
            {
                t = crawl.AddTransition(loco);
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
                L2Anim.Instant(t, 0.3f);
            }
            if (fall != null)
            {
                t = crouch.AddTransition(fall);
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
                t.AddCondition(AnimatorConditionMode.Less, -2f, "VerticalVelocity");
                L2Anim.Instant(t, 0.15f);
            }
            t = sm.AddAnyStateTransition(dead);
            t.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
            t.canTransitionToSelf = false;
            L2Anim.Instant(t, 0.05f);
            if (loco != null)
            {
                t = dead.AddTransition(loco);
                t.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
                L2Anim.Instant(t, 0.1f);
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>
        /// Ajoelhado parado: quadril baixo, a perna da frente apoiada no chão e a de trás deitada para trás (joelho no
        /// chão), corpo um pouco inclinado, cabeça erguida e a mão direita apoiada no joelho.
        /// </summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void CrouchIdle(AnimationClip c, float l)
        {
            const float body = 12f;
            L2Anim.HipKeys(c, T(0f, l * 0.5f, l), T(CrouchHip, CrouchHip - 0.012f, CrouchHip));
            L2Anim.Swing(c, L2Anim.Body, l, body, 1.5f, 1f, 0f);
            L2Anim.Swing(c, L2Anim.Head, l, -14f, 2f, 1f, 0.3f);
            // Ângulos das pernas no mundo: frente −58° (pé no chão), trás +62° (perna deitada); menos a inclinação do corpo.
            L2Anim.Hold(c, L2Anim.LegL, l, -58f - body, 0f, -4f);
            L2Anim.Hold(c, L2Anim.LegR, l, 62f - body, 0f, 4f);
            L2Anim.Swing(c, L2Anim.ArmL, l, -25f, 3f, 1f, 0f, -8f);
            L2Anim.Swing(c, L2Anim.ArmR, l, -42f, 3f, 1f, 0.5f, 10f);
        }

        /// <summary>
        /// Ajoelhado andando: quadril baixo, passos curtos alternando as pernas; quando a perna passa por baixo do
        /// corpo ela abre para o lado (pernas inteiriças: assim o pé não atravessa o chão). Corpo inclinado e braços
        /// balançando ao contrário das pernas.
        /// </summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void CrouchWalk(AnimationClip c, float l)
        {
            const int n = 16;
            const float amp = 54f;
            float[] t = new float[n + 1], hip = new float[n + 1], body = new float[n + 1];
            float[] lx = new float[n + 1], lz = new float[n + 1], rx = new float[n + 1], rz = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                t[i] = l * u;
                hip[i] = CrouchHip + 0.022f * Mathf.Cos(u * 4f * Mathf.PI);
                body[i] = 16f + 2f * Mathf.Sin(u * 4f * Mathf.PI);
                float wl = -amp * Mathf.Sin(u * 2f * Mathf.PI);   // ângulo da perna no mundo (negativo = à frente)
                float wr = -wl;
                lx[i] = wl - body[i];
                rx[i] = wr - body[i];
                lz[i] = -Splay(wl, hip[i]);
                rz[i] = Splay(wr, hip[i]);
            }
            L2Anim.HipKeys(c, t, hip);
            L2Anim.Keys(c, L2Anim.Body, t, body);
            L2Anim.Keys(c, L2Anim.LegL, t, lx, null, lz);
            L2Anim.Keys(c, L2Anim.LegR, t, rx, null, rz);
            L2Anim.Swing(c, L2Anim.Head, l, -16f, 2f, 2f, 0.5f);
            L2Anim.Swing(c, L2Anim.ArmL, l, -25f, 18f, 1f, 0f, -8f);
            L2Anim.Swing(c, L2Anim.ArmR, l, -32f, 22f, 1f, 0.5f, 10f);
        }

        /// <summary>
        /// Quanto a perna abre para o lado para o pé não passar do chão (pernas sem joelho).
        /// </summary>
        /// <param name="worldPitch">Ângulo da perna no mundo (graus).</param>
        /// <param name="hip">Altura do quadril.</param>
        /// <returns>Ângulo lateral (graus).</returns>
        private static float Splay(float worldPitch, float hip)
        {
            float vertical = Mathf.Cos(worldPitch * Mathf.Deg2Rad) * LegLength;
            if (vertical <= hip) return 2f;
            return Mathf.Acos(Mathf.Clamp01(hip / vertical)) * Mathf.Rad2Deg + 2f;
        }

        /// <summary>
        /// Deitado parado (túnel baixo): corpo rente ao chão, pernas esticadas para trás e um pouco abertas, braços à
        /// frente apoiados no chão e a cabeça erguida olhando para a frente.
        /// </summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void CrawlIdle(AnimationClip c, float l)
        {
            L2Anim.HipKeys(c, T(0f, l * 0.5f, l), T(CrawlHip, CrawlHip + 0.012f, CrawlHip));
            L2Anim.Swing(c, L2Anim.Body, l, ProneBody, 1f, 1f, 0f);
            L2Anim.Swing(c, L2Anim.Head, l, -66f, 3f, 1f, 0.25f);
            L2Anim.Hold(c, L2Anim.LegL, l, 2f, 0f, -7f);
            L2Anim.Hold(c, L2Anim.LegR, l, 2f, 0f, 7f);
            L2Anim.Swing(c, L2Anim.ArmL, l, -164f, 2f, 1f, 0f, -12f);
            L2Anim.Swing(c, L2Anim.ArmR, l, -160f, 2f, 1f, 0.5f, 12f);
        }

        /// <summary>
        /// Rastejando: os braços se revezam puxando o corpo (um estica à frente enquanto o outro apoia no chão), as
        /// pernas empurram abrindo para os lados e o corpo balança um pouco de um lado para o outro.
        /// </summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void CrawlMove(AnimationClip c, float l)
        {
            const int n = 16;
            float[] t = new float[n + 1], hip = new float[n + 1];
            float[] bx = new float[n + 1], bz = new float[n + 1];
            float[] alx = new float[n + 1], arx = new float[n + 1];
            float[] llx = new float[n + 1], llz = new float[n + 1], lrx = new float[n + 1], lrz = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                float sn = Mathf.Sin(u * 2f * Mathf.PI);
                t[i] = l * u;
                hip[i] = CrawlHip + 0.015f * Mathf.Sin(u * 4f * Mathf.PI);
                bx[i] = ProneBody + 1.5f * Mathf.Sin(u * 4f * Mathf.PI);
                bz[i] = 4f * sn;
                alx[i] = -166f + 12f * sn;     // −178 (esticado à frente) … −154 (mão no chão)
                arx[i] = -166f - 12f * sn;
                llx[i] = 3f + 4f * sn;
                lrx[i] = 3f - 4f * sn;
                llz[i] = -(7f + 6f * Mathf.Max(0f, -sn));
                lrz[i] = 7f + 6f * Mathf.Max(0f, sn);
            }
            L2Anim.HipKeys(c, t, hip);
            L2Anim.Keys(c, L2Anim.Body, t, bx, null, bz);
            L2Anim.Keys(c, L2Anim.ArmL, t, alx, null, Fill(n + 1, -12f));
            L2Anim.Keys(c, L2Anim.ArmR, t, arx, null, Fill(n + 1, 12f));
            L2Anim.Keys(c, L2Anim.LegL, t, llx, null, llz);
            L2Anim.Keys(c, L2Anim.LegR, t, lrx, null, lrz);
            L2Anim.Swing(c, L2Anim.Head, l, -66f, 3f, 2f, 0.25f);
        }

        /// <summary>
        /// Vetor com o mesmo valor repetido.
        /// </summary>
        /// <param name="n">Tamanho.</param>
        /// <param name="v">Valor.</param>
        /// <returns>O vetor.</returns>
        private static float[] Fill(int n, float v)
        {
            float[] a = new float[n];
            for (int i = 0; i < n; i++) a[i] = v;
            return a;
        }

        /// <summary>Golpeado: tranco, joelhos cedem e John cai de bruços.</summary>
        /// <param name="c">Clipe.</param>
        /// <param name="l">Duração.</param>
        private static void Death(AnimationClip c, float l)
        {
            float[] t = T(0f, 0.12f, 0.45f, 0.8f, l);
            L2Anim.HipKeys(c, t, T(L2Anim.HipHeight, L2Anim.HipHeight - 0.05f, 0.55f, 0.25f, 0.22f));
            L2Anim.Keys(c, L2Anim.Body, t, T(0f, -25f, 30f, 78f, 82f), null, T(0f, 8f, 12f, 18f, 18f));
            L2Anim.Keys(c, L2Anim.Head, t, T(0f, -30f, 10f, -20f, -15f), null, T(0f, 10f, 5f, 25f, 25f));
            L2Anim.Keys(c, L2Anim.ArmL, t, T(0f, -60f, -90f, -160f, -165f), null, T(0f, -25f, -20f, -15f, -15f));
            L2Anim.Keys(c, L2Anim.ArmR, t, T(0f, -60f, -80f, -150f, -150f), null, T(0f, 25f, 20f, 20f, 20f));
            L2Anim.Keys(c, L2Anim.LegL, t, T(0f, 15f, -55f, -20f, -15f));
            L2Anim.Keys(c, L2Anim.LegR, t, T(0f, 10f, -45f, -10f, -5f));
        }
    }
}
