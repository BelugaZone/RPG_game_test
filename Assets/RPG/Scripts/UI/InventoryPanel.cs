using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Player;
using RPG.Data;
namespace RPG.UI
{
    /// <summary>
    /// 暗黑式装备/背包一体面板：
    ///   左侧 = 角色模型实时预览（RenderTexture + 专用预览相机）
    ///   右侧 = 已装备槽（Weapon/Shield）+ 背包网格
    /// 换装/拆卸完全通过拖拽完成（点击已移除）。
    /// 背包网格固定槽位池化，Refresh 只填数据不重建。
    /// </summary>
    public class InventoryPanel : UIPanel
    {
        [Header("Wiring")]
        public InventoryModel Model;
        public Transform SlotGridRoot;          // 背包格子容器（GridLayoutGroup）
        public Transform EquipSlotsRoot;        // 装备槽容器（Weapon/Shield）
        public GameObject SlotPrefab;           // InventorySlot.prefab
        public RawImage PreviewImage;           // 左侧模型预览
        public TMP_Text EquipmentHeader;        // 可选：当前装备文字
        public DragGhost Ghost;                 // 拖拽幽灵（场景中挂载）

        [Header("Preview")]
        public Vector3 PreviewOffset = new Vector3(0f, 1f, 2.6f);
        public float PreviewFov = 30f;

        [Header("Grid")]
        public int BackpackCapacity = 24;

        static readonly string[] EquipSlots = { "Weapon", "Shield" };

        readonly List<InventorySlot> _backpackSlots = new List<InventorySlot>();
        readonly Dictionary<string, InventorySlot> _equipSlots = new Dictionary<string, InventorySlot>();
        InventorySlot _dragSource;

        Camera _previewCam;
        RenderTexture _previewRT;
        Transform _playerModel;
        bool _built;

        protected override void Awake()
        {
            base.Awake();
        }

        void Start() { BuildAll(); }

        void OnDestroy()
        {
            EventBus.Unsubscribe<InventoryChanged>(OnInvChanged);
            EventBus.Unsubscribe<EquipmentChanged>(OnEqChanged);
            TeardownPreview();
        }

        void OnInvChanged(InventoryChanged _) => Refresh();
        void OnEqChanged(EquipmentChanged _) => Refresh();

        void Update()
        {
            if (InputRouter.Instance == null) return;
            if (InputRouter.Instance.InventoryPressed)
            {
                if (IsOpen) UIManager.Instance.ClosePanel();
                else if (!UIManager.Instance.HasOpenPanel)
                {
                    if (!gameObject.activeSelf) gameObject.SetActive(true);
                    UIManager.Instance.OpenPanel(this);
                }
            }
            if (_playerModel != null && _previewLayer >= 0)
            {
                if (IsOpen && _playerModel.gameObject.layer != _previewLayer)
                    SetLayerRecursively(_playerModel, _previewLayer);
                else if (!IsOpen && _playerModel.gameObject.layer == _previewLayer)
                    RestorePlayerLayer();
            }
        }

        void RestorePlayerLayer()
        {
            if (_playerModel != null && _previewLayer >= 0)
                SetLayerRecursively(_playerModel, _restoreLayer);
        }

        protected virtual void OnEnable() { if (IsOpen) Refresh(); }

        void BuildAll()
        {
            if (_built) return;
            _built = true;
            EventBus.Subscribe<InventoryChanged>(OnInvChanged);
            EventBus.Subscribe<EquipmentChanged>(OnEqChanged);
            BuildEquipSlots();
            BuildBackpack();
            Refresh();
        }

        void BuildBackpack()
        {
            if (SlotGridRoot == null || SlotPrefab == null) return;
            for (int i = 0; i < BackpackCapacity; i++)
            {
                var go = Instantiate(SlotPrefab, SlotGridRoot);
                go.name = "BackpackSlot_" + i;
                var slot = go.GetComponent<InventorySlot>();
                if (slot == null) { Debug.LogError("[InventoryPanel] SlotPrefab 缺少 InventorySlot 组件", this); continue; }
                slot.Init(this);
                slot.Kind = SlotKind.Backpack;
                slot.Index = i;
                _backpackSlots.Add(slot);
            }
        }

