using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TreasureHunter
{
    /// <summary>
    /// Barra de itens (inventário) no rodapé da tela, igual em todos os níveis: mostra de uma vez todos os itens do
    /// nível — tocha, revólver, faca, pedras e totem —, com a tecla de cada um e a quantidade. O item selecionado
    /// (arma na mão, tocha erguida/acesa, totem sendo posicionado) fica com moldura dourada e um pouco maior; os
    /// itens que John ainda não pegou aparecem apagados. Acima da barra, uma linha curta descreve o item selecionado.
    /// É criada pelo <see cref="UIManager"/> em tempo de execução (não é preciso gerar os níveis de novo).
    /// </summary>
    public class InventoryBar : MonoBehaviour
    {
        /// <summary>Instância ativa.</summary>
        public static InventoryBar Instance { get; private set; }

        private enum Kind { Torch, StealthTorch, Revolver, Knife, Stones, Totem }

        private class Slot
        {
            public Kind kind;
            public RectTransform root;
            public Image frame;
            public Image icon;
            public Text count;
            public float flash;
            public int lastValue = int.MinValue;
        }

        private const float SlotSize = 64f, Gap = 10f;
        private static readonly Color FrameIdle = new Color(0.08f, 0.07f, 0.06f, 0.72f);
        private static readonly Color FrameSelected = new Color(1f, 0.8f, 0.3f, 0.95f);
        private static readonly Color FrameActive = new Color(0.55f, 0.85f, 1f, 0.9f);
        private static readonly Color TextColor = new Color(0.96f, 0.91f, 0.78f);

        private readonly List<Slot> slots = new List<Slot>();
        private Text caption;
        private Font font;
        private PlayerCombat combat;
        private TorchTool torch;
        private StealthTorch stealthTorch;
        private TotemAbility totem;

        /// <summary>
        /// Cria a barra dentro do Canvas da interface (se o jogador tiver algum item).
        /// </summary>
        /// <param name="ui">Interface do nível.</param>
        /// <returns>A barra (ou nulo, se não houver itens).</returns>
        public static InventoryBar Create(UIManager ui)
        {
            if (ui == null) return null;
            GameObject go = new GameObject("BarraDeItens", typeof(RectTransform));
            go.transform.SetParent(ui.transform, false);
            InventoryBar bar = go.AddComponent<InventoryBar>();
            if (!bar.Build(ui))
            {
                Destroy(go);
                return null;
            }
            // Fica atrás dos menus (pausa, derrota, fim de nível).
            foreach (string menu in new[] { "DiarioDeHabilidades", "MenuDePausa", "TelaDeDerrota", "TelaNivelConcluido", "FlashDeDano", "Escurecimento" })
            {
                Transform m = ui.transform.Find(menu);
                if (m != null) m.SetAsLastSibling();
            }
            return bar;
        }

        /// <summary>Registra a instância.</summary>
        private void Awake()
        {
            Instance = this;
        }

        /// <summary>Libera a instância.</summary>
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Descobre os itens do jogador e monta os espaços da barra.
        /// </summary>
        /// <param name="ui">Interface (para pegar a fonte).</param>
        /// <returns>true se há pelo menos um item.</returns>
        private bool Build(UIManager ui)
        {
            GameManager gm = GameManager.Instance;
            GameObject player = gm != null && gm.player != null ? gm.player.gameObject : null;
            if (player == null) return false;
            combat = player.GetComponent<PlayerCombat>();
            torch = player.GetComponent<TorchTool>();
            stealthTorch = player.GetComponent<StealthTorch>();
            totem = player.GetComponent<TotemAbility>();
            Text sample = ui.objectiveText != null ? ui.objectiveText : ui.GetComponentInChildren<Text>();
            font = sample != null ? sample.font : null;

            List<Kind> kinds = new List<Kind>();
            if (torch != null) kinds.Add(Kind.Torch);
            if (stealthTorch != null) kinds.Add(Kind.StealthTorch);
            if (combat != null)
            {
                kinds.Add(Kind.Revolver);
                if (combat.HasKnife || KnifeInLevel()) kinds.Add(Kind.Knife);
                kinds.Add(Kind.Stones);
            }
            if (totem != null) kinds.Add(Kind.Totem);
            if (kinds.Count == 0) return false;

            RectTransform rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            float width = kinds.Count * SlotSize + (kinds.Count - 1) * Gap;
            rt.sizeDelta = new Vector2(width, SlotSize + 34f);
            rt.anchoredPosition = new Vector2(0f, 14f);

            for (int i = 0; i < kinds.Count; i++) slots.Add(MakeSlot(kinds[i], -width * 0.5f + SlotSize * 0.5f + i * (SlotSize + Gap)));

            RectTransform cap = NewRect("Descricao", transform, new Vector2(0.5f, 0f), new Vector2(0f, SlotSize + 8f), new Vector2(760f, 26f));
            caption = NewText(cap, "", 18, TextAnchor.MiddleCenter, TextColor);
            caption.supportRichText = true;
            return true;
        }

        /// <summary>
        /// Existe uma faca para pegar neste nível (mesa de armas ou esqueletos que a deixam cair)?
        /// </summary>
        /// <returns>true se a faca pode ser obtida.</returns>
        private static bool KnifeInLevel()
        {
            foreach (WeaponPickup p in FindObjectsByType<WeaponPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p != null && p.kind == PickupKind.Knife) return true;
            // Inimigos que surgem durante o jogo (salas de combate) e podem deixar a faca cair (Nível 5).
            foreach (CombatRoom room in CombatRoom.AllRooms)
            {
                if (room == null || room.groups == null) continue;
                foreach (CombatRoom.SpawnGroup g in room.groups)
                    if (g != null && g.variants != null)
                        foreach (GameObject v in g.variants)
                            if (v != null && v.GetComponent<EnemyLoot>() != null) return true;
            }
            return FindObjectsByType<EnemyLoot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0;
        }

        /// <summary>
        /// Um espaço da barra: moldura, ícone, tecla e quantidade.
        /// </summary>
        /// <param name="kind">Item.</param>
        /// <param name="x">Posição horizontal do centro.</param>
        /// <returns>O espaço.</returns>
        private Slot MakeSlot(Kind kind, float x)
        {
            Slot s = new Slot { kind = kind };
            s.root = NewRect("Item_" + kind, transform, new Vector2(0.5f, 0f), new Vector2(x, SlotSize * 0.5f), new Vector2(SlotSize, SlotSize));
            s.frame = s.root.gameObject.AddComponent<Image>();
            s.frame.color = FrameIdle;
            s.frame.raycastTarget = false;
            Outline o = s.root.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.8f);
            o.effectDistance = new Vector2(2f, -2f);

            RectTransform inner = NewRect("Fundo", s.root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize - 6f, SlotSize - 6f));
            Image back = inner.gameObject.AddComponent<Image>();
            back.color = new Color(0.12f, 0.1f, 0.08f, 0.85f);
            back.raycastTarget = false;

            RectTransform ic = NewRect("Icone", s.root, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(SlotSize - 20f, SlotSize - 20f));
            s.icon = ic.gameObject.AddComponent<Image>();
            s.icon.sprite = IconFor(kind);
            s.icon.preserveAspect = true;
            s.icon.raycastTarget = false;

            RectTransform key = NewRect("Tecla", s.root, new Vector2(0f, 1f), new Vector2(11f, -10f), new Vector2(22f, 20f));
            NewText(key, KeyFor(kind), 15, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.45f)).fontStyle = FontStyle.Bold;

            RectTransform cnt = NewRect("Quantidade", s.root, new Vector2(1f, 0f), new Vector2(-24f, 10f), new Vector2(44f, 20f));
            s.count = NewText(cnt, "", 15, TextAnchor.MiddleRight, Color.white);
            return s;
        }

        /// <summary>
        /// Atualiza estado, seleção e quantidades a cada quadro.
        /// </summary>
        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            string selectedText = "", activeText = "";
            foreach (Slot s in slots)
            {
                Read(s, out bool owned, out bool selected, out bool active, out string count, out int value, out string description);
                if (value != s.lastValue)
                {
                    if (s.lastValue != int.MinValue) s.flash = 1f;
                    s.lastValue = value;
                }
                s.flash = Mathf.MoveTowards(s.flash, 0f, dt * 2.5f);
                Color frame = selected ? FrameSelected : active ? FrameActive : FrameIdle;
                s.frame.color = Color.Lerp(frame, Color.white, s.flash * 0.6f);
                float scale = selected || active ? 1.12f : 1f;
                s.root.localScale = Vector3.one * Mathf.MoveTowards(s.root.localScale.x, scale, dt * 2f);
                s.icon.color = owned ? Color.white : new Color(1f, 1f, 1f, 0.22f);
                s.count.text = owned ? count : "";
                if (owned && active && activeText.Length == 0) activeText = description;
                if (owned && selected && selectedText.Length == 0) selectedText = description;
            }
            // A linha de descrição mostra o item em uso (tocha acesa, totem sendo posicionado) ou o selecionado.
            if (caption != null) caption.text = activeText.Length > 0 ? activeText : selectedText;
        }

        /// <summary>
        /// Lê o estado de um item no jogador.
        /// </summary>
        private void Read(Slot s, out bool owned, out bool selected, out bool active, out string count, out int value, out string description)
        {
            owned = true; selected = false; active = false; count = ""; value = 0; description = "";
            switch (s.kind)
            {
                case Kind.Torch:
                    selected = true;                       // no Nível 1 a tocha é a ferramenta equipada
                    active = torch != null && torch.Raised;
                    value = active ? 1 : 0;
                    description = active ? "Tocha erguida  <color=#9a9a9a>[F] abaixar</color>" : "Tocha  <color=#9a9a9a>[F] erguer</color>";
                    break;
                case Kind.StealthTorch:
                    active = stealthTorch != null && stealthTorch.Lit;
                    value = active ? 1 : 0;
                    count = active ? "acesa" : "";
                    description = active ? "Tocha ACESA: os ogros te veem de longe  <color=#9a9a9a>[F] apagar</color>" : "Tocha apagada  <color=#9a9a9a>[F] acender</color>";
                    break;
                case Kind.Revolver:
                    owned = combat != null && combat.HasRevolver;
                    selected = owned && combat.Weapon == WeaponSlot.Revolver;
                    value = owned ? combat.Cylinder * 100 + combat.Reserve : -1;
                    if (owned)
                    {
                        count = combat.Cylinder + "|" + combat.Reserve;
                        string low = combat.ShotsLeft <= 3 ? "#ff7a5a" : "#ffd24a";
                        description = "Revólver  <color=" + low + ">" + combat.ShotsLeft + "/" + combat.startingShots + " disparos</color>  <color=#9a9a9a>[R] recarregar · [V] coronhada</color>";
                    }
                    break;
                case Kind.Knife:
                    owned = combat != null && combat.HasKnife;
                    selected = owned && combat.Weapon == WeaponSlot.Knife;
                    value = owned ? 1 : 0;
                    description = "Faca  <color=#9a9a9a>clique ou [V] golpear · [1] revólver</color>";
                    break;
                case Kind.Stones:
                    value = combat != null ? combat.Stones : 0;
                    owned = value > 0;
                    count = value + "/" + (combat != null ? combat.maxStones : 3);
                    description = "Pedras  <color=#9a9a9a>[G] arremessar</color>";
                    break;
                case Kind.Totem:
                    owned = totem != null && totem.Unlocked;
                    active = owned && totem.Aiming;
                    bool placed = owned && totem.Totem != null && totem.Totem.Placed;
                    value = (placed ? 1 : 0) + totem.Placements * 2;
                    count = placed ? "no chão" : "";
                    description = active ? "Totem: solte [T] para colocar  <color=#9a9a9a>botão direito cancela</color>"
                                : placed ? "Totem colocado  <color=#9a9a9a>segure [T] para mover</color>" : "Totem  <color=#9a9a9a>segure [T] para colocar</color>";
                    break;
            }
        }

        /// <summary>Ícone de cada item.</summary>
        private static Sprite IconFor(Kind k)
        {
            switch (k)
            {
                case Kind.Revolver: return PixelIcons.Revolver;
                case Kind.Knife: return PixelIcons.Knife;
                case Kind.Stones: return PixelIcons.Stones;
                case Kind.Totem: return PixelIcons.Totem;
                default: return PixelIcons.Torch;
            }
        }

        /// <summary>Tecla de cada item.</summary>
        private static string KeyFor(Kind k)
        {
            switch (k)
            {
                case Kind.Revolver: return "1";
                case Kind.Knife: return "2";
                case Kind.Stones: return "G";
                case Kind.Totem: return "T";
                default: return "F";
            }
        }

        /// <summary>Cria um RectTransform filho.</summary>
        private static RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Cria um texto com sombra.</summary>
        private Text NewText(RectTransform rt, string content, int size, TextAnchor align, Color color)
        {
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }
    }
}
