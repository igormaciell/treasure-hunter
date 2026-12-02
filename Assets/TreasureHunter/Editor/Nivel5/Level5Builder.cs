using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TreasureHunter.EditorTools
{
    /// <summary>
    /// Gerador do Nível 5 — A Rota para a Superfície (menu "Treasure Hunter > Construir Nível 5").
    /// O último nível integra as quatro habilidades da aventura em quatro salas que sobem em direção à superfície:
    /// Sala 1 (caverna profunda) — combate contra uma horda de dez esqueletos; Sala 2 (transição rocha/templo) —
    /// enigma com tocha, vinhas, alavanca, caixote, placa e símbolos; Sala 3 (templo) — furtividade entre dois
    /// guardiões; Sala 4 (perto da superfície) — parkour com o Totem de Checkpoint até a porta de luz branca, que
    /// conclui o jogo. Os assets novos ficam em Generated_Nivel5; os sistemas e muitos prefabs vêm dos Níveis 1 a 4.
    /// </summary>
    public static class Level5Builder
    {
        public const string Root = BuilderCore.Root + "/Generated_Nivel5";
        public const string AudioFolder = BuilderCore.AudioPath + "/Nivel5";
        public const string Level5ScenePath = BuilderCore.ScenesPath + "/Level5.unity";
        private const string LevelTitle = "Nível 5 — A Rota para a Superfície";

        /// <summary>O Nível 5 de verdade já foi gerado (não só a tela provisória do Nível 4).</summary>
        public static bool IsGenerated => AssetDatabase.IsValidFolder(Root) && File.Exists(Level5ScenePath);

        private static readonly Dictionary<string, Mesh> blockMeshes = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, PatrolRoute> routes = new Dictionary<string, PatrolRoute>();
        private static Transform currentParent;
        private static Transform geometryRoot;
        private static Transform roomGeometry;
        private static int blockCounter;
        private static GameManager gm;
        private static System.Random rng;
        private static ExitLightDoor exitDoor;
        private static StealthSector templeSector;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ================================================================== Menus

        /// <summary>
        /// Gera o Nível 5 (assets, cena e botão no menu).
        /// </summary>
        [MenuItem("Treasure Hunter/Construir Nível 5 (integração final)", priority = 5)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!Build()) return;
            EditorUtility.DisplayDialog("Treasure Hunter",
                "Nível 5 gerado com sucesso!\n\n" +
                "Cena: Level5 (A Rota para a Superfície) — substitui a tela provisória.\n" +
                "O menu principal agora tem o botão \"Nível 5\"; o fim do Nível 4 já leva ao Nível 5.\n" +
                "Inventário: Assets/TreasureHunter/Docs/Inventario_Nivel5.md\n\n" +
                "Opcional: Treasure Hunter > Assar iluminação do Nível 5.", "OK");
        }

        /// <summary>
        /// Abre a cena do Nível 5.
        /// </summary>
        [MenuItem("Treasure Hunter/Abrir cena do Nível 5", priority = 25)]
        public static void OpenLevel5()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Level5ScenePath);
        }

        /// <summary>
        /// Assa a iluminação do Nível 5 (opcional).
        /// </summary>
        [MenuItem("Treasure Hunter/Assar iluminação do Nível 5 (opcional)", priority = 43)]
        public static void BakeLighting()
        {
            if (!File.Exists(Level5ScenePath))
            {
                EditorUtility.DisplayDialog("Treasure Hunter", "Gere o Nível 5 primeiro.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Level5ScenePath);
            if (Lightmapping.BakeAsync())
                EditorUtility.DisplayDialog("Treasure Hunter", "O cozimento da luz começou (barra de progresso no canto inferior direito).\nQuando terminar, salve a cena (Ctrl+S).", "OK");
        }

        /// <summary>
        /// Gera tudo. Também é chamado pelos geradores dos Níveis 3 e 4 (o Nível 5 reaproveita os prefabs deles).
        /// </summary>
        /// <returns>true se terminou.</returns>
        public static bool Build()
        {
            if (L2Core.L1("John_Craft") == null || L2Core.L2Prefab("John_Craft_Combate") == null ||
                L5Core.Find("John_Craft_Furtivo") == null || L5Core.Find("Totem_de_Checkpoint") == null)
            {
                EditorUtility.DisplayDialog("Treasure Hunter",
                    "O Nível 5 reúne tudo o que John aprendeu: ele reaproveita os prefabs e sistemas dos Níveis 1 a 4.\n\n" +
                    "Gere primeiro: Construir Nível 1, 2, 3 e 4.", "OK");
                return false;
            }
            try
            {
                Progress("Pastas, tags e camadas", 0.02f);
                blockMeshes.Clear();
                routes.Clear();
                blockCounter = 0;
                rng = new System.Random(505);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                L2Core.UseFolders(Root, AudioFolder);
                L2Core.PrepareFolders();
                L2Core.EnsureTagsAndLayers(StealthTags.All.Concat(CombatTags.All).Concat(ParkourTags.All),
                    new[] { CombatLayers.EnemyLayerName, CombatLayers.ProjectileLayerName, CombatLayers.InteractableLayerName, ParkourLayers.TotemLayerName });
                CombatLayers.ResetCache();
                ParkourLayers.ResetCache();
                L2Core.ConfigureAudioImport();
                UIFactory.PrepareShared();

                Progress("Texturas, normal maps e materiais", 0.08f);
                L5Palette.Build();
                Progress("Partículas", 0.14f);
                L5Particles.BuildAll();
                Progress("Cenário, vegetação, plataformas, mecanismos e artefatos", 0.22f);
                L5Props.BuildAll();
                Progress("John (todas as habilidades)", 0.34f);
                if (!L5Characters.BuildAll()) throw new System.Exception("John_Craft_Furtivo (Nível 4) não encontrado.");
                L2UI.BuildSprites();
                L4UI.BuildSprites();
                AssetDatabase.SaveAssets();

                Progress("Cena do Nível 5", 0.45f);
                BuildScene();

                EditorBuildSettings.scenes = LevelBuilder.BuildScenes();
                Progress("Botão \"Nível 5\" no menu", 0.95f);
                L5UI.PatchMainMenu();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorSceneManager.OpenScene(Level5ScenePath);
            }
            finally
            {
                L2Core.UseFolders();
                EditorUtility.ClearProgressBar();
            }
            return true;
        }

        /// <summary>
        /// Barra de progresso.
        /// </summary>
        /// <param name="step">Etapa.</param>
        /// <param name="t">Progresso.</param>
        private static void Progress(string step, float t)
        {
            EditorUtility.DisplayProgressBar("Treasure Hunter — gerando o Nível 5", step, t);
        }

        // ================================================================== Cena

        /// <summary>
        /// Monta a cena completa: luz, gerenciadores e jogador, as quatro salas, o HUD e o inventário.
        /// </summary>
        private static void BuildScene()
        {
            Light sun = SetupLighting();
            geometryRoot = new GameObject("Geometria").transform;
            BuildManagers(sun, out PlayerCombat combat, out PlayerStealth stealth, out StealthTorch torch, out TotemAbility totem, out ParkourController parkour, out Level5Director director);
            Progress("Nível 5: entrada e Sala 1 (horda)", 0.5f);
            BuildStart();
            BuildRoom1();
            Progress("Nível 5: Sala 2 (enigma da tocha)", 0.58f);
            BuildRoom2();
            Progress("Nível 5: Sala 3 (infiltração no templo)", 0.66f);
            BuildRoom3();
            Progress("Nível 5: Sala 4 (subida para a luz)", 0.74f);
            BuildRoom4();
            Progress("Nível 5: atmosfera, sondas de luz e interface", 0.82f);
            BuildAtmosphereZones();
            BuildLightProbes();
            gm.ui = L5UI.BuildHUD(combat, stealth, torch, totem, parkour, out UnityEngine.UI.Text defeatTitle, out GameCompletionScreen screen);
            director.defeatTitle = defeatTitle;
            if (exitDoor != null) exitDoor.screen = screen;
            Progress("Nível 5: inventário", 0.88f);
            WriteInventory();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Level5ScenePath);
        }

        /// <summary>
        /// Céu (visível só no poço da última sala), sol direcional (ligado só na superfície pelo AtmosphereController),
        /// atmosfera inicial da caverna profunda e a configuração de luz assada.
        /// </summary>
        /// <returns>O sol.</returns>
        private static Light SetupLighting()
        {
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(BuilderCore.MaterialsPath + "/mat_sky.mat");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.055f, 0.065f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.015f, 0.012f, 0.012f);
            RenderSettings.fogDensity = 0.035f;

            GameObject sunGo = new GameObject("Sol");
            sunGo.transform.rotation = Quaternion.Euler(62f, -35f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            RenderSettings.sun = sun;

            LightingSettings ls = new LightingSettings { name = "Iluminacao_Nivel5" };
            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 4f;
            ls.lightmapPadding = 2;
            ls.lightmapMaxSize = 1024;
            ls.directionalityMode = LightmapsMode.NonDirectional;
            ls.autoGenerate = false;
            BuilderCore.SaveAsset(ls, L2Core.LightingPath + "/Iluminacao_Nivel5.lighting");
            Lightmapping.lightingSettings = ls;
            return sun;
        }

        /// <summary>
        /// Gerenciadores (jogo, habilidades, sons de todos os sistemas, atmosfera, combate, NavMesh das salas de
        /// combate e de furtividade, diretor do nível), jogador e câmera.
        /// </summary>
        private static void BuildManagers(Light sun, out PlayerCombat combat, out PlayerStealth stealth, out StealthTorch torch,
                                          out TotemAbility totem, out ParkourController parkour, out Level5Director director)
        {
            GameObject managers = new GameObject("Gerenciadores");
            gm = managers.AddComponent<GameManager>();
            gm.levelName = LevelTitle;
            gm.totalArtifacts = 3;
            gm.nextLevelScene = "";
            gm.startObjective = "Siga a brisa: atravesse as quatro câmaras até a superfície.";

            SkillManager sm = managers.AddComponent<SkillManager>();
            sm.skills = new List<SkillDefinition>
            {
                new SkillDefinition("horda", "Mestre do Combate", "Vencer a horda de dez guardiões usando revólver, faca, pedras e o cenário."),
                new SkillDefinition("fogo", "Fogo que Abre Caminhos", "Queimar com a tocha as vinhas que bloqueiam passagens."),
                new SkillDefinition("luz", "Luz Reveladora", "Revelar os símbolos escondidos com a tocha e os braseiros."),
                new SkillDefinition("enigma_final", "Engenho dos Antigos", "Combinar alavanca, caixote, placa, luz e memória para abrir o portão."),
                new SkillDefinition("infiltracao", "Infiltração", "Atravessar o salão dos guardiões evitando o confronto."),
                new SkillDefinition("fantasma_templo", "Fantasma do Templo", "Atravessar o salão sem ser visto por nenhum guardião."),
                new SkillDefinition("checkpoint_proprio", "Checkpoint Próprio", "Usar o totem para marcar um ponto de retorno antes dos saltos difíceis."),
                new SkillDefinition("escalada", "Escalada", "Agarrar bordas altas e subir até elas."),
                new SkillDefinition("sobrevivente", "Sobrevivente", "Escapar da masmorra de Añang pela porta de luz.")
            };

            AudioManager am = managers.AddComponent<AudioManager>();
            am.footsteps = new[] { BuilderCore.Clip("footstep_1"), BuilderCore.Clip("footstep_2"), BuilderCore.Clip("footstep_3"), BuilderCore.Clip("footstep_4") };
            am.jump = BuilderCore.Clip("jump");
            am.land = BuilderCore.Clip("land");
            am.hurt = BuilderCore.Clip("hurt");
            am.torchWhoosh = BuilderCore.Clip("torch_whoosh");
            am.lever = BuilderCore.Clip("lever");
            am.doorGrind = BuilderCore.Clip("door_grind");
            am.plateClick = BuilderCore.Clip("plate_click");
            am.buttonPress = BuilderCore.Clip("button_press");
            am.puzzleWrong = BuilderCore.Clip("puzzle_wrong");
            am.puzzleSolved = BuilderCore.Clip("puzzle_solved");
            am.crateScrape = BuilderCore.Clip("crate_scrape");
            am.fireIgnite = BuilderCore.Clip("fire_ignite");
            am.rockExplosion = BuilderCore.Clip("rock_explosion");
            am.rumble = BuilderCore.Clip("rumble");
            am.coin = BuilderCore.Clip("coin");
            am.gem = BuilderCore.Clip("gem");
            am.artifact = BuilderCore.Clip("artifact");
            am.skillUnlock = BuilderCore.Clip("skill_unlock");
            am.uiClick = BuilderCore.Clip("ui_click");
            am.levelComplete = BuilderCore.Clip("level_complete");
            am.caveAmbience = BuilderCore.Clip("cave_ambience");
            am.forestAmbience = L5Core.Clip("surface_ambience");
            am.music = L5Core.Clip("music_level5");
            am.musicVolume = 0.3f;

            CombatAudio ca = managers.AddComponent<CombatAudio>();
            ca.revolverShot = L5Core.Clip("revolver_shot");
            ca.dryFire = L5Core.Clip("revolver_dry_fire");
            ca.reload = L5Core.Clip("revolver_reload");
            ca.ricochet = L5Core.Clip("bullet_ricochet_1");
            ca.boneHit = L5Core.Clip("bullet_bone_hit");
            ca.pistolWhip = L5Core.Clip("pistol_whip");
            ca.knifeSlash = L5Core.Clip("knife_slash");
            ca.knifeHit = L5Core.Clip("knife_hit");
            ca.swingWhoosh = L5Core.Clip("swing_whoosh");
            ca.stoneThrow = L5Core.Clip("stone_throw");
            ca.stonePickup = L5Core.Clip("stone_pickup");
            ca.stoneImpact = L5Core.Clip("stone_impact");
            ca.bowDraw = L5Core.Clip("bow_draw");
            ca.bowRelease = L5Core.Clip("bow_release");
            ca.arrowImpact = L5Core.Clip("arrow_impact");
            ca.skeletonAlert = L5Core.Clips("skeleton_alert_1", "skeleton_alert_2");
            ca.skeletonAttack = L5Core.Clips("skeleton_attack_1", "skeleton_attack_2");
            ca.skeletonHurt = L5Core.Clips("skeleton_hurt_1", "skeleton_hurt_2");
            ca.skeletonDeath = L5Core.Clips("skeleton_death_1", "skeleton_death_2");
            ca.boneSteps = L5Core.Clips("bone_step_1", "bone_step_2");
            ca.skeletonRise = L5Core.Clip("skeleton_rise");
            ca.bruteRoar = L5Core.Clip("brute_roar");
            ca.axeSwing = L5Core.Clip("axe_swing");
            ca.barrelExplosion = L5Core.Clip("barrel_explosion");
            ca.crateBreak = L5Core.Clip("crate_break");
            ca.spikeTrap = L5Core.Clip("spike_trap");
            ca.pendulum = L5Core.Clip("pendulum_swing");
            ca.gateMove = L5Core.Clip("gate_move");
            ca.knifePickup = L5Core.Clip("knife_pickup");
            ca.weaponPickup = L5Core.Clip("weapon_pickup");
            ca.roomClear = L5Core.Clip("room_clear");
            ca.dummyHit = L5Core.Clip("dummy_hit");

            StealthAudio sa = managers.AddComponent<StealthAudio>();
            sa.heartbeat = L5Core.Clip("heartbeat");
            sa.suspiciousStinger = L5Core.Clip("stinger_suspicious");
            sa.spottedStinger = L5Core.Clip("stinger_spotted");
            sa.lostStinger = L5Core.Clip("stinger_lost");
            sa.playerDeath = L5Core.Clip("player_crushed");
            sa.crouchDown = L5Core.Clip("crouch_down");
            sa.standUp = L5Core.Clip("stand_up");
            sa.torchIgnite = L5Core.Clip("torch_ignite");
            sa.torchExtinguish = L5Core.Clip("torch_extinguish");
            sa.gravelSteps = L5Core.Clips("gravel_step_1", "gravel_step_2");
            sa.checkpoint = L5Core.Clip("sector_reached");

            ParkourAudio pa = managers.AddComponent<ParkourAudio>();
            pa.landSoft = L5Core.Clip("land_soft");
            pa.landHard = L5Core.Clip("land_hard");
            pa.ledgeGrab = L5Core.Clip("ledge_grab");
            pa.ledgeClimb = L5Core.Clip("ledge_climb");
            pa.fallWind = L5Core.Clip("fall_wind");
            pa.voidWhoosh = L5Core.Clip("void_whoosh");
            pa.crystalHit = L5Core.Clip("crystal_hit");
            pa.crystalBreak = L5Core.Clip("crystal_break");
            pa.crystalChime = L5Core.Clip("crystal_chime");
            pa.totemPickup = L5Core.Clip("totem_pickup");
            pa.totemPlace = L5Core.Clip("totem_place");
            pa.totemInvalid = L5Core.Clip("totem_invalid");
            pa.totemRespawn = L5Core.Clip("totem_respawn");
            pa.checkpoint = L5Core.Clip("checkpoint");
            pa.platformCrack = L5Core.Clip("platform_crack");
            pa.platformCrumble = L5Core.Clip("platform_crumble");
            pa.platformRestore = L5Core.Clip("platform_restore");

            AtmosphereController atmo = managers.AddComponent<AtmosphereController>();
            atmo.sun = sun;
            atmo.startProfile = 0;
            atmo.profiles = new[]
            {
                new AtmosphereProfile { name = "Caverna profunda", ambientColor = new Color(0.06f, 0.055f, 0.065f), fogColor = new Color(0.015f, 0.012f, 0.012f), fogDensity = 0.035f, sunEnabled = false, ambience = BuilderCore.Clip("cave_ambience") },
                new AtmosphereProfile { name = "Transição", ambientColor = new Color(0.1f, 0.095f, 0.09f), fogColor = new Color(0.03f, 0.028f, 0.025f), fogDensity = 0.025f, sunEnabled = false, ambience = L5Core.Clip("temple_ambience") },
                new AtmosphereProfile { name = "Templo", ambientColor = new Color(0.17f, 0.15f, 0.12f), fogColor = new Color(0.07f, 0.06f, 0.045f), fogDensity = 0.016f, sunEnabled = false, ambience = L5Core.Clip("temple_ambience") },
                new AtmosphereProfile { name = "Perto da superfície", ambientColor = new Color(0.42f, 0.46f, 0.38f), fogColor = new Color(0.62f, 0.72f, 0.66f), fogDensity = 0.006f, sunEnabled = true, ambience = L5Core.Clip("surface_ambience") }
            };

            managers.AddComponent<CombatSetup>();
            director = managers.AddComponent<Level5Director>();
            director.startingShots = 24;

            Transform rootTr = new GameObject("Jogador").transform;
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(L5Characters.PlayerPrefab);
            player.transform.SetParent(rootTr, false);
            player.transform.position = V(0f, 0.05f, -11f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = V(0f, 2.2f, -15f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 180f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = RenderSettings.fogColor;
            camGo.AddComponent<AudioListener>();
            ThirdPersonCamera tpc = camGo.AddComponent<ThirdPersonCamera>();
            tpc.target = player.transform;
            tpc.shoulderOffset = V(0.45f, 0f, 0f);
            tpc.collisionMask = CombatLayers.CameraMask;

            PlayerController pc = player.GetComponent<PlayerController>();
            pc.cameraTransform = camGo.transform;
            combat = player.GetComponent<PlayerCombat>();
            stealth = player.GetComponent<PlayerStealth>();
            torch = player.GetComponent<StealthTorch>();
            totem = player.GetComponent<TotemAbility>();
            parkour = player.GetComponent<ParkourController>();
            gm.player = pc;
            gm.playerHealth = player.GetComponent<PlayerHealth>();
        }

        /// <summary>
        /// NavMesh gerado ao iniciar para uma sala (cada sala com o tamanho do seu tipo de inimigo).
        /// </summary>
        /// <param name="name">Nome do objeto.</param>
        /// <param name="root">Geometria da sala.</param>
        /// <param name="center">Centro da área.</param>
        /// <param name="size">Tamanho da área.</param>
        /// <param name="radius">Raio do agente.</param>
        /// <param name="height">Altura do agente.</param>
        private static void Baker(string name, Transform root, Vector3 center, Vector3 size, float radius, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(GameObject.Find("Gerenciadores").transform, false);
            NavMeshRuntimeBaker b = go.AddComponent<NavMeshRuntimeBaker>();
            b.geometryRoot = root;
            b.boundsCenter = center;
            b.boundsSize = size;
            b.agentRadius = radius;
            b.agentHeight = height;
            b.agentClimb = 0.4f;
            b.agentSlope = 35f;
            int interactable = L2Core.Layer(CombatLayers.InteractableLayerName);
            int enemy = L2Core.Layer(CombatLayers.EnemyLayerName);
            int mask = ~(1 << 2);
            if (interactable > 0) mask &= ~(1 << interactable);
            if (enemy > 0) mask &= ~(1 << enemy);
            b.includeLayers = mask;
        }

        // ================================================================== Entrada

        /// <summary>
        /// Entrada (x −1,75..1,75, z −15..−1): John sai das galerias dos ogros por um túnel que desaba atrás dele.
        /// O diário de um explorador anterior conta o que vem pela frente.
        /// </summary>
        private static void BuildStart()
        {
            Geo("Entrada");
            R("Chao", -19f, -16f, 19f, 36f, -1f, 0f, L5Palette.CaveFloor, true);   // até z 36: início da rampa do corredor
            R("Parede", -6f, -15f, -1.75f, -1f, 0f, 4.5f, L5Palette.Basalt);
            R("Parede", 1.75f, -15f, 6f, -1f, 0f, 4.5f, L5Palette.Basalt);
            R("Fundo", -6f, -16f, 6f, -15f, 0f, 4.5f, L5Palette.Basalt);
            R("Teto", -6f, -16f, 6f, -1f, 4.5f, 5.5f, L5Palette.CaveCeiling);

            Place("Escombros_do_Tunel", V(0f, 0f, -14f), 0f);
            Place("Fenda_de_Brasas", V(0.4f, 0f, -4.5f), 90f);
            Place("Tocha_de_Parede", V(1.7f, 2.3f, -8f), -90f);
            Place("Estalactite_Escura_P", V(-0.8f, 4.5f, -6f), 0f);
            Place("Pedregulhos_Soltos", V(1f, 0f, -10f), 30f);
            Place("FX4_Poeira_no_Ar", V(0f, 2f, -8f), 0f);
            GameObject diary = Place("Diario_do_Explorador_Anterior", V(-1.25f, 0f, -7.5f), 90f);
            SkillTablet st = diary != null ? diary.GetComponent<SkillTablet>() : null;
            if (st != null)
            {
                st.title = "Diário de um explorador anterior";
                st.text = "\"Dia 41. Os guardiões de osso dormem na caverna funda e acordam com qualquer tiro. Acima deles, " +
                          "a câmara das vinhas: só o fogo abre caminho, e os símbolos só aparecem à luz. Depois, os gigantes do templo " +
                          "— não fui visto, não fui ouvido. E no alto do poço de raízes... uma luz branca. Será a saída? Ou outra armadilha?\"";
                st.firstTimeTip = "Diários e inscrições guardam pistas. Pressione [E] para ler.";
            }
            Section("Inicio", V(0f, 1.2f, -9f), V(3.5f, 2.4f, 2f), "", "", "",
                "Tudo o que você aprendeu vale aqui: revólver e faca [1/2], tocha [F], agachar [C] e o totem [T].", "", "");
        }

        // ================================================================== Sala 1

        /// <summary>
        /// Sala 1 — A Horda da Caverna (x −16..16, z 0..34, teto 9): caverna profunda e escura. Dez guardiões (5 facas,
        /// 3 arqueiros em plataformas de rocha, 2 brutamontes adormecidos junto à saída) surgem quando John avança.
        /// Rochas e estalagmites como cobertura, espinhos, barris explosivos, teto instável com alavanca e pedras.
        /// </summary>
        private static void BuildRoom1()
        {
            roomGeometry = Geo("Sala1_Horda");
            R("ParedeSul", -19f, -1f, -1.75f, 0f, 0f, 9f, L5Palette.Basalt);
            R("ParedeSul", 1.75f, -1f, 19f, 0f, 0f, 9f, L5Palette.Basalt);
            R("Verga", -1.75f, -1f, 1.75f, 0f, 4f, 9f, L5Palette.Basalt);
            R("ParedeOeste", -19f, 0f, -16f, 34f, 0f, 9f, L5Palette.Basalt);
            R("ParedeLeste", 16f, 0f, 19f, 34f, 0f, 9f, L5Palette.Basalt);
            R("ParedeNorte", -19f, 34f, -1.75f, 35f, 0f, 9f, L5Palette.BasaltDark);
            R("ParedeNorte", 1.75f, 34f, 19f, 35f, 0f, 9f, L5Palette.BasaltDark);
            R("Verga", -1.75f, 34f, 1.75f, 35f, 4f, 9f, L5Palette.BasaltDark);
            R("Teto", -19f, -1f, 19f, 35f, 9f, 10.5f, L5Palette.CaveCeiling);
            // Plataformas de rocha dos arqueiros (noroeste e nordeste) com rampas.
            R("PlataformaNO", -16f, 26f, -10f, 34f, 0f, 1.8f, L5Palette.BasaltDark);
            R("PlataformaNE", 10f, 26f, 16f, 34f, 0f, 1.8f, L5Palette.BasaltDark);
            Ramp("Rampa", -13f, 20f, 26f, 3f, 0f, 1.8f, L5Palette.Gravel);
            Ramp("Rampa", 13f, 20f, 26f, 3f, 0f, 1.8f, L5Palette.Gravel);

            // Coberturas naturais (entram no NavMesh).
            Static(Place("Rochedo_de_Basalto", V(-7f, 0f, 9f), 20f));
            Static(Place("Rochedo_de_Basalto", V(7.5f, 0f, 12f), 110f));
            Static(Place("Rocha_Escura_G", V(0f, 0f, 16f), 0f));
            Static(Place("Rocha_Escura_M", V(-11f, 0f, 15f), 30f));
            Static(Place("Rocha_Escura_M", V(11.5f, 0f, 6f), 70f));
            Static(Place("Rocha_Escura_P", V(-2.5f, 0f, 5.5f), 0f));
            Static(Place("Estalagmite_Dupla", V(-4f, 0f, 21.5f), 0f));
            Static(Place("Estalagmite_Dupla", V(5f, 0f, 22.5f), 60f));
            Static(Place("Pilar_de_Rocha", V(12.5f, 0f, 17.5f), 0f));
            Static(Place("Escombros_do_Tunel", V(-13f, 0f, 8f), 0f));
            Static(Place("Escombros_G", V(13.5f, 0f, 23.5f), 0f));

            // Armadilhas e cenário que pode ser usado contra os inimigos (improviso).
            SetRoom(Place("Armadilha_de_Espinhos", V(-3f, 0f, 27.5f), 0f));
            SetRoom(Place("Armadilha_de_Espinhos", V(3.5f, 0f, 28.5f), 0f));
            SetRoom(Place("Barril_Explosivo", V(-8.5f, 0f, 24f), 0f));
            SetRoom(Place("Barril_Explosivo", V(8f, 0f, 18.5f), 0f));
            SetRoom(Place("Barril_Explosivo", V(0.8f, 0f, 30.5f), 0f));
            SetRoom(Place("Caixote_Fragil", V(-14.5f, 0f, 11f), 0f));
            SetRoom(Place("Caixote_Fragil", V(14.2f, 1.8f, 31.5f), 0f));
            SetRoom(Place("Urna_Funeraria", V(14.5f, 0f, 10f), 0f));
            GameObject ceiling = Place("Teto_Instavel", V(0f, 8.95f, 24.5f), 0f);
            CeilingCollapseTrap collapse = ceiling != null ? ceiling.GetComponent<CeilingCollapseTrap>() : null;
            if (collapse != null) collapse.roomIndex = 1;
            GameObject leverGo = Place("Alavanca_Enferrujada", V(-9f, 0f, 0.45f), 0f);
            TrapLever lever = leverGo != null ? leverGo.GetComponent<TrapLever>() : null;
            if (lever != null)
            {
                lever.roomIndex = 1;
                lever.targets = collapse != null ? new SignalReceiver[] { collapse } : new SignalReceiver[0];
            }
            Place("Inscricao_de_Aviso", V(-9f, 3.1f, 0.05f), 0f);
            Pile(V(-5f, 0f, 2.5f), 1, "Pedras [G] atordoam os esqueletos e economizam balas.");
            Pile(V(5f, 0f, 2.5f), 1, "Pedras [G] atordoam os esqueletos e economizam balas.");
            Place("Coracao", V(-14f, 1.8f, 28.5f), 0f);

            // Pouca luz: brasas, cristais fracos, fungos e duas tochas na entrada.
            Place("Fenda_de_Brasas", V(-6.5f, 0f, 17.5f), 20f);
            Place("Fenda_de_Brasas", V(9f, 0f, 27.5f), -40f);
            Place("Veio_de_Cristal", V(-15.95f, 1.3f, 20f), 90f);
            Place("Veio_de_Cristal", V(15.95f, 1.5f, 12f), -90f);
            Place("Cristais_Fracos", V(-15f, 0f, 3f), 0f);
            Place("Fungo_Luminoso", V(14.8f, 1.8f, 29f), 0f);
            Place("Tocha_de_Parede", V(-4f, 2.4f, 0.05f), 0f);
            Place("Tocha_de_Parede", V(4f, 2.4f, 0.05f), 0f);
            Place("Braseiro_Caido", V(-6f, 0f, 31.5f), 200f);
            AreaLight("LuzDeArea_Caverna", V(0f, 8.5f, 17f), V(90f, 0f, 0f), new Vector2(6f, 6f), new Color(0.6f, 0.45f, 0.4f), 0.8f);
            BakedFill("Preenchimento_Sala1", V(0f, 6f, 17f), 20f, 0.35f);

            // Ambiente: pedrinhas caindo do teto, névoa, gotas, brasas, ossada.
            Place("Ossada_de_Explorador", V(14f, 0f, 2.5f), -30f);
            Place("FX5_Pedrinhas_Caindo", V(0f, 8.9f, 14f), 0f);
            Place("FX5_Pedrinhas_Caindo", V(-8f, 8.9f, 27f), 0f);
            Place("FX5_Brasas_da_Caverna", V(6f, 0.1f, 3f), 0f);
            Place("FX4_Poeira_no_Ar", V(0f, 3f, 12f), 0f);
            Place("FX4_Nevoa_Rasteira", V(0f, 0.2f, 20f), 0f);
            Place("FX2_Gotas", V(-8f, 8.9f, 22f), 0f);
            DecorateCave(-16f, 0f, 16f, 34f, 9f, 16, new[] { V(0, 0, 0), V(0, 0, 34f), V(-13f, 0, 23f), V(13f, 0, 23f), V(-9f, 0, 0.5f) });
            Treasures("Tesouros_Sala1", 4, V(-14f, 0.5f, 18f), V(14f, 0.5f, 15f), V(-12.5f, 2.3f, 32f), V(12f, 2.3f, 27.5f), V(-2f, 0.5f, 32f), V(6f, 0.5f, 33f), V(-10f, 0.5f, 3f));

            // A horda: 10 guardiões (vetores de variações, pontos sorteados).
            CombatRoom room = CombatRoomAt("Combate_Sala1", 1, V(0f, 2.5f, 17.5f), V(30f, 5f, 26f), V(0f, 0.05f, 1.5f), 0f);
            room.title = LevelTitle;
            room.subtitle = "Sala 1 — A Horda da Caverna";
            room.objective = "Derrote os 10 guardiões da caverna para abrir a passagem.";
            room.tutorial = "Facas avançam, arqueiros atiram das rochas altas e os brutamontes dormem junto à saída: tiros os acordam.\n" +
                            "Use cobertura, coronhada [V], faca [2], pedras [G], barris e a alavanca do teto rachado.";
            room.line = "Uma horda inteira... Calma, John. Você já fez isso antes.";
            room.clearedObjective = "A passagem para cima está aberta. Siga para o norte.";
            room.clearedLine = "Consegui! Sinto ar mais fresco vindo de cima.";
            room.skillOnClear = "horda";
            room.spawnDelay = 1.2f;
            room.spawnInterval = 0.45f;
            room.entranceGate = Gate("Grade_Sala1_Entrada", V(0f, 0f, -0.5f), true);
            room.closeEntrance = true;
            room.gatesOnClear = new SignalReceiver[] { Gate("Grade_Sala1_Saida", V(0f, 0f, 34.5f), false) };
            room.attackPoints = Points("PontosDeTiro", room.transform,
                P(-11.5f, 28f, 180f, 1.8f), P(-14f, 28.5f, 180f, 1.8f), P(-12.5f, 32.5f, 180f, 1.8f), P(-14.5f, 31f, 180f, 1.8f),
                P(11.5f, 28f, 180f, 1.8f), P(14f, 28.5f, 180f, 1.8f), P(12.5f, 32.5f, 180f, 1.8f), P(14.5f, 31f, 180f, 1.8f),
                P(-3f, 32.5f), P(3f, 32.5f));
            room.groups = new[]
            {
                Group("Esqueletos com faca", new[] { "Esqueleto_Faca", "Esqueleto_Faca_Elmo" }, 5, true, room.transform,
                    P(-8f, 20f), P(8f, 20f), P(0f, 24f), P(-4f, 26f), P(4f, 26f), P(-10f, 13f), P(10f, 14f)),
                Group("Arqueiros", new[] { "Esqueleto_Arqueiro", "Esqueleto_Arqueiro_Capuz" }, 3, true, room.transform,
                    P(-13f, 30f, 180f, 1.8f), P(13f, 30f, 180f, 1.8f), P(-12f, 32.5f, 180f, 1.8f), P(12f, 32.5f, 180f, 1.8f)),
                Group("Brutamontes", new[] { "Esqueleto_Brutamontes", "Esqueleto_Brutamontes_Elmo" }, 2, false, room.transform,
                    P(-4f, 32.2f), P(4f, 32.2f), P(0f, 32.8f))
            };
            Baker("NavMesh_Sala1", roomGeometry, V(0f, 4f, 17f), V(36f, 10f, 40f), 0.4f, 1.9f);
        }

        // ================================================================== Sala 2

        /// <summary>
        /// Sala 2 — A Câmara da Transição (x −12..12, z 44..70, piso 2, teto 11): a rocha da caverna vira muro de
        /// tijolos, com raízes, musgo e engrenagens. O enigma combina tudo o que o Nível 1 ensinou:
        /// (1) queimar as vinhas do nicho oeste com a tocha acesa → (2) puxar a alavanca, que abre o depósito leste →
        /// (3) acender os dois braseiros (oeste e no depósito) para revelar os símbolos acima do portão (a tocha acesa
        /// também revela) → (4) empurrar o caixote do depósito até a placa, que energiza o mecanismo → (5) apertar os
        /// símbolos na ordem. O portão só fica aberto com o caixote sobre a placa. Segredo: vinhas no nicho norte.
        /// </summary>
        private static void BuildRoom2()
        {
            roomGeometry = Geo("Sala2_Transicao");
            const float Y = 2f;
            // Corredor da Sala 1 (sobe de 0 a 2 m).
            R("Parede", -2.75f, 35f, -1.75f, 44f, 0f, 8f, L5Palette.TransitionWall);
            R("Parede", 1.75f, 35f, 2.75f, 44f, 0f, 8f, L5Palette.TransitionWall);
            Ramp("Rampa", 0f, 36f, 43f, 3.5f, 0f, Y, L5Palette.TempleDark);
            R("Patamar", -1.75f, 43f, 1.75f, 44f, 1f, Y, L5Palette.TempleFloor, true);
            R("Teto", -2.75f, 35f, 2.75f, 44f, 6.5f, 7.5f, L5Palette.CaveCeiling);

            R("Chao", -18f, 44f, 18f, 75f, 1f, Y, L5Palette.TempleFloor, true);
            R("ParedeSul", -13f, 43f, -1.75f, 44f, Y, 11f, L5Palette.TransitionWall);
            R("ParedeSul", 1.75f, 43f, 13f, 44f, Y, 11f, L5Palette.TransitionWall);
            R("Verga", -1.75f, 43f, 1.75f, 44f, 6f, 11f, L5Palette.TransitionWall);
            R("ParedeOeste", -13f, 44f, -12f, 54f, Y, 11f, L5Palette.TransitionWall);
            R("ParedeOeste", -13f, 58f, -12f, 70f, Y, 11f, L5Palette.TransitionWall);
            R("Verga", -13f, 54f, -12f, 58f, 5.6f, 11f, L5Palette.MossBrick);
            R("ParedeLeste", 12f, 44f, 13f, 54.5f, Y, 11f, L5Palette.TransitionWall);
            R("ParedeLeste", 12f, 57.5f, 13f, 70f, Y, 11f, L5Palette.TransitionWall);
            R("Verga", 12f, 54.5f, 13f, 57.5f, 5.5f, 11f, L5Palette.MossBrick);
            R("ParedeNorte", -13f, 70f, -9.4f, 71f, Y, 11f, L5Palette.MossBrick);
            R("ParedeNorte", -6.6f, 70f, -1.5f, 71f, Y, 11f, L5Palette.MossBrick);
            R("ParedeNorte", 1.5f, 70f, 13f, 71f, Y, 11f, L5Palette.MossBrick);
            R("Verga", -9.4f, 70f, -6.6f, 71f, 4.6f, 11f, L5Palette.MossBrick);
            R("Verga", -1.5f, 70f, 1.5f, 71f, 5.5f, 11f, L5Palette.MossBrick);
            R("Teto", -13f, 43f, 13f, 71f, 11f, 12f, L5Palette.TransitionWall);
            // Faixas de pedra trabalhada (a arquitetura começa a aparecer por cima da rocha).
            R("Faixa", -12f, 44.05f, 12f, 44.3f, 7.2f, 7.6f, L5Palette.CarvedBand, false, false);
            R("Faixa", -12f, 69.7f, 12f, 69.95f, 7.6f, 8f, L5Palette.CarvedBand, false, false);
            // Nicho oeste (alavanca + braseiro), depósito leste (caixote + braseiro) e nicho secreto norte.
            R("Nicho", -18f, 51f, -17f, 61f, Y, 6.5f, L5Palette.TransitionWall);
            R("Nicho", -17f, 51f, -13f, 52f, Y, 6.5f, L5Palette.TransitionWall);
            R("Nicho", -17f, 60f, -13f, 61f, Y, 6.5f, L5Palette.TransitionWall);
            R("TetoDoNicho", -17f, 52f, -13f, 60f, 6f, 7f, L5Palette.CaveCeiling);
            R("Deposito", 17f, 51f, 18f, 61f, Y, 6.5f, L5Palette.TransitionWall);
            R("Deposito", 13f, 51f, 17f, 52f, Y, 6.5f, L5Palette.TransitionWall);
            R("Deposito", 13f, 60f, 17f, 61f, Y, 6.5f, L5Palette.TransitionWall);
            R("TetoDoDeposito", 13f, 52f, 17f, 60f, 6f, 7f, L5Palette.CaveCeiling);
            R("NichoSecreto", -10.4f, 71f, -9.4f, 74.5f, Y, 4.8f, L5Palette.MossBrick);
            R("NichoSecreto", -6.6f, 71f, -5.6f, 74.5f, Y, 4.8f, L5Palette.MossBrick);
            R("NichoSecreto", -9.4f, 73.5f, -6.6f, 74.5f, Y, 4.8f, L5Palette.MossBrick);
            R("TetoDoNichoSecreto", -10.4f, 71f, -5.6f, 74.5f, 4.6f, 5.6f, L5Palette.MossBrick);
            // Corredor para a Sala 3 (sobe de 2 a 4 m).
            R("Parede", -2.75f, 71f, -1.75f, 80f, Y, 10f, L5Palette.TempleDark);
            R("Parede", 1.75f, 71f, 2.75f, 80f, Y, 10f, L5Palette.TempleDark);
            R("Patamar", -1.75f, 71f, 1.75f, 72f, 1f, Y, L5Palette.TempleFloor, true);
            Ramp("Rampa", 0f, 72f, 79f, 3.5f, Y, 4f, L5Palette.TempleFloor);
            R("Teto", -2.75f, 71f, 2.75f, 80f, 8.5f, 9.5f, L5Palette.TempleDark);

            RoomEntry(2, V(0f, Y + 1.5f, 44.6f), V(3.5f, 3f, 1f), V(0f, Y + 0.05f, 45.6f), 0f,
                "Sala 2 — A Câmara da Transição", "Abra o portão norte: fogo, peso, luz e memória.",
                "A tocha acesa [F] queima vinhas [E], acende braseiros [E] e revela símbolos escondidos.",
                "Vinhas, uma placa, símbolos... os antigos juntaram todos os truques aqui.", "");

            // Portões e mecanismos.
            StoneDoor gate = Door("Portao_Norte", V(0f, Y, 70.5f), 0f);
            gate.requiredSignals = 2;
            gate.latch = false;
            StoneDoor depot = Door("Porta_do_Deposito", V(12.5f, Y, 56f), 90f);
            depot.requiredSignals = 1;
            depot.latch = true;

            GameObject vines = Place("Vinhas_Queimaveis", V(-12.5f, Y, 56f), 90f);
            BurnableVines bv = vines != null ? vines.GetComponent<BurnableVines>() : null;
            if (bv != null)
            {
                bv.skillOnBurn = "fogo";
                bv.lineOnBurn = "Queimou! Tem uma alavanca e um braseiro escondidos aqui.";
            }
            GameObject leverGo = Place("Alavanca", V(-15.7f, Y, 56f), 90f);
            Lever lever = leverGo != null ? leverGo.GetComponent<Lever>() : null;
            if (lever != null)
            {
                lever.targets = new SignalReceiver[] { depot };
                lever.lineOnUse = "A porta do depósito, do outro lado, se abriu!";
            }
            GameObject crate = Place("Caixote_Empurravel", V(15f, Y + 0.02f, 56f), 0f);
            if (crate != null) crate.GetComponent<PushableCrate>().roomIndex = 2;

            SymbolSequencePuzzle puzzle = SymbolPuzzle("MecanismoDoPortao", Y, 70f, 64f, 4.8f, gate,
                "O portão se abriu! E o ar está mais quente... e claro.", 1);
            puzzle.skillOnSolve = "enigma_final";
            puzzle.latch = false;
            puzzle.unpoweredMessage = "O mecanismo está sem energia. Algo pesado precisa ficar sobre a placa.";
            GameObject plate = Place("Placa_de_Pressao", V(0f, Y, 56f), 0f);
            if (plate != null)
            {
                PressurePlate pp = plate.GetComponent<PressurePlate>();
                pp.targets = new SignalReceiver[] { puzzle, gate };
                pp.lineOnPress = "O caixote energizou o mecanismo dos símbolos.";
            }
            TorchRevealable mural = puzzle.transform.Find("MuralDeSimbolos").GetComponent<TorchRevealable>();
            mural.skillOnReveal = "luz";
            Brazier b1 = Brazier(V(-15.4f, Y, 58.8f), mural);
            Brazier b2 = Brazier(V(16f, Y, 58.8f), mural);
            b1.firstTimeTip = "Braseiros acendem com a tocha acesa [F] + [E]. Os dois juntos revelam os símbolos.";
            b2.firstTimeTip = b1.firstTimeTip;

            // Marcas ocultas (só aparecem com a luz da tocha): apontam o fogo e o depósito.
            Place("Marca_Oculta", V(-11.97f, Y + 2.3f, 51.5f), 90f);
            Place("Marca_Oculta", V(11.97f, Y + 2.3f, 60.5f), -90f);
            Place("Marca_Oculta", V(-8f, Y + 1.7f, 73.48f), 180f);

            // Segredo: vinhas no nicho norte com a Coroa de Añang.
            GameObject secret = Place("Vinhas_Queimaveis_Estreitas", V(-8f, Y, 70.5f), 0f);
            BurnableVines sv = secret != null ? secret.GetComponent<BurnableVines>() : null;
            if (sv != null) sv.lineOnBurn = "Um nicho escondido atrás das vinhas!";
            Place("Coroa_de_Anang", V(-8f, Y, 72.6f), 0f);
            Place("Velas", V(-9f, Y, 73f), 0f);
            Place("Velas", V(-7f, Y, 73f), 0f);

            GameObject tablet = Place("Tabua_de_Habilidade", V(-4f, Y, 46.2f), 180f);
            SkillTablet st = tablet != null ? tablet.GetComponent<SkillTablet>() : null;
            if (st != null)
            {
                st.title = "Inscrição: O Caminho da Luz";
                st.text = "\"O fogo abre o que a planta fechou. O peso desperta o que dorme. A luz mostra o que se esconde. " +
                          "E só a memória dos símbolos, da esquerda para a direita, abre o portão do alto.\"";
            }

            // Transição visual: rocha + tijolo, raízes, musgo, engrenagens e a estátua de Añang.
            Place("Engrenagem_Antiga", V(-3.4f, Y, 69.6f), 0f);
            Place("Engrenagem_Antiga", V(3.4f, Y, 69.6f), 0f);
            Static(Place("Estatua_de_Anang", V(-9.5f, Y, 64.5f), 90f));
            Static(Place("Bloco_Rachado_com_Raizes", V(-9.5f, Y, 47f), 15f));
            Static(Place("Bloco_Rachado_com_Raizes", V(9.5f, Y, 47.5f), -20f));
            Static(Place("Bloco_Rachado_com_Raizes", V(9.5f, Y, 66.5f), 180f));
            Static(Place("Pilar_Quebrado", V(-6.5f, Y, 61.5f), 30f));
            Place("Degraus_Quebrados", V(6.5f, Y, 66f), 180f);
            Place("Raizes_Penduradas", V(-5f, 11f, 50f), 0f);
            Place("Raizes_Penduradas", V(6f, 11f, 62f), 60f);
            Place("Raizes_Penduradas", V(2f, 11f, 47f), 20f);
            Place("Raizes_Verdes_Pendentes", V(-10f, 11f, 61f), 0f);
            Place("Trepadeira_de_Parede", V(-7f, Y, 44.05f), 0f);
            Place("Trepadeira_de_Parede", V(7f, Y + 1f, 69.95f), 180f);
            Place("Musgo", V(-3f, Y, 52f), 0f);
            Place("Musgo", V(5f, Y, 63f), 40f);
            Place("Cristal_Rosado", V(10.6f, Y, 69f), 0f);
            Place("Relevo_na_Parede", V(-11.95f, Y + 2f, 66f), 90f);
            Place("Tocha_de_Parede", V(-11.95f, Y + 2.6f, 48f), 90f);
            Place("Tocha_de_Parede", V(11.95f, Y + 2.6f, 50f), -90f);
            Place("Tocha_de_Parede", V(11.95f, Y + 2.6f, 64f), -90f);
            Place("Tocha_de_Parede", V(-11.95f, Y + 2.6f, 60.5f), 90f);
            Place("Lanterna_Pendurada", V(0f, 11f, 52f), 0f);
            Place("Coracao", V(10f, Y, 45.8f), 0f);
            Place("FX4_Poeira_no_Ar", V(0f, 5f, 57f), 0f);
            Place("FX2_Gotas", V(-6f, 10.9f, 66f), 0f);
            AreaLight("LuzDeArea_Transicao", V(0f, 10.5f, 57f), V(90f, 0f, 0f), new Vector2(5f, 5f), new Color(0.8f, 0.7f, 0.55f), 0.9f);
            BakedFill("Preenchimento_Sala2", V(0f, 7f, 57f), 18f, 0.45f);
            Treasures("Tesouros_Sala2", 4, V(-15.5f, Y + 0.5f, 53.5f), V(15.5f, Y + 0.5f, 53.5f), V(-10f, Y + 0.5f, 52f), V(10f, Y + 0.5f, 60f), V(-5f, Y + 0.5f, 67f), V(5f, Y + 0.5f, 49f));
        }

        /// <summary>
        /// Braseiro do Nível 1 que exige a tocha acesa e, ao acender, manda sinal ao mural.
        /// </summary>
        /// <param name="pos">Posição.</param>
        /// <param name="target">Mural que ele revela.</param>
        /// <returns>O braseiro.</returns>
        private static Brazier Brazier(Vector3 pos, SignalReceiver target)
        {
            GameObject go = Place("Braseiro", pos, 0f);
            Brazier b = go.GetComponent<Brazier>();
            b.requireLitTorch = true;
            b.targets = new[] { target };
            return b;
        }

        /// <summary>
        /// Enigma de símbolos (mesmas peças do Nível 1): quatro botões em fila e o mural de molduras acima do portão,
        /// revelado por dois braseiros (ou pela tocha acesa). A ordem é sorteada a cada partida.
        /// </summary>
        /// <param name="name">Nome.</param>
        /// <param name="y">Altura do piso.</param>
        /// <param name="wallZ">Z da face interna da parede norte.</param>
        /// <param name="buttonsZ">Z da fila de botões.</param>
        /// <param name="muralHeight">Altura do mural acima do piso.</param>
        /// <param name="door">Portão aberto pela solução.</param>
        /// <param name="line">Fala ao resolver.</param>
        /// <param name="requiredPower">Sinais de energia necessários (0 = sempre ativo).</param>
        /// <returns>O enigma.</returns>
        private static SymbolSequencePuzzle SymbolPuzzle(string name, float y, float wallZ, float buttonsZ, float muralHeight, StoneDoor door, string line, int requiredPower)
        {
            Transform prev = currentParent;
            GameObject go = new GameObject(name);
            go.transform.SetParent(currentParent, false);
            go.transform.position = V(0f, y, buttonsZ);
            currentParent = go.transform;

            SymbolSequencePuzzle puzzle = go.AddComponent<SymbolSequencePuzzle>();
            int n = TextureFactory.GlyphNames.Length;
            puzzle.glyphMaterials = new Material[n];
            puzzle.glyphLitMaterials = new Material[n];
            for (int i = 0; i < n; i++)
            {
                puzzle.glyphMaterials[i] = AssetDatabase.LoadAssetAtPath<Material>(BuilderCore.MaterialsPath + "/mat_glyph_" + i + ".mat");
                puzzle.glyphLitMaterials[i] = AssetDatabase.LoadAssetAtPath<Material>(BuilderCore.MaterialsPath + "/mat_glyph_lit_" + i + ".mat");
            }
            puzzle.sequenceLength = 4;
            puzzle.randomize = true;
            puzzle.requiredSignals = requiredPower;
            puzzle.latch = true;
            puzzle.targets = new SignalReceiver[] { door };
            puzzle.lineOnSolve = line;

            float[] xs = { -3f, -1f, 1f, 3f };
            SymbolButton[] buttons = new SymbolButton[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject b = Place("Botao_de_Simbolo", V(xs[i], y, buttonsZ), 180f);
                b.name = "Botao_" + (i + 1);
                buttons[i] = b.GetComponent<SymbolButton>();
            }
            puzzle.buttons = buttons;

            GameObject mural = new GameObject("MuralDeSimbolos");
            mural.transform.SetParent(go.transform, false);
            mural.transform.position = V(0f, y + muralHeight, wallZ - 0.5f);
            currentParent = mural.transform;
            Renderer[] faces = new Renderer[4];
            float[] mx = { -2.175f, -0.725f, 0.725f, 2.175f };
            for (int i = 0; i < 4; i++)
            {
                GameObject f = Place("Moldura_de_Simbolo", V(mx[i], y + muralHeight, wallZ - 0.02f), 180f);
                f.name = "Moldura_" + (i + 1);
                faces[i] = f.transform.Find("Face").GetComponent<Renderer>();
            }
            puzzle.displaySlots = faces;
            TorchRevealable reveal = mural.AddComponent<TorchRevealable>();
            reveal.targets = faces;
            reveal.requiredSignals = 2;
            reveal.latch = true;

            currentParent = prev;
            return puzzle;
        }

        // ================================================================== Sala 3

        /// <summary>
        /// Sala 3 — O Salão dos Guardiões (x −14..14, z 80..116, piso 4, teto 11): templo construído, mais iluminado,
        /// com pilares entalhados, caixotes, muretas e uma estátua central. Dois guardiões (os ogros do Nível 4) patrulham:
        /// Morg vai e volta atravessando o salão; Brann (com lampião) dá voltas na estátua. Caminhos alternativos: a
        /// galeria baixa do leste (só agachado) e a faixa de sombra do oeste. Nichos seguros, samambaias, cacos que fazem
        /// barulho e chamas que podem ser apagadas. Artefato no nicho nordeste.
        /// </summary>
        private static void BuildRoom3()
        {
            roomGeometry = Geo("Sala3_Templo");
            const float Y = 4f;
            R("Chao", -19f, 79f, 19f, 120f, 3f, Y, L5Palette.TempleFloor, true);
            R("ParedeSul", -17f, 79f, -1.75f, 80f, Y, 11f, L5Palette.TempleStone);
            R("ParedeSul", 1.75f, 79f, 17f, 80f, Y, 11f, L5Palette.TempleStone);
            R("Verga", -1.75f, 79f, 1.75f, 80f, 8f, 11f, L5Palette.TempleStone);
            // Oeste com o nicho baixo (z 90..94).
            R("ParedeOeste", -17f, 80f, -14f, 90f, Y, 11f, L5Palette.TempleStone);
            R("ParedeOeste", -17f, 94f, -14f, 116f, Y, 11f, L5Palette.TempleStone);
            R("FundoDoNicho", -17f, 90f, -16.8f, 94f, Y, 11f, L5Palette.TempleDark);
            R("TetoDoNicho", -16.8f, 90f, -14f, 94f, 5.6f, 11f, L5Palette.TempleDark);
            // Leste com a galeria baixa (entradas em z 84..86,4 e 104..106,4; teto 1,35 m).
            R("ParedeLeste", 14f, 80f, 15f, 84f, Y, 11f, L5Palette.TempleStone);
            R("ParedeLeste", 14f, 86.4f, 15f, 104f, Y, 11f, L5Palette.TempleStone);
            R("ParedeLeste", 14f, 106.4f, 15f, 116f, Y, 11f, L5Palette.TempleStone);
            R("Verga", 14f, 84f, 15f, 86.4f, 5.35f, 11f, L5Palette.TempleDark);
            R("Verga", 14f, 104f, 15f, 106.4f, 5.35f, 11f, L5Palette.TempleDark);
            R("TetoDaGaleria", 15f, 84f, 17.4f, 106.4f, 5.35f, 6.35f, L5Palette.TempleDark);
            R("ParedeDaGaleria", 17.4f, 83f, 18.4f, 107.4f, Y, 6.35f, L5Palette.TempleStone);
            R("ParedeDaGaleria", 15f, 83f, 17.4f, 84f, Y, 6.35f, L5Palette.TempleStone);
            R("ParedeDaGaleria", 15f, 106.4f, 17.4f, 107.4f, Y, 6.35f, L5Palette.TempleStone);
            // Norte: saída (x −10,75..−7,25) e nicho nordeste (x 9..13, teto 1,6 m).
            R("ParedeNorte", -17f, 116f, -10.75f, 117f, Y, 11f, L5Palette.TempleStone);
            R("ParedeNorte", -7.25f, 116f, 9f, 117f, Y, 11f, L5Palette.TempleStone);
            R("ParedeNorte", 13f, 116f, 17f, 117f, Y, 11f, L5Palette.TempleStone);
            R("Verga", -10.75f, 116f, -7.25f, 117f, 8f, 11f, L5Palette.TempleStone);
            R("TetoDoNicho", 9f, 116f, 13f, 119.8f, 5.6f, 11f, L5Palette.TempleDark);
            R("FundoDoNicho", 9f, 118.8f, 13f, 119.8f, Y, 5.6f, L5Palette.TempleDark);
            R("LadoDoNicho", 8f, 117f, 9f, 119.8f, Y, 5.6f, L5Palette.TempleDark);
            R("LadoDoNicho", 13f, 117f, 14f, 119.8f, Y, 5.6f, L5Palette.TempleDark);
            R("Teto", -17f, 79f, 17f, 117f, 11f, 12f, L5Palette.TempleDark);
            R("Faixa", -14f, 80.05f, 14f, 80.3f, 7f, 7.5f, L5Palette.CarvedBand, false, false);
            R("Faixa", -13.95f, 80f, -13.7f, 116f, 7f, 7.5f, L5Palette.CarvedBand, false, false);
            R("Faixa", 13.7f, 80f, 13.95f, 116f, 7f, 7.5f, L5Palette.CarvedBand, false, false);
            // Corredor para a Sala 4 (sobe de 4 a 6 m).
            R("Parede", -11.75f, 117f, -10.75f, 125f, Y, 11.5f, L5Palette.TempleStone);
            R("Parede", -7.25f, 117f, -6.25f, 125f, Y, 11.5f, L5Palette.TempleStone);
            R("Patamar", -10.75f, 117f, -7.25f, 118f, 3f, Y, L5Palette.TempleFloor, true);
            Ramp("Rampa", -9f, 118f, 124f, 3.5f, Y, 6f, L5Palette.TempleFloor);
            R("Patamar", -10.75f, 124f, -7.25f, 125f, 5f, 6f, L5Palette.Grass, true);
            R("Teto", -11.75f, 117f, -6.25f, 125f, 10f, 11f, L5Palette.TempleDark);

            // Coberturas (fora dos trajetos dos guardiões).
            foreach (Vector3 p in new[] { V(-7f, Y, 86f), V(7f, Y, 86f), V(-7f, Y, 92f), V(7f, Y, 92f), V(-9.5f, Y, 104f), V(9.5f, Y, 104f), V(-9.5f, Y, 110f), V(9.5f, Y, 110f) })
                Static(Place("Pilar_Entalhado", p, 0f));
            Static(Place("Pilha_de_Caixotes_do_Templo", V(11.3f, Y, 113.4f), 0f));
            Static(Place("Caixote_do_Templo", V(-12f, Y, 104f), 10f));
            Static(Place("Caixote_do_Templo", V(-12.3f, Y, 108.4f), 25f));
            Static(Place("Caixote_do_Templo", V(3.8f, Y, 88.5f), 0f));
            Static(Place("Mureta_Entalhada", V(-3.5f, Y, 88.5f), 0f));
            Static(Place("Mureta_Entalhada", V(11f, Y, 93f), 90f));
            Static(Place("Coluna_Tombada", V(-10f, Y, 93f), 0f));
            Static(Place("Estatua_de_Anang", V(0f, Y, 106f), 180f));
            Static(Place("Altar_do_Sol", V(0f, Y, 103.2f), 180f));
            Static(Place("Vaso_Cerimonial", V(-2f, Y, 108.6f), 0f));
            Static(Place("Vaso_Cerimonial", V(2f, Y, 108.6f), 0f));
            Static(Place("Arco_do_Templo", V(0f, Y, 80.8f), 0f));
            // Esconderijos, chão barulhento, chamas que apagam e pedras de distração.
            Static(Place("Vaso_com_Samambaia", V(-12.6f, Y, 85.5f), 0f));
            Static(Place("Vaso_com_Samambaia", V(12.6f, Y, 100.8f), 40f));
            Static(Place("Vaso_com_Samambaia", V(-3f, Y, 114.2f), 0f));
            Static(Place("Vaso_com_Samambaia", V(5f, Y, 114.3f), 70f));
            Place("Cacos_de_Ceramica", V(-7.9f, Y, 112.6f), 0f);   // deixa uma faixa silenciosa a oeste da saída
            Place("Cacos_de_Ceramica", V(2f, Y, 95.6f), 40f);
            Place("Cascalho_Solto", V(12.3f, Y, 108.6f), 0f);
            Extinguishable("Tocha_dos_Ogros", V(-13.95f, Y + 1.8f, 100f), 90f);
            Extinguishable("Tocha_dos_Ogros", V(13.95f, Y + 1.8f, 90f), -90f);
            Extinguishable("Tocha_dos_Ogros", V(-4f, Y + 1.8f, 115.95f), 180f);
            Extinguishable("Braseiro_dos_Ogros", V(-12.4f, Y, 114.4f), 0f);
            Pile(V(-6f, Y, 82f), 3, "Pedras [G] fazem barulho onde caem: o guardião vai investigar lá.");
            Pile(V(6.5f, Y, 82.5f), 3, "Pedras [G] fazem barulho onde caem: o guardião vai investigar lá.");
            Place("Disco_Solar", V(11f, Y, 118f), 0f);
            Place("Vaso_Cerimonial", V(12.4f, Y, 118.3f), 0f);

            // Luz mais clara (lampadários, raios de sol), sombras e decoração do templo.
            Place("Lampadario_do_Templo", V(-3.2f, Y, 81.5f), 0f);
            Place("Lampadario_do_Templo", V(3.2f, Y, 81.5f), 0f);
            Place("Feixe_de_Sol", V(8f, 11f, 88f), 0f);
            Place("Feixe_de_Sol", V(-4f, 11f, 98f), 0f);
            Shadow("Sombra_Oeste", V(-14f, Y, 99f), V(-8f, Y + 3f, 116f), 0.5f);
            Shadow("Sombra_Galeria", V(14f, Y, 84f), V(17.4f, Y + 1.35f, 106.4f), 0.4f);
            Safe("Nicho_Oeste", V(-16.8f, Y, 90f), V(-14.1f, Y + 1.6f, 94f), "Nicho baixo");
            Safe("Galeria_Leste", V(14.2f, Y, 84f), V(17.4f, Y + 1.35f, 106.4f), "Galeria baixa");
            Safe("Nicho_Nordeste", V(9f, Y, 117.2f), V(13f, Y + 1.6f, 118.8f), "Nicho baixo");
            Place("Parede_do_Templo", V(-8f, Y, 80.35f), 0f);
            Place("Parede_do_Templo", V(8f, Y, 80.35f), 0f);
            Place("Estandarte_do_Sol", V(-13.95f, 10.6f, 88f), 90f);
            Place("Estandarte_do_Sol", V(13.95f, 10.6f, 98f), -90f);
            Place("Estandarte_do_Sol", V(-5f, 10.6f, 115.95f), 180f);
            Place("Mural_da_Fuga", V(3f, Y + 3.6f, 115.9f), 180f);
            Place("Tapete_Rasgado", V(0f, Y, 90f), 0f);
            Place("Velas", V(0.6f, Y + 1f, 103.2f), 0f);
            Place("Teia_de_Aranha", V(-13.8f, 10.8f, 80.2f), 0f);
            Place("Raizes_Penduradas", V(8f, 11f, 100f), 0f);
            Place("Raizes_Penduradas", V(-10f, 11f, 85f), 40f);
            Place("FX5_Poeira_do_Templo", V(0f, 7f, 92f), 0f);
            Place("FX5_Poeira_do_Templo", V(0f, 7f, 108f), 0f);
            AreaLight("LuzDeArea_Templo", V(0f, 10.5f, 98f), V(90f, 0f, 0f), new Vector2(6f, 10f), new Color(1f, 0.85f, 0.6f), 1f);
            BakedFill("Preenchimento_Sala3", V(0f, 8f, 98f), 22f, 0.5f);
            Treasures("Tesouros_Sala3", 4, V(-15.4f, Y + 0.5f, 92f), V(16.2f, Y + 0.5f, 95f), V(-12.5f, Y + 0.5f, 96f), V(12.5f, Y + 0.5f, 84f), V(-6f, Y + 0.5f, 114.5f), V(9f, Y + 0.5f, 82f));

            BuildGuardians();
            Baker("NavMesh_Sala3", roomGeometry, V(0f, 7.5f, 99f), V(34f, 8f, 42f), 0.65f, 3f);
        }

        /// <summary>
        /// Trajetos e os dois guardiões (ogros do Nível 4, mesma IA de percepção e estados), o trecho de furtividade
        /// (checkpoint e ogros ligados ao entrar) e a saída da infiltração.
        /// </summary>
        private static void BuildGuardians()
        {
            Transform group = new GameObject("Patrulhas").transform;
            group.SetParent(currentParent, false);
            Route(group, "Rota_Morg", PatrolRoute.Mode.PingPong,
                new[] { V(-11f, 4f, 98f), V(0f, 4f, 98f), V(11f, 4f, 98f) },
                new[] { V(1f, 0, -0.3f), V(0f, 0, -1f), V(-1f, 0, -0.3f) },
                new[] { 3f, 1.5f, 3f });
            Route(group, "Rota_Brann", PatrolRoute.Mode.Loop,
                new[] { V(-6f, 4f, 101f), V(6f, 4f, 101f), V(6f, 4f, 111f), V(-6f, 4f, 111f) },
                new[] { V(-1f, 0, -1f), V(1f, 0, -1f), V(1f, 0, 1f), V(-1f, 0, 1f) },
                new[] { 1.5f, 1.5f, 1.5f, 1.5f });

            Transform ogres = new GameObject("Guardioes").transform;
            ogres.SetParent(currentParent, false);
            OgreAI morg = SpawnOgre("Ogro_Morg", ogres, routes["Rota_Morg"], 0);
            OgreAI brann = SpawnOgre("Ogro_Brann", ogres, routes["Rota_Brann"], 0);

            GameObject go = new GameObject("Trecho_Sala3_Templo");
            go.transform.SetParent(currentParent, false);
            go.transform.position = V(0f, 5.5f, 79.4f);
            go.layer = 2;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = V(3.4f, 3f, 1.2f);
            GameObject rp = new GameObject("PontoDeRetorno");
            rp.transform.SetParent(go.transform, false);
            rp.transform.position = V(0f, 4.05f, 81.4f);
            templeSector = go.AddComponent<StealthSector>();
            templeSector.sectorIndex = 3;
            templeSector.title = LevelTitle;
            templeSector.subtitle = "Sala 3 — O Salão dos Guardiões";
            templeSector.objective = "Atravesse o templo até a saída noroeste sem ser visto.";
            templeSector.tutorial = "Dois guardiões patrulham. Agache [C], apague a tocha [F] e use pilares, caixotes e samambaias.\n" +
                                    "A galeria baixa do leste e os nichos são seguros. Cacos no chão fazem barulho; um tiro atrai todos.";
            templeSector.line = "Gigantes... aqui também. Desta vez, sem fazer barulho.";
            templeSector.respawnPoint = rp.transform;
            List<StealthSector.OgreAssignment> list = new List<StealthSector.OgreAssignment>();
            if (morg != null) list.Add(new StealthSector.OgreAssignment { ogre = morg, route = routes["Rota_Morg"], startPoint = 0 });
            if (brann != null) list.Add(new StealthSector.OgreAssignment { ogre = brann, route = routes["Rota_Brann"], startPoint = 0 });
            templeSector.ogres = list.ToArray();
            templeSector.dormant = new OgreAI[0];

            GameObject exit = new GameObject("Saida_Infiltracao");
            exit.transform.SetParent(currentParent, false);
            exit.transform.position = V(-9f, 5.5f, 120f);
            exit.layer = 2;
            BoxCollider ec = exit.AddComponent<BoxCollider>();
            ec.isTrigger = true;
            ec.size = V(3.4f, 3f, 1.2f);
            InfiltrationExit ie = exit.AddComponent<InfiltrationExit>();
            ie.sector = templeSector;
        }

        /// <summary>
        /// Cria um trajeto de patrulha (pontos filhos olhando para a direção de cada pausa).
        /// </summary>
        private static void Route(Transform parent, string name, PatrolRoute.Mode mode, Vector3[] points, Vector3[] facings, float[] waits)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            PatrolRoute r = go.AddComponent<PatrolRoute>();
            r.mode = mode;
            r.waitTimes = waits;
            r.points = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                GameObject p = new GameObject("Ponto_" + (i + 1));
                p.transform.SetParent(go.transform, false);
                p.transform.position = points[i];
                p.transform.rotation = Quaternion.LookRotation(facings[i].normalized, Vector3.up);
                r.points[i] = p.transform;
            }
            routes[name] = r;
        }

        /// <summary>
        /// Instancia um guardião (ogro do Nível 4), desligado até John entrar no salão.
        /// </summary>
        /// <param name="id">Prefab.</param>
        /// <param name="parent">Grupo.</param>
        /// <param name="route">Trajeto.</param>
        /// <param name="start">Ponto inicial.</param>
        /// <returns>O ogro (ou nulo).</returns>
        private static OgreAI SpawnOgre(string id, Transform parent, PatrolRoute route, int start)
        {
            GameObject prefab = L5Core.Find(id);
            if (prefab == null) { Debug.LogError("[Treasure Hunter] Prefab não encontrado: " + id); return null; }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = route.Point(start);
            go.transform.rotation = route.Facing(start);
            OgreAI ai = go.GetComponent<OgreAI>();
            ai.route = route;
            ai.startPoint = start;
            ai.displayName = "Guardião " + ai.displayName;
            go.SetActive(false);
            return ai;
        }

        // ================================================================== Sala 4

        /// <summary>
        /// Sala 4 — A Subida para a Luz (x −18..18, z 125..184): um poço aberto para o céu, com o fundo no vazio.
        /// O percurso sobe de 6 a 21,5 m misturando elementos naturais (torrões de terra, toco, ponte de raiz, galhos,
        /// cristais) e da masmorra (torre, muro, plataforma do templo, caixote, plataformas frágeis e móvel). Duas pedras
        /// de checkpoint fixas, marcas do totem nas superfícies estratégicas e, no topo, a porta de luz branca.
        /// </summary>
        private static void BuildRoom4()
        {
            roomGeometry = Geo("Sala4_Subida");
            R("ParedeSul", -20f, 124f, -10.75f, 125f, -10f, 34f, L5Palette.TransitionWall);
            R("ParedeSul", -7.25f, 124f, 20f, 125f, -10f, 34f, L5Palette.TransitionWall);
            R("Verga", -10.75f, 124f, -7.25f, 125f, 10f, 34f, L5Palette.TransitionWall);
            R("Base", -10.75f, 124f, -7.25f, 125f, -10f, 5f, L5Palette.TransitionWall);
            foreach (bool upper in new[] { false, true })
            {
                float y0 = upper ? 14f : -10f, y1 = upper ? 34f : 14f;
                Material m = upper ? L5Palette.Soil : L5Palette.TransitionWall;
                R("ParedeOeste", -20f, 125f, -18f, 186f, y0, y1, m);
                R("ParedeLeste", 18f, 125f, 20f, 186f, y0, y1, m);
                R("ParedeNorte", -18f, 184f, 18f, 186f, y0, y1, m);
            }
            // Patamar de entrada (topo 6) e patamar da saída (topo 21,5) junto à parede leste.
            R("Entrada", -13f, 125f, -5f, 131f, 1f, 5.8f, L5Palette.Soil);
            R("Entrada", -13f, 125f, -5f, 131f, 5.8f, 6f, L5Palette.Grass, true);
            R("Saida", 11f, 160f, 18f, 169f, 16f, 21.3f, L5Palette.TempleStone);
            R("Saida", 11f, 160f, 18f, 169f, 21.3f, 21.5f, L5Palette.Grass, true);
            R("Ruina", -6f, 176.5f, 0f, 180.5f, 13f, 16.3f, L5Palette.TempleStone);
            R("Ruina", -6f, 176.5f, 0f, 180.5f, 16.3f, 16.5f, L5Palette.Moss, true);

            RoomEntry(4, V(-9f, 7.5f, 124.6f), V(3.5f, 3f, 1f), V(-9f, 6.05f, 127f), 0f,
                "Sala 4 — A Subida para a Luz", "Escale até a porta de luz no alto do poço.",
                "Corra [Shift] nos saltos longos e pule contra bordas altas para escalar.\n" +
                "Segure [T] perto dos saltos difíceis para colocar o totem: ao cair no vazio, você volta para ele.",
                "Luz do sol! A superfície está lá em cima!", "");

            // ---------------------------------------------------------- Trecho 1: natural
            PlaceTop("Torrao_de_Terra_P", V(-9f, 6.5f, 133.5f), 0f);
            PlaceTop("Toco_Plataforma", V(-5.5f, 7.5f, 136.5f), 0f);
            PlaceTop("Raiz_Ponte", V(0f, 8f, 138f), 90f);
            PlaceTop("Pilar_de_Cristal", V(6f, 9f, 140f), 0f);
            PlaceTop("Torrao_de_Terra_G", V(6.5f, 9.5f, 145f), 0f);
            Checkpoint(V(7.8f, 9.5f, 146f), "Descanso das Raízes");

            // ---------------------------------------------------------- Trecho 2: misto (frágeis, galho, torre, móvel, muro)
            PlaceTop("Plataforma_Fragil", V(6.5f, 10f, 149.5f), 0f);
            PlaceTop("Plataforma_Fragil", V(3f, 10.5f, 152.5f), 0f);
            PlaceTop("Galho_Grosso", V(0f, 11.5f, 156f), 0f);
            Place("Raizes_Verdes_Pendentes", V(0.5f, 10.9f, 156f), 0f);
            PlaceTop("Torre_da_Masmorra", V(-4.2f, 13.5f, 156f), 0f);
            Place("Marca_do_Totem", V(-4.2f, 13.5f, 156f), 0f);
            GameObject mover = PlaceTop("Plataforma_Movel", V(-8.2f, 13.5f, 155.5f), 0f);
            MovingPlatform mp = mover != null ? mover.GetComponent<MovingPlatform>() : null;
            if (mp != null)
            {
                mp.offset = V(0f, 0f, 7f);
                mp.speed = 1.4f;
                mp.waitTime = 1f;
            }
            PlaceTop("Muro_da_Masmorra", V(-8.2f, 15f, 167.5f), 0f);
            PlaceTop("Plataforma_do_Templo", V(-8.2f, 15.5f, 173f), 0f);
            Checkpoint(V(-9f, 15.5f, 173.7f), "Ruínas do Templo");

            // ---------------------------------------------------------- Trecho 3: subida final
            Place("Marca_do_Totem", V(-3.8f, 16.5f, 178.4f), 0f);
            Static(Place("Caixote_do_Templo", V(-0.9f, 16.5f, 179.6f), 0f));
            PlaceTop("Galho_Grosso", V(3.4f, 18.5f, 178.5f), 0f);
            PlaceTop("Galho_Grosso", V(7.2f, 19.5f, 175.5f), 90f);
            PlaceTop("Pilar_de_Cristal_Fino", V(10.2f, 20.5f, 171.5f), 0f);
            // Segredo: galho alto com o Cetro do Líder (salto correndo).
            PlaceTop("Galho_Grosso", V(12.5f, 20.5f, 178f), 0f);
            Place("Cetro_do_Lider", V(13.4f, 20.5f, 178f), 0f);

            // Porta de luz (saída da masmorra) no patamar do topo.
            GameObject door = Place("Porta_da_Luz", V(17.4f, 21.5f, 164.5f), -90f);
            exitDoor = door != null ? door.GetComponent<ExitLightDoor>() : null;
            Section("Quase_La", V(14f, 22.7f, 164.5f), V(6f, 2.4f, 8f), "", "", "Atravesse a porta de luz [E].", "",
                "Essa luz... não é outra armadilha. É o céu.", "");
            Section("Totem", V(-4.2f, 14.6f, 156f), V(3f, 2f, 3f), "", "", "", "",
                "Um anel verde: chão firme para o totem [T]. Bom lugar antes do muro.", "");

            // Vazio (cair leva ao último checkpoint: início, pedras ou o totem).
            GameObject voidGo = new GameObject("Vazio");
            voidGo.transform.SetParent(currentParent, false);
            voidGo.transform.position = V(0f, -6f, 155f);
            BoxCollider vc = voidGo.AddComponent<BoxCollider>();
            vc.isTrigger = true;
            vc.size = V(40f, 6f, 64f);
            voidGo.layer = 2;
            VoidZone vz = voidGo.AddComponent<VoidZone>();
            vz.respawnEffects = L5Core.FindAll("FX3_Reaparecimento", "FX3_Poeira_de_Pouso");
            Place("Fundo_do_Abismo", V(0f, -14f, 155f), 0f);
            Place("FX3_Nevoa_do_Abismo", V(0f, -3f, 140f), 0f);
            Place("FX3_Nevoa_do_Abismo", V(0f, -3f, 168f), 0f);

            DecorateSurface();
        }

        /// <summary>
        /// Vegetação, raízes, árvores na borda do poço, raios de sol, partículas e elementos naturais e artificiais
        /// da última sala (só decoração; não altera os saltos).
        /// </summary>
        private static void DecorateSurface()
        {
            Transform prev = currentParent;
            GameObject deco = new GameObject("Decoracao");
            deco.transform.SetParent(prev, false);
            currentParent = deco.transform;

            // Saliências nas paredes com árvores (fora do percurso).
            R("Saliencia", -18f, 138f, -14f, 146f, 2f, 6.8f, L5Palette.Soil);
            R("Saliencia", -18f, 138f, -14f, 146f, 6.8f, 7f, L5Palette.Grass, true);
            Place("Arvore_Ancia", V(-16f, 7f, 142f), 0f);
            R("Saliencia", 14f, 131f, 18f, 138f, 6f, 10.8f, L5Palette.Soil);
            R("Saliencia", 14f, 131f, 18f, 138f, 10.8f, 11f, L5Palette.Grass, true);
            Place("Arvore_Ancia", V(16f, 11f, 134.5f), 90f);
            R("Saliencia", -18f, 161f, -13.5f, 168f, 10f, 14.8f, L5Palette.Soil);
            R("Saliencia", -18f, 161f, -13.5f, 168f, 14.8f, 15f, L5Palette.Grass, true);
            Place("Arvore_Ancia", V(-16f, 15f, 164.5f), 200f);
            R("Saliencia", 14.5f, 148f, 18f, 155f, 12f, 15.8f, L5Palette.Soil);
            R("Saliencia", 14.5f, 148f, 18f, 155f, 15.8f, 16f, L5Palette.Grass, true);
            Place("Arvore_Ancia", V(16.3f, 16f, 151.5f), 120f);
            Place("Arvore_Ancia", V(16.5f, 21.5f, 167.8f), 300f);

            // Árvores da superfície na borda do poço (as mesmas do Nível 1: John está voltando para a floresta).
            foreach (Vector3 p in new[] { V(-19f, 34f, 132f), V(-19f, 34f, 152f), V(-19f, 34f, 172f), V(19f, 34f, 140f), V(19f, 34f, 158f), V(19f, 34f, 178f), V(-8f, 34f, 185f), V(8f, 34f, 185f) })
                Place(rng.Next(2) == 0 ? "Arvore_Carvalho" : "Arvore_Pinheiro", p, Rand(0f, 360f));
            Place("Arvore_Tropical", V(0f, 34f, 185f), 0f);

            // Raízes e trepadeiras descendo pelas paredes (mais vegetação conforme sobe).
            for (int i = 0; i < 10; i++)
            {
                float z = 128f + i * 5.6f;
                Place("Raizes_Verdes_Pendentes", V(-17.9f, Rand(18f, 32f), z), 90f);
                Place("Raizes_Verdes_Pendentes", V(17.9f, Rand(18f, 32f), z + 2.5f), -90f);
                Place("Trepadeira_de_Parede", V(-17.95f, Rand(12f, 26f), z + 1f), 90f);
                Place("Trepadeira_de_Parede", V(17.95f, Rand(12f, 26f), z + 3f), -90f);
            }
            for (int i = 0; i < 6; i++)
                Place("Trepadeira_de_Parede", V(-12f + i * 5f, Rand(14f, 28f), 183.95f), 180f);
            Place("Raiz_Grossa", V(-9f, 6f, 129.5f), 15f);
            Place("Raiz_Grossa", V(14f, 21.5f, 161f), 0f);
            Place("Cristal_Rosado", V(-17.95f, 4f, 150f), 90f);
            Place("Cristal_Rosado", V(17.95f, 6f, 160f), -90f);
            Place("Cristal_Rosado", V(5.5f, 9.5f, 146.5f), 30f);

            // Plantas sobre as plataformas largas.
            Place("Capim_Alto", V(-11f, 6f, 127.5f), 0f);
            Place("Flores_Silvestres", V(-7f, 6f, 128.5f), 0f);
            Place("Samambaia_Grande", V(-12f, 6f, 130f), 40f);
            Place("Cogumelos_da_Superficie", V(-5.8f, 6f, 126f), 0f);
            Place("Flores_Silvestres", V(5f, 9.5f, 144f), 60f);
            Place("Capim_Alto", V(8f, 9.5f, 143.6f), 0f);
            Place("Folhagem", V(1.2f, 11.6f, 156.7f), 0f);
            Place("Folhagem", V(4f, 18.6f, 179.1f), 90f);
            Place("Folhagem", V(7.6f, 19.6f, 176.8f), 0f);
            Place("Folhas_no_Chao", V(-3f, 16.5f, 179.5f), 0f);
            Place("Arbusto_Florido", V(12.2f, 21.5f, 167.8f), 0f);
            Place("Arbusto_Florido", V(12.2f, 21.5f, 161f), 120f);
            Place("Flores_Silvestres", V(14f, 21.5f, 166.5f), 0f);
            Place("Capim_Alto", V(12.5f, 21.5f, 163.5f), 0f);
            Place("Samambaia_Grande", V(15.5f, 21.5f, 160.8f), 0f);
            Place("Toco_Musgoso", V(12f, 21.5f, 168.2f), 0f);
            Place("Flor_Amarela", V(13.4f, 21.5f, 162.2f), 0f);
            Place("Flor_Roxa", V(15f, 21.5f, 167.9f), 0f);
            Place("Cogumelo_Vermelho", V(11.6f, 21.5f, 165f), 0f);

            // Restos da masmorra misturados à vegetação.
            Place("Estandarte_do_Sol", V(-17.95f, 13f, 172f), 90f);
            Place("Mural_da_Fuga", V(0f, 26f, 183.95f), 180f);

            // Luz natural: raios de sol vindos do alto, pólen, folhas e vaga-lumes.
            Place("Feixe_de_Sol", V(-6f, 34f, 140f), 0f, 2f);
            Place("Feixe_de_Sol", V(5f, 34f, 160f), 0f, 2f);
            Place("Feixe_de_Sol", V(13f, 34f, 170f), 0f, 2f);
            Place("FX5_Polen", V(0f, 18f, 150f), 0f);
            Place("FX5_Polen", V(9f, 23f, 170f), 0f);
            Place("FX5_Folhas_Caindo", V(0f, 30f, 145f), 0f);
            Place("FX5_Folhas_Caindo", V(5f, 30f, 175f), 0f);
            Place("FX5_Vagalumes", V(-9f, 7.5f, 128f), 0f);
            Place("FX5_Vagalumes", V(14f, 22.5f, 164f), 0f);
            AreaLight("LuzDeArea_Ceu", V(0f, 33f, 155f), V(90f, 0f, 0f), new Vector2(20f, 40f), new Color(0.85f, 0.95f, 1f), 1.2f);
            BakedFill("Preenchimento_Sala4", V(0f, 18f, 155f), 30f, 0.6f);
            Treasures("Tesouros_Sala4", 5, V(-11f, 6.5f, 129f), V(6.5f, 10f, 145.6f), V(0f, 12f, 156f), V(-4.2f, 14f, 155.5f), V(-8.2f, 16f, 173f), V(-2.5f, 17f, 178.5f), V(3.4f, 19f, 178.5f), V(14f, 22f, 164f));
            currentParent = prev;
        }

        /// <summary>
        /// Plataforma de parkour (prefab com a origem no centro do topo, Níveis 3 e 5).
        /// </summary>
        /// <param name="id">Prefab.</param>
        /// <param name="top">Centro do topo.</param>
        /// <param name="yaw">Rotação.</param>
        /// <returns>A instância.</returns>
        private static GameObject PlaceTop(string id, Vector3 top, float yaw)
        {
            return Place(id, top, yaw);
        }

        /// <summary>
        /// Pedra de checkpoint fixa do Nível 3 (ponto de retorno ao tocar).
        /// </summary>
        /// <param name="pos">Posição.</param>
        /// <param name="label">Nome mostrado no HUD.</param>
        private static void Checkpoint(Vector3 pos, string label)
        {
            GameObject go = Place("Pedra_de_Checkpoint", pos, 0f);
            CheckpointStone cs = go != null ? go.GetComponent<CheckpointStone>() : null;
            if (cs == null) return;
            cs.roomIndex = 4;
            cs.label = label;
        }

        // ================================================================== Atmosfera e luz

        /// <summary>
        /// Uma zona de atmosfera por sala: caverna (escura, sem sol) → transição → templo (mais claro) → superfície
        /// (sol ligado, neblina clara, som de floresta e a música mais aberta).
        /// </summary>
        private static void BuildAtmosphereZones()
        {
            Transform group = new GameObject("Atmosfera").transform;
            AudioClip cave = L5Core.Clip("music_level5");
            AudioClip surface = L5Core.Clip("music_level5_superficie");
            Zone(group, "Atmosfera_Caverna", V(-19f, -1f, -16f), V(19f, 10f, 34.6f), 0, cave);
            Zone(group, "Atmosfera_Transicao", V(-19f, 0f, 34.7f), V(19f, 12f, 78.5f), 1, cave);
            Zone(group, "Atmosfera_Templo", V(-19f, 3f, 78.6f), V(19f, 12f, 121f), 2, cave);
            Zone(group, "Atmosfera_Superficie", V(-20f, -12f, 121.1f), V(20f, 40f, 186f), 3, surface);
        }

        /// <summary>
        /// Gatilho de atmosfera (AtmosphereZone).
        /// </summary>
        private static void Zone(Transform parent, string name, Vector3 min, Vector3 max, int profile, AudioClip music)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            go.layer = 2;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = max - min;
            AtmosphereZone z = go.AddComponent<AtmosphereZone>();
            z.profileIndex = profile;
            z.music = music;
        }

        /// <summary>
        /// Sondas de luz sobre as áreas caminháveis.
        /// </summary>
        private static void BuildLightProbes()
        {
            GameObject go = new GameObject("SondasDeLuz");
            LightProbeGroup group = go.AddComponent<LightProbeGroup>();
            List<Vector3> probes = new List<Vector3>();
            void Grid(float x0, float z0, float x1, float z1, float step, float floor, float top)
            {
                for (float z = z0; z <= z1 + 0.01f; z += step)
                    for (float x = x0; x <= x1 + 0.01f; x += step)
                    {
                        probes.Add(V(x, floor + 0.6f, z));
                        probes.Add(V(x, top, z));
                    }
            }
            Grid(-1f, -14f, 1f, -2f, 4f, 0f, 3.5f);
            Grid(-14f, 2f, 14f, 32f, 6f, 0f, 6f);
            Grid(-11f, 46f, 11f, 68f, 5.5f, 2f, 8f);
            Grid(-12f, 82f, 12f, 114f, 6f, 4f, 9f);
            Grid(-14f, 128f, 14f, 180f, 8f, 6f, 24f);
            group.probePositions = probes.ToArray();
        }

        /// <summary>
        /// Luz de área retangular (Baked) — luz indireta suave depois de assar.
        /// </summary>
        private static void AreaLight(string name, Vector3 pos, Vector3 euler, Vector2 size, Color color, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(currentParent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Rectangle;
            l.areaSize = size;
            l.color = color;
            l.intensity = intensity;
            l.range = 14f;
            l.lightmapBakeType = LightmapBakeType.Baked;
        }

        /// <summary>
        /// Luz pontual de preenchimento (Baked).
        /// </summary>
        private static void BakedFill(string name, Vector3 pos, float range, float intensity)
        {
            Light l = L2Core.PointLight(currentParent.gameObject, name, Vector3.zero, new Color(0.78f, 0.7f, 0.6f), range, intensity, false, LightmapBakeType.Baked);
            l.transform.position = pos;
        }

        // ================================================================== Auxiliares de cena

        /// <summary>
        /// Novo grupo de geometria (vai para o NavMesh da sala) e define o pai atual.
        /// </summary>
        /// <param name="name">Nome.</param>
        /// <returns>O grupo.</returns>
        private static Transform Geo(string name)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(geometryRoot, false);
            currentParent = g.transform;
            return g.transform;
        }

        /// <summary>
        /// Bloco retangular (x0..x1, z0..z1, y0..y1).
        /// </summary>
        private static GameObject R(string name, float x0, float z0, float x1, float z1, float y0, float y1, Material mat, bool ground = false, bool collider = true)
        {
            GameObject go = Block(name, V(x0, y0, z0), V(x1, y1, z1), mat, collider);
            if (ground) go.tag = GameTags.Ground;
            return go;
        }

        /// <summary>
        /// Rampa ao longo de Z (sobe de y0 em z0 até y1 em z1), com colisor girado.
        /// </summary>
        private static void Ramp(string name, float x, float z0, float z1, float width, float y0, float y1, Material mat)
        {
            const float thickness = 0.4f;
            float run = z1 - z0, rise = y1 - y0;
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run * run + rise * rise);
            Quaternion rot = Quaternion.Euler(-angle, 0f, 0f);
            Vector3 topCenter = V(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            GameObject go = Block(name, -V(width, thickness, length) * 0.5f, V(width, thickness, length) * 0.5f, mat);
            go.transform.rotation = rot;
            go.transform.position = topCenter - rot * Vector3.up * (thickness * 0.5f);
            go.tag = GameTags.Ground;
        }

        /// <summary>
        /// Bloco estático (malha com UV2 para lightmap e colisor).
        /// </summary>
        private static GameObject Block(string name, Vector3 min, Vector3 max, Material mat, bool collider = true)
        {
            Vector3 size = max - min;
            string key = mat.name + "_" + F(size.x) + "x" + F(size.y) + "x" + F(size.z);
            if (!blockMeshes.TryGetValue(key, out Mesh mesh))
            {
                mesh = new VoxelModel().Add(Vector3.zero, size, mat).Build(key, out _);
                Unwrapping.GenerateSecondaryUVSet(mesh);
                BuilderCore.SaveAsset(mesh, L2Core.MeshesPath + "/Level/" + key + ".asset");
                blockMeshes[key] = mesh;
            }
            GameObject go = new GameObject(name + "_" + (++blockCounter));
            go.transform.SetParent(currentParent, false);
            go.transform.position = (min + max) * 0.5f;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        /// <summary>Número com duas casas (nome das malhas).</summary>
        private static string F(float v) => v.ToString("F2", CultureInfo.InvariantCulture);

        /// <summary>Número sorteado (determinístico).</summary>
        private static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// <summary>
        /// Instancia um prefab (Nível 5, depois 4, 3, 2 e 1).
        /// </summary>
        private static GameObject Place(string id, Vector3 pos, float yaw = 0f, float scale = 1f)
        {
            GameObject prefab = L5Core.Find(id);
            if (prefab == null)
            {
                Debug.LogError("[Treasure Hunter] Prefab não encontrado: " + id);
                GameObject missing = new GameObject("FALTANDO_" + id);
                missing.transform.SetParent(currentParent, false);
                missing.transform.position = pos;
                return null;
            }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(currentParent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (!Mathf.Approximately(scale, 1f)) go.transform.localScale = Vector3.one * scale;
            return go;
        }

        /// <summary>
        /// Move um prop sólido para a geometria da sala atual (entra no NavMesh como obstáculo).
        /// </summary>
        /// <param name="go">Instância.</param>
        /// <returns>A mesma instância.</returns>
        private static GameObject Static(GameObject go)
        {
            if (go == null || roomGeometry == null) return go;
            Transform holder = roomGeometry.Find("Props_Solidos");
            if (holder == null)
            {
                holder = new GameObject("Props_Solidos").transform;
                holder.SetParent(roomGeometry, false);
            }
            go.transform.SetParent(holder, true);
            return go;
        }

        /// <summary>
        /// Define a sala de um objeto que volta ao estado inicial ao reiniciar a sala (barris, caixotes, espinhos).
        /// </summary>
        /// <param name="go">Instância.</param>
        private static void SetRoom(GameObject go)
        {
            if (go == null) return;
            Destructible d = go.GetComponent<Destructible>();
            if (d != null) d.roomIndex = 1;
            SpikeTrap s = go.GetComponent<SpikeTrap>();
            if (s != null) s.roomIndex = 1;
        }

        /// <summary>
        /// Chama dos guardiões que pode ser apagada (ExtinguishableLight), ligada à Sala 3.
        /// </summary>
        private static void Extinguishable(string id, Vector3 pos, float yaw)
        {
            GameObject go = Place(id, pos, yaw);
            ExtinguishableLight el = go != null ? go.GetComponent<ExtinguishableLight>() : null;
            if (el != null) el.roomIndex = 3;
        }

        /// <summary>
        /// Grade de ferro (Nível 2) numa abertura de 3,5 m.
        /// </summary>
        private static IronGate Gate(string name, Vector3 pos, bool startOpen)
        {
            GameObject go = Place("Grade_de_Ferro", pos, 0f);
            go.name = name;
            IronGate g = go.GetComponent<IronGate>();
            g.startOpen = startOpen;
            return g;
        }

        /// <summary>
        /// Porta de pedra (Nível 1) numa abertura de 3 m.
        /// </summary>
        private static StoneDoor Door(string name, Vector3 pos, float yaw)
        {
            GameObject go = Place("Porta_de_Pedra", pos, yaw);
            go.name = name;
            StoneDoor d = go.GetComponent<StoneDoor>();
            d.openHeight = 3.4f;
            return d;
        }

        /// <summary>
        /// Pilha de pedras do Nível 2 (pegar com E, arremessar com G).
        /// </summary>
        private static void Pile(Vector3 pos, int room, string tip)
        {
            GameObject go = Place("Pilha_de_Pedras", pos, 0f);
            StonePile p = go != null ? go.GetComponent<StonePile>() : null;
            if (p == null) return;
            p.roomIndex = room;
            p.firstTimeTip = tip;
        }

        /// <summary>
        /// Área segura (os guardiões não entram).
        /// </summary>
        private static void Safe(string name, Vector3 min, Vector3 max, string label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(currentParent, false);
            go.transform.position = (min + max) * 0.5f;
            go.layer = 2;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = max - min;
            SafeZone sz = go.AddComponent<SafeZone>();
            sz.label = label;
            go.tag = StealthTags.SafeZone;
        }

        /// <summary>
        /// Zona de sombra (diminui a exposição de John à luz).
        /// </summary>
        private static void Shadow(string name, Vector3 min, Vector3 max, float multiplier)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(currentParent, false);
            go.transform.position = (min + max) * 0.5f;
            go.layer = 2;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = max - min;
            LightZone z = go.AddComponent<LightZone>();
            z.multiplier = multiplier;
            z.label = "Sombra";
        }

        /// <summary>
        /// Gerador de moedas e joias (prefabs do Nível 1) com um vetor de pontos sorteados.
        /// </summary>
        private static void Treasures(string name, int count, params Vector3[] points)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(currentParent, false);
            CollectibleSpawner sp = go.AddComponent<CollectibleSpawner>();
            sp.count = count;
            sp.prefabs = new[] { L2Core.L1("Moeda_de_Ouro"), L2Core.L1("Moeda_de_Ouro"), L2Core.L1("Joia_Vermelha"), L2Core.L1("Joia_Azul"), L2Core.L1("Joia_Verde") };
            Transform[] pts = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                GameObject p = new GameObject("Ponto_" + (i + 1));
                p.transform.SetParent(go.transform, false);
                p.transform.position = points[i];
                pts[i] = p.transform;
            }
            sp.points = pts;
        }

        /// <summary>
        /// Gatilho de dica/fala/objetivo (SectionTrigger do Nível 3).
        /// </summary>
        private static void Section(string name, Vector3 center, Vector3 size, string title, string subtitle, string objective, string tutorial, string line, string skill)
        {
            GameObject go = new GameObject("Dica_" + name);
            go.transform.SetParent(currentParent, false);
            go.transform.position = center;
            go.layer = 2;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            SectionTrigger st = go.AddComponent<SectionTrigger>();
            st.title = title;
            st.subtitle = subtitle;
            st.objective = objective;
            st.tutorial = tutorial;
            st.line = line;
            st.skillOnEnter = skill;
        }

        /// <summary>
        /// Gatilho de entrada de sala (checkpoint, título, objetivo, dica e fala).
        /// </summary>
        private static void RoomEntry(int index, Vector3 center, Vector3 size, Vector3 respawn, float yaw, string subtitle, string objective, string tutorial, string line, string skill)
        {
            GameObject go = new GameObject("Entrada_Sala" + index);
            go.transform.SetParent(currentParent, false);
            go.transform.position = center;
            go.layer = 2;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            RoomTrigger rt = go.AddComponent<RoomTrigger>();
            rt.roomIndex = index;
            rt.title = LevelTitle;
            rt.subtitle = subtitle;
            rt.objective = objective;
            rt.tutorial = tutorial;
            rt.line = line;
            rt.skillOnEnter = skill;
            GameObject sp = new GameObject("Renascimento_Sala" + index);
            sp.transform.SetParent(go.transform, false);
            sp.transform.position = respawn;
            sp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            rt.respawnPoint = sp.transform;
        }

        /// <summary>Ponto (x, z, rotação, altura) de surgimento ou de tiro.</summary>
        private struct Pt { public Vector3 pos; public float yaw; }

        /// <summary>
        /// Atalho para um ponto no chão (ou numa plataforma).
        /// </summary>
        private static Pt P(float x, float z, float yaw = 180f, float y = 0f) => new Pt { pos = V(x, y, z), yaw = yaw };

        /// <summary>
        /// Sala de combate (gatilho + CombatRoom) com o ponto de renascimento fora do gatilho.
        /// </summary>
        private static CombatRoom CombatRoomAt(string name, int index, Vector3 center, Vector3 size, Vector3 respawn, float respawnYaw)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(currentParent, false);
            go.transform.position = center;
            go.layer = 2;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            CombatRoom room = go.AddComponent<CombatRoom>();
            room.roomIndex = index;
            GameObject sp = new GameObject("Renascimento_Sala" + index);
            sp.transform.SetParent(go.transform, false);
            sp.transform.position = respawn;
            sp.transform.rotation = Quaternion.Euler(0f, respawnYaw, 0f);
            room.respawnPoint = sp.transform;
            return room;
        }

        /// <summary>
        /// Grupo de inimigos com o vetor de variações (escolha aleatória) e os pontos de surgimento.
        /// </summary>
        private static CombatRoom.SpawnGroup Group(string label, string[] variants, int count, bool alerted, Transform parent, params Pt[] points)
        {
            return new CombatRoom.SpawnGroup
            {
                label = label,
                variants = variants.Select(L5Core.Find).Where(p => p != null).ToArray(),
                points = Points("Surgimento_" + label.Replace(' ', '_'), parent, points),
                count = count,
                startAlerted = alerted
            };
        }

        /// <summary>
        /// Marcadores (filhos de um grupo) a partir de pontos.
        /// </summary>
        private static Transform[] Points(string name, Transform parent, params Pt[] points)
        {
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            Transform[] result = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                GameObject p = new GameObject("Ponto_" + (i + 1));
                p.transform.SetParent(holder.transform, false);
                p.transform.position = points[i].pos;
                p.transform.rotation = Quaternion.Euler(0f, points[i].yaw, 0f);
                result[i] = p.transform;
            }
            return result;
        }

        /// <summary>
        /// Decoração da caverna profunda: paredes irregulares, estalactites, estalagmites, líquen e pedregulhos (sorteio
        /// determinístico), longe das passagens.
        /// </summary>
        private static void DecorateCave(float x0, float z0, float x1, float z1, float ceiling, int count, Vector3[] keepClear)
        {
            Transform prev = currentParent;
            GameObject deco = new GameObject("Decoracao");
            deco.transform.SetParent(prev, false);
            currentParent = deco.transform;
            bool Clear(Vector3 p, float r)
            {
                foreach (Vector3 k in keepClear) if (StealthUtil.FlatDistance(p, k) < r) return false;
                return true;
            }
            for (float z = z0 + 2.5f; z < z1 - 2f; z += 4.3f)
            {
                Vector3 w = V(x0 + 0.35f, 0, z);
                if (Clear(w, 4.5f)) Place("Parede_Irregular", w, 90f + Rand(-6f, 6f));
                Vector3 e = V(x1 - 0.35f, 0, z + 1.5f);
                if (Clear(e, 4.5f)) Place("Parede_Irregular", e, -90f + Rand(-6f, 6f));
            }
            string[] tites = { "Estalactite_Escura_P", "Estalactite_Escura_M" };
            for (int i = 0; i < count; i++)
                Place(i % 5 == 4 ? "Raizes_Pendentes" : tites[rng.Next(tites.Length)], V(Rand(x0 + 1f, x1 - 1f), ceiling, Rand(z0 + 1f, z1 - 1f)), Rand(0f, 360f), Rand(0.8f, 1.1f));
            string[] mites = { "Estalagmite_Escura_P", "Estalagmite_Escura_M" };
            for (int i = 0; i < count / 2; i++)
            {
                bool west = i % 2 == 0;
                Vector3 p = V(west ? x0 + 0.7f : x1 - 0.7f, 0, Rand(z0 + 2f, z1 - 8f));
                if (Clear(p, 4f)) Place(mites[rng.Next(mites.Length)], p, Rand(0f, 360f));
            }
            for (int i = 0; i < count / 3; i++)
            {
                Place("Pedregulhos_Soltos", V(Rand(x0 + 1f, x1 - 1f), 0, Rand(z0 + 1f, z1 - 1f)), Rand(0f, 360f));
                bool west = i % 2 == 0;
                Place("Liquen_de_Parede", V(west ? x0 + 0.05f : x1 - 0.05f, Rand(0.3f, 2f), Rand(z0 + 2f, z1 - 2f)), west ? 90f : -90f);
            }
            currentParent = prev;
        }

        // ================================================================== Inventário

        /// <summary>
        /// Conta os assets do Nível 5: prefabs distintos na cena (cópias do mesmo prefab contam uma vez), prefabs que
        /// surgem durante o jogo, e os arquivos de textura, normal map, material, animação e som criados para o nível.
        /// Separa o que é novo (Generated_Nivel5) do que foi reaproveitado dos níveis anteriores.
        /// </summary>
        private static void WriteInventory()
        {
            AssetCategory[] scene = Object.FindObjectsByType<AssetCategory>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Dictionary<string, AssetCategoryType> distinct = new Dictionary<string, AssetCategoryType>();
            Dictionary<string, int> instances = new Dictionary<string, int>();
            foreach (AssetCategory a in scene)
            {
                distinct[a.displayName] = a.category;
                instances[a.displayName] = instances.TryGetValue(a.displayName, out int n) ? n + 1 : 1;
            }
            HashSet<string> runtime = new HashSet<string>();
            HashSet<string> created = new HashSet<string>();
            foreach (GameObject p in L2Core.Prefabs.Values)
            {
                AssetCategory t = p != null ? p.GetComponent<AssetCategory>() : null;
                if (t != null) created.Add(t.displayName);
            }
            GameObject[] roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            foreach (Object o in EditorUtility.CollectDependencies(roots))
            {
                GameObject prefab = o as GameObject;
                if (prefab == null || !AssetDatabase.Contains(prefab)) continue;
                AssetCategory tag = prefab.GetComponent<AssetCategory>();
                if (tag == null || distinct.ContainsKey(tag.displayName)) continue;
                distinct[tag.displayName] = tag.category;
                runtime.Add(tag.displayName);
            }

            int textures = AssetDatabase.FindAssets("t:Texture2D", new[] { L2Core.TexturesPath }).Length;
            int normals = Directory.Exists(L2Core.TexturesPath) ? Directory.GetFiles(L2Core.TexturesPath, "*normal*.png").Length : 0;
            int materials = AssetDatabase.FindAssets("t:Material", new[] { L2Core.MaterialsPath }).Length;
            int clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { L2Core.AnimationsPath }).Length;
            int wavs = Directory.Exists(AudioFolder) ? Directory.GetFiles(AudioFolder, "*.wav").Length : 0;
            int newPrefabs = distinct.Keys.Count(k => created.Contains(k));

            var byCat = distinct.GroupBy(kv => kv.Value).OrderBy(g => g.Key.ToString());
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Inventário de assets — " + LevelTitle);
            sb.AppendLine();
            sb.AppendLine("Gerado automaticamente pelo menu *Treasure Hunter > Construir Nível 5*.");
            sb.AppendLine();
            sb.AppendLine("- **Prefabs/objetos distintos no nível: " + distinct.Count + "** (meta: 70; cópias do mesmo prefab não contam)");
            sb.AppendLine("  - feitos para o Nível 5 (Generated_Nivel5): " + newPrefabs + " · reaproveitados dos Níveis 1 a 4: " + (distinct.Count - newPrefabs));
            sb.AppendLine("- Instâncias colocadas na cena: " + scene.Length);
            sb.AppendLine("- Prefabs que surgem durante o jogo (inimigos, efeitos, projéteis): " + runtime.Count);
            sb.AppendLine("- Texturas do Nível 5: " + textures + " (das quais " + normals + " normal maps) · materiais: " + materials);
            sb.AppendLine("- Clipes de animação do Nível 5: " + clips + " · sons do Nível 5: " + wavs);
            sb.AppendLine("- **Total de assets distintos (prefabs + texturas + materiais + animações + sons): " +
                          (distinct.Count + textures + materials + clips + wavs) + "**");
            sb.AppendLine();
            sb.AppendLine("| Categoria | Prefabs distintos | Lista (× instâncias na cena · *surge no jogo* · **novo no Nível 5**) |");
            sb.AppendLine("|---|---|---|");
            foreach (var g in byCat)
            {
                IEnumerable<string> names = g.Select(kv => kv.Key).OrderBy(n => n).Select(n =>
                {
                    string label = runtime.Contains(n) ? "*" + n + "*" : n + " ×" + instances[n];
                    return created.Contains(n) ? "**" + label + "**" : label;
                });
                sb.AppendLine("| " + g.Key + " | " + g.Count() + " | " + string.Join(", ", names) + " |");
            }
            File.WriteAllText(BuilderCore.DocsPath + "/Inventario_Nivel5.md", sb.ToString(), Encoding.UTF8);
            Debug.Log("[Treasure Hunter] Nível 5: " + distinct.Count + " prefabs distintos (" + newPrefabs + " novos, " + scene.Length + " instâncias).");
        }
    }
}
