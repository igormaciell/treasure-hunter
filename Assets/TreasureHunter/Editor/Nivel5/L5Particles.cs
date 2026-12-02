using UnityEditor;
using UnityEngine;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// Partículas do Nível 5, feitas para acompanhar a subida: brasas e pedrinhas caindo na caverna profunda,
    /// fogo, fumaça e cinzas das vinhas queimadas, poeira dourada no templo, pólen, folhas e vaga-lumes perto da
    /// superfície, e a luz que escorre da porta de saída (contínua e o clarão final).
    /// </summary>
    public static class L5Particles
    {
        private static Material alpha, add;

        /// <summary>
        /// Cria todos os efeitos.
        /// </summary>
        public static void BuildAll()
        {
            alpha = L2Core.Particle("mat5_particula_alfa", false);
            add = L2Core.Particle("mat5_particula_aditiva", true);
            VineFire();
            VineSmoke();
            Ashes();
            CaveEmbers();
            FallingPebbles();
            TempleDust();
            Pollen();
            FallingLeaves();
            Fireflies();
            ExitGlow();
            LightBurst();
        }

        // ================================================================== Auxiliares

        /// <summary>
        /// Objeto com ParticleSystem parado e a etiqueta de categoria.
        /// </summary>
        /// <param name="id">Nome do prefab.</param>
        /// <param name="display">Nome legível.</param>
        /// <param name="mat">Material.</param>
        /// <param name="go">Saída: objeto.</param>
        /// <returns>O sistema.</returns>
        private static ParticleSystem Begin(string id, string display, Material mat, out GameObject go)
        {
            go = new GameObject(id);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            L2Core.Tag(go, AssetCategoryType.Efeitos, display);
            return ps;
        }

        /// <summary>
        /// Salva o prefab em Generated_Nivel5/Prefabs e registra no dicionário.
        /// </summary>
        /// <param name="go">Objeto.</param>
        private static void Save(GameObject go)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, L2Core.PrefabsPath + "/" + go.name + ".prefab");
            Object.DestroyImmediate(go);
            L2Core.Prefabs[prefab.name] = prefab;
        }

        /// <summary>
        /// Disparo único que se destrói ao terminar.
        /// </summary>
        /// <param name="ps">Sistema.</param>
        /// <param name="count">Partículas.</param>
        /// <param name="duration">Duração.</param>
        private static void OneShot(ParticleSystem ps, short count, float duration)
        {
            var main = ps.main;
            main.loop = false;
            main.duration = duration;
            main.playOnAwake = true;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        }

        /// <summary>
        /// Efeito contínuo (com pré-aquecimento).
        /// </summary>
        /// <param name="ps">Sistema.</param>
        /// <param name="duration">Ciclo.</param>
        /// <param name="rate">Partículas por segundo.</param>
        private static void Looping(ParticleSystem ps, float duration, float rate)
        {
            var main = ps.main;
            main.loop = true;
            main.duration = duration;
            main.playOnAwake = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = rate;
        }

        /// <summary>
        /// Gradiente que aparece, fica e some.
        /// </summary>
        /// <param name="c0">Cor inicial.</param>
        /// <param name="c1">Cor final.</param>
        /// <param name="a0">Alfa inicial.</param>
        /// <param name="aMid">Alfa no meio.</param>
        /// <returns>O gradiente.</returns>
        private static Gradient Grad(Color c0, Color c1, float a0, float aMid)
        {
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 1f) },
                      new[] { new GradientAlphaKey(a0, 0f), new GradientAlphaKey(aMid, 0.3f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>
        /// Curva linear de tamanho ao longo da vida.
        /// </summary>
        /// <param name="start">Inicial.</param>
        /// <param name="end">Final.</param>
        /// <returns>A curva.</returns>
        private static ParticleSystem.MinMaxCurve SizeCurve(float start, float end)
        {
            return new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, start, 1f, end));
        }

        /// <summary>
        /// Partículas sólidas (cubinhos) com gravidade e colisão com o cenário.
        /// </summary>
        /// <param name="ps">Sistema.</param>
        /// <param name="go">Objeto.</param>
        /// <param name="minSize">Tamanho mínimo.</param>
        /// <param name="maxSize">Tamanho máximo.</param>
        private static void Solid(ParticleSystem ps, GameObject go, float minSize, float maxSize)
        {
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = ParticleFactory.CubeMesh();
            var main = ps.main;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation3D = true;
            main.gravityModifier = 1.4f;
            var colm = ps.collision; colm.enabled = true; colm.type = ParticleSystemCollisionType.World;
            colm.bounce = 0.3f; colm.dampen = 0.4f; colm.lifetimeLoss = 0f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        }

        // ================================================================== Efeitos

        /// <summary>Labaredas que sobem das vinhas em chamas (disparo, ~1,5 s).</summary>
        private static void VineFire()
        {
            ParticleSystem ps = Begin("FX5_Fogo_das_Vinhas", "Fogo das vinhas", add, out GameObject go);
            OneShot(ps, 45, 1.6f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.15f), new Color(1f, 0.3f, 0.05f));
            main.gravityModifier = -0.25f;
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 20), new ParticleSystem.Burst(0.35f, 15), new ParticleSystem.Burst(0.7f, 10) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.8f, 0.8f, 0.3f);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 0.85f, 0.4f), new Color(0.6f, 0.1f, 0.02f), 1f, 0.9f));
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = SizeCurve(1f, 0.2f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 1.2f;
            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            PointLightChild(go, new Color(1f, 0.55f, 0.15f), 6f, 2.5f);
            rend.sortingFudge = -1f;
            Save(go);
        }

        /// <summary>Fumaça escura subindo das vinhas carbonizadas.</summary>
        private static void VineSmoke()
        {
            ParticleSystem ps = Begin("FX5_Fumaca_das_Vinhas", "Fumaça das vinhas", alpha, out GameObject go);
            OneShot(ps, 18, 3f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.16f, 0.15f, 0.14f, 0.5f));
            main.gravityModifier = -0.04f;
            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0.2f, 8), new ParticleSystem.Burst(0.8f, 10) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1f, 0.6f, 0.3f);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(Color.white, Color.white, 0.2f, 0.8f));
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = SizeCurve(0.6f, 2.6f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.4f;
            Save(go);
        }

        /// <summary>Cinzas e fagulhas caindo devagar depois da queima.</summary>
        private static void Ashes()
        {
            ParticleSystem ps = Begin("FX5_Cinzas", "Cinzas e fagulhas", add, out GameObject go);
            OneShot(ps, 40, 3f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f), new Color(0.5f, 0.45f, 0.4f));
            main.gravityModifier = 0.08f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.4f, 1.4f, 0.4f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.8f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(Color.white, new Color(0.3f, 0.3f, 0.3f), 1f, 1f));
            Save(go);
        }

        /// <summary>Brasas subindo de fendas na caverna profunda (contínuo).</summary>
        private static void CaveEmbers()
        {
            ParticleSystem ps = Begin("FX5_Brasas_da_Caverna", "Brasas da caverna profunda", add, out GameObject go);
            Looping(ps, 6f, 6f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.2f, 0.05f));
            main.gravityModifier = -0.05f;
            main.maxParticles = 60;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(4f, 0.2f, 4f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.4f; noise.frequency = 0.5f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(Color.white, Color.white, 0f, 1f));
            Save(go);
        }

        /// <summary>Pedrinhas que caem do teto da caverna de tempos em tempos (contínuo, sólidas com colisão).</summary>
        private static void FallingPebbles()
        {
            ParticleSystem ps = Begin("FX5_Pedrinhas_Caindo", "Pedrinhas caindo do teto", L5Palette.Basalt, out GameObject go);
            Looping(ps, 5f, 1.4f);
            Solid(ps, go, 0.05f, 0.12f);
            var main = ps.main;
            main.prewarm = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
            main.startSpeed = 0f;
            main.maxParticles = 20;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(6f, 0.1f, 6f);
            Save(go);
        }

        /// <summary>Poeira dourada suspensa na luz do templo.</summary>
        private static void TempleDust()
        {
            ParticleSystem ps = Begin("FX5_Poeira_do_Templo", "Poeira dourada do templo", add, out GameObject go);
            Looping(ps, 8f, 7f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.5f, 0.6f));
            main.maxParticles = 80;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(8f, 4f, 8f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.12f; noise.frequency = 0.25f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(Color.white, Color.white, 0f, 1f));
            Save(go);
        }

        /// <summary>Pólen flutuando nos raios de sol (superfície).</summary>
        private static void Pollen()
        {
            ParticleSystem ps = Begin("FX5_Polen", "Pólen nos raios de sol", add, out GameObject go);
            Looping(ps, 8f, 10f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 0.7f, 0.7f));
            main.gravityModifier = -0.01f;
            main.maxParticles = 100;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(10f, 6f, 10f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.3f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(Color.white, Color.white, 0f, 1f));
            Save(go);
        }

        /// <summary>Folhas caindo das árvores, balançando (contínuo, malha de cubos achatados).</summary>
        private static void FallingLeaves()
        {
            ParticleSystem ps = Begin("FX5_Folhas_Caindo", "Folhas caindo", L5Palette.Leaves, out GameObject go);
            Looping(ps, 6f, 3f);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = ParticleFactory.CubeMesh();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = 0.1f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.02f, 0.03f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.startRotation3D = true;
            main.gravityModifier = 0.05f;
            main.maxParticles = 40;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(6f, 0.5f, 6f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.4f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-2f, 2f); rot.y = new ParticleSystem.MinMaxCurve(-2f, 2f); rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            Save(go);
        }

        /// <summary>Vaga-lumes piscando entre as raízes (superfície).</summary>
        private static void Fireflies()
        {
            ParticleSystem ps = Begin("FX5_Vagalumes", "Vaga-lumes", add, out GameObject go);
            Looping(ps, 6f, 2.5f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 1f, 0.35f), new Color(1f, 0.95f, 0.4f));
            main.maxParticles = 25;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(6f, 3f, 6f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.8f; noise.frequency = 0.6f;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.1f, 0.35f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(g);
            Save(go);
        }

        /// <summary>Luz branca escorrendo da porta de saída (contínuo, em direção ao jogador).</summary>
        private static void ExitGlow()
        {
            ParticleSystem ps = Begin("FX5_Luz_da_Saida", "Luz escorrendo da porta de saída", add, out GameObject go);
            Looping(ps, 4f, 22f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.9f), new Color(1f, 0.95f, 0.75f, 0.9f));
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(2.2f, 3.2f, 0.1f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.2f; noise.frequency = 0.5f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(Color.white, Color.white, 0f, 1f));
            Save(go);
        }

        /// <summary>Clarão de luz ao atravessar a porta (disparo).</summary>
        private static void LightBurst()
        {
            ParticleSystem ps = Begin("FX5_Explosao_de_Luz", "Clarão da saída", add, out GameObject go);
            OneShot(ps, 160, 3f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 0.9f, 0.6f));
            main.gravityModifier = -0.05f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.8f;
            var limit = ps.limitVelocityOverLifetime; limit.enabled = true; limit.limit = 1f; limit.dampen = 0.15f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Grad(Color.white, Color.white, 1f, 1f));
            PointLightChild(go, Color.white, 14f, 6f);
            Save(go);
        }

        /// <summary>
        /// Luz pontual filha do efeito (fogo, clarão).
        /// </summary>
        /// <param name="go">Efeito.</param>
        /// <param name="color">Cor.</param>
        /// <param name="range">Alcance.</param>
        /// <param name="intensity">Intensidade.</param>
        private static void PointLightChild(GameObject go, Color color, float range, float intensity)
        {
            Light l = L2Core.PointLight(go, "Luz", new Vector3(0f, 0.5f, 0f), color, range, intensity, true);
            l.shadows = LightShadows.None;
        }
    }
}