        void BuildEquipSlots()
        {
            if (EquipSlotsRoot == null || SlotPrefab == null) return;
            foreach (var key in EquipSlots)
            {
                var go = Instantiate(SlotPrefab, EquipSlotsRoot);
                go.name = "EquipSlot_" + key;
                var slot = go.GetComponent<InventorySlot>();
                if (slot == null) continue;
                slot.Init(this);
                slot.Kind = SlotKind.Equip;
                slot.EquipKey = key;
                _equipSlots[key] = slot;
            }
        }

        // ---- 拖拽逻辑（槽位只报事件，移动在此集中处理）----

        public void UseItem(InventorySlot s)
        {
            if (s == null || s.Item == null || Model == null) return;
            if (s.Item is RPG.Data.ConsumableDef con)
            {
                if (PlayerHealth.Instance == null) return;
                var gs = RPG.Core.GameState.Instance;
                if (gs == null) return;
                if (gs.PlayerHP <= 0 || gs.PlayerHP >= gs.PlayerMaxHP) return; // 死亡/满血不消耗（§6.5）
                PlayerHealth.Instance.Heal(con.HealAmount);
                Model.Remove(s.Item);
            }
        }

        public void BeginDrag(InventorySlot s)
        {
            if (s == null || s.Item == null) return;
            _dragSource = s;
            if (Ghost != null) Ghost.Show(ItemIconFactory.Get(s.Item));
        }

        public void EndDrag()
        {
            _dragSource = null;
            if (Ghost != null) Ghost.Hide();
        }

        public void DropOnto(InventorySlot dst)
        {
            var src = _dragSource;
            if (src == null || src == dst) return;
            var em = EquipmentManager.Instance;
            var model = Model;
            if (em == null || model == null) return;

            if (src.Kind == SlotKind.Backpack && dst.Kind == SlotKind.Equip)
            {
                var eq = src.Item as EquipmentDef;
                if (eq == null || eq.Slot != dst.EquipKey) return;           // 类型不符 → 拒绝
                model.Remove(eq);

                // --- Two-Handed Exclusivity ---
                if (eq.Slot == "Weapon" && eq.IsTwoHanded)
                {
                    if (em.Current.TryGetValue("Shield", out var shieldId))
                    {
                        var shieldDef = em.FindDef(shieldId);
                        if (shieldDef != null) model.Add(shieldDef);
                        em.Unequip("Shield");
                    }
                }
                else if (eq.Slot == "Shield")
                {
                    if (em.Current.TryGetValue("Weapon", out var weaponId))
                    {
                        var weaponDef = em.FindDef(weaponId) as EquipmentDef;
                        if (weaponDef != null && weaponDef.IsTwoHanded)
                        {
                            model.Add(weaponDef);
                            em.Unequip("Weapon");
                        }
                    }
                }
                // ------------------------------

                if (em.Current.TryGetValue(dst.EquipKey, out var oldId))
                {
                    var oldDef = em.FindDef(oldId);
                    if (oldDef != null) model.Add(oldDef);
                }
                em.Equip(eq);
            }
            else if (src.Kind == SlotKind.Equip && dst.Kind == SlotKind.Backpack)
            {
                if (!em.Current.TryGetValue(src.EquipKey, out var id)) return;
                var def = em.FindDef(id);
                em.Unequip(src.EquipKey);
                if (def != null) model.Add(def);
            }
            else if (src.Kind == SlotKind.Equip && dst.Kind == SlotKind.Equip)
            {
                return; // 跨装备槽类型不合法 → 拒绝
            }
            // 背包→背包：no-op（重排不在范围内）
        }

        // ---- Refresh（只填数据，不 Destroy/Instantiate）----

        void Refresh()
        {
            if (!_built) return;
            RefreshEquipSlots();
            RefreshBackpack();
        }

