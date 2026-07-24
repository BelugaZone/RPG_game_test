using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using RPG.Core;
using RPG.Player;
using RPG.Data;
namespace RPG.UI
{
    /// <summary>
    /// 暗黑式装备/背包一体面板：
    ///   左侧 = 角色模型实时预览（RenderTexture + 专用预览相机）
    ///   右侧 = 已装备槽（Weapon/Shield，点击卸下回背包）+ 背包网格（点击装备/替换）
    /// 换装不再是独立面板，直接在这里完成。
    /// </summary>
    public class InventoryPanel : UIPanel
    {
        [Header("Wiring")]
        public InventoryModel Model;
        public Transform SlotGridRoot;          // 右侧背包格子容器（GridLayoutGroup）
        public Transform EquipSlotsRoot;        // 已装备槽容器（Weapon/Shield 两个格子）
        public GameObject SlotButtonPrefab;     // 复用 EquipmentSlotButton.prefab
        public RawImage PreviewImage;           // 左侧模型预览
        public TMP_Text EquipmentHeader;        // 可选：当前装备文字

        [Header("Preview")]
        public Vector3 PreviewOffset = new Vector3(0f, 1f, 2.6f);
        public float PreviewFov = 30f;

        static readonly string[] EquipSlots = { "Weapon", "Shield" };

        Camera _previewCam;
        RenderTexture _previewRT;
        Transform _playerModel;
        bool _built;

        protected override void Awake()
        {
            // 先让基类把面板初始化为隐藏状态（CanvasGroup.alpha = 0，不拦截射线）
            base.Awake();
            // 注意：不能在这里 gameObject.SetActive(false)。
            // B 键的监听在本脚本的 Update 里，GameObject 被禁用后 Update 不会执行，
            // 面板将永远无法被重新激活（死锁）。初始隐藏已由基类 CanvasGroup 完成。
        }

        void Start()
        {
            BuildAll();
        }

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
                    // 面板物体可能被禁用（初始隐藏），先激活再打开，否则淡入协程无法启动
                    if (!gameObject.activeSelf) gameObject.SetActive(true);
                    UIManager.Instance.OpenPanel(this);
                }
            }
            // 面板开关时同步 Preview 层（IsOpen 由 UIPanel 基类维护）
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

        protected virtual void OnEnable()
        {
            if (IsOpen) Refresh();
        }

        void BuildAll()
        {
            if (_built) return;
            _built = true;
            EventBus.Subscribe<InventoryChanged>(OnInvChanged);
            EventBus.Subscribe<EquipmentChanged>(OnEqChanged);
            BuildEquipSlots();
            SetupPreview();
            Refresh();
        }

        void BuildEquipSlots()
        {
            if (EquipSlotsRoot == null || SlotButtonPrefab == null) return;
            foreach (var slot in EquipSlots)
            {
                var go = Instantiate(SlotButtonPrefab, EquipSlotsRoot);
                go.name = "EquipSlot_" + slot;
                var captured = slot;
                go.GetComponent<Button>().onClick.AddListener(() => OnEquipSlotClicked(captured));
            }
        }

        void OnEquipSlotClicked(string slot)
        {
            var em = EquipmentManager.Instance;
            if (em == null || !em.Current.TryGetValue(slot, out var itemId)) return;
            // 卸下 → 回背包
            var def = em.FindDef(itemId);
            em.Unequip(slot);
            if (Model != null && def != null) Model.Add(def);
        }

        void OnBackpackItemClicked(ItemDef item)
        {
            if (item == null) return;
            var em = EquipmentManager.Instance;
            if (em == null) return;
            var eqDef = item as EquipmentDef;
            if (eqDef == null) return; // 消耗品等不可装备
            if (Model != null) Model.Remove(item);
            // 同槽位旧装备回背包（替换换装）
            if (em.Current.TryGetValue(eqDef.Slot, out var oldId))
            {
                var oldDef = em.FindDef(oldId);
                if (oldDef != null && Model != null) Model.Add(oldDef);
            }
            em.Equip(eqDef);
        }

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
            for (int i = 0; i < EquipSlotsRoot.childCount && i < EquipSlots.Length; i++)
            {
                var child = EquipSlotsRoot.GetChild(i);
                var label = child.GetComponentInChildren<TMP_Text>();
                string itemId = em != null && em.Current.TryGetValue(EquipSlots[i], out var id) ? id : null;
                if (label != null) label.text = string.IsNullOrEmpty(itemId) ? EquipSlots[i] + "\n(空)" : EquipSlots[i] + "\n" + itemId;
            }
            if (EquipmentHeader != null)
            {
                string w = em != null && em.Current.TryGetValue("Weapon", out var wid) ? wid : "-";
                string s = em != null && em.Current.TryGetValue("Shield", out var sid) ? sid : "-";
                EquipmentHeader.text = "Weapon: " + w + "   Shield: " + s;
            }
        }

        void RefreshBackpack()
        {
            if (SlotGridRoot == null || SlotButtonPrefab == null) return;
            for (int i = SlotGridRoot.childCount - 1; i >= 0; i--)
                Destroy(SlotGridRoot.GetChild(i).gameObject);
            if (Model == null) return;
            foreach (var item in Model.Items)
            {
                if (item == null) continue;
                var go = Instantiate(SlotButtonPrefab, SlotGridRoot);
                var label = go.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = item.DisplayName;
                var captured = item;
                var btn = go.GetComponent<Button>();
                if (btn != null) btn.onClick.AddListener(() => OnBackpackItemClicked(captured));
                // 可装备的高亮提示：EquipmentDef 实例在文字后加标记
                if (captured is EquipmentDef && label != null) label.text += " [E]";
            }
        }

        void SetupPreview()
        {
            if (PreviewImage == null) return;
            var pc = PlayerController.Instance;
            if (pc == null) { PreviewImage.enabled = false; return; }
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
            _previewCam.enabled = false; // 手动渲染

            // 打开面板期间把玩家模型挪到 Preview 层（在 Update 打开时执行，此处只记录层号）
            _previewLayer = layer;
            _restoreLayer = pc.gameObject.layer;
        }

        int _previewLayer = -1, _restoreLayer = 0;

        void LateUpdate()
        {
            if (_previewCam == null || _playerModel == null || !IsOpen) return;
            Vector3 target = _playerModel.position + Vector3.up * PreviewOffset.y;
            _previewCam.transform.position = target + _playerModel.forward * PreviewOffset.z;
            _previewCam.transform.LookAt(target);
            _previewCam.Render();
        }

        protected virtual void OnDisable() { /* keep layer while fading */ }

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