        void RefreshEquipSlots()
        {
            if (EquipSlotsRoot == null) return;
            var em = EquipmentManager.Instance;
            foreach (var kv in _equipSlots)
            {
                var s = kv.Value;
                if (s == null) continue;
                string id = em != null && em.Current.TryGetValue(kv.Key, out var x) ? x : null;
                var def = id != null ? em.FindDef(id) : null;
                s.Item = def;
                if (def == null)
                {
                    if (s.Icon != null) s.Icon.enabled = false;
                    if (s.Label != null) s.Label.text = kv.Key;
                }
                else
                {
                    if (s.Icon != null) { s.Icon.enabled = true; s.Icon.sprite = ItemIconFactory.Get(def); }
                    if (s.Label != null) s.Label.text = "";
                }
            }
            if (EquipmentHeader != null)
            {
                string w = em != null && em.Current.TryGetValue("Weapon", out var wid) ? wid : "-";
                string sh = em != null && em.Current.TryGetValue("Shield", out var sid) ? sid : "-";
                EquipmentHeader.text = "Weapon: " + w + "   Shield: " + sh;
            }
        }

        void RefreshBackpack()
        {
            if (SlotGridRoot == null) return;
            if (Model == null) return;
            var items = Model.Items;
            for (int i = 0; i < _backpackSlots.Count; i++)
            {
                var s = _backpackSlots[i];
                if (s == null) continue;
                var item = i < items.Count ? items[i] : null;
                s.Item = item;
                if (item == null)
                {
                    if (s.Icon != null) s.Icon.enabled = false;
                    if (s.Label != null) s.Label.text = "";
                }
                else
                {
                    if (s.Icon != null) { s.Icon.enabled = true; s.Icon.sprite = ItemIconFactory.Get(item); }
                    if (s.Label != null) s.Label.text = item is EquipmentDef ? "[E]" : "";
                }
            }
        }

        // ---- 预览（原逻辑不动）----

        void TryBindPreview()
        {
            if (PreviewImage == null) return;
            var pc = PlayerController.Instance;          // 改：用 Instance 而非局部变量缓存后立即用
            if (pc == null) return;                      // 持久层创建时无玩家，早退
            if (_playerModel != null) return;            // 已绑
            // I-1: release any previous preview resources before re-creating (cross-scene rebind)
            if (_previewCam != null) { Destroy(_previewCam.gameObject); _previewCam = null; }
            if (_previewRT != null) { _previewRT.Release(); Destroy(_previewRT); _previewRT = null; }
            _playerModel = pc.transform;

            int layer = -1;
            for (int i = 0; i < 32; i++)
                if (LayerMask.LayerToName(i) == "Preview") { layer = i; break; }
            if (layer < 0) { Debug.LogWarning("[InventoryPanel] 缺少 'Preview' Layer，模型预览禁用。", this); PreviewImage.enabled = false; return; }

            _previewRT = new RenderTexture(512, 512, 16) { antiAliasing = 4 };
            PreviewImage.texture = _previewRT;

            var camGo = new GameObject("InventoryPreviewCamera");
            camGo.hideFlags = HideFlags.HideAndDontSave;
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 0f);
            _previewCam.fieldOfView = PreviewFov;
            _previewCam.cullingMask = 1 << layer;
            _previewCam.targetTexture = _previewRT;
            _previewCam.enabled = false;

            _previewLayer = layer;
            _restoreLayer = pc.gameObject.layer;
        }

        int _previewLayer = -1, _restoreLayer = 0;

        void LateUpdate()
        {
            if (!IsOpen) return;
            if (_playerModel == null) TryBindPreview();          // 懒绑/重绑
            if (_previewCam == null || _playerModel == null) return;
            Vector3 target = _playerModel.position + Vector3.up * PreviewOffset.y;
            _previewCam.transform.position = target + _playerModel.forward * PreviewOffset.z;
            _previewCam.transform.LookAt(target);
            _previewCam.Render();
        }

        protected virtual void OnDisable() { }

        void TeardownPreview()
        {
            if (_playerModel != null && _previewLayer >= 0)
                SetLayerRecursively(_playerModel, _restoreLayer);
            if (_previewCam != null) Destroy(_previewCam.gameObject);
            if (_previewRT != null) { _previewRT.Release(); Destroy(_previewRT); }
        }

        static void SetLayerRecursively(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayerRecursively(c, layer);
        }
    }
}
