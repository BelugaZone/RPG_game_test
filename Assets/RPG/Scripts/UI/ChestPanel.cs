using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Data;
using RPG.Interaction;

namespace RPG.UI
{
    /// <summary>宝箱浏览面板：点击格子拾取到背包。挂入持久 UISystem.prefab（跨场景）。</summary>
    public class ChestPanel : UIPanel
    {
        public static ChestPanel Instance { get; private set; }
        public Transform SlotGridRoot;      // GridLayoutGroup 容器
        public GameObject SlotPrefab;        // InventorySlot.prefab（运行时加 ChestSlot 组件）
        public TMP_Text HeaderLabel;

        readonly List<ItemDef> _contents = new List<ItemDef>();
        Chest _chest;

        protected override void Awake() { Instance = this; base.Awake(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Open(Chest chest)
        {
            _chest = chest;
            _contents.Clear();
            var inv = InventoryModel.Instance;
            if (chest != null && inv != null)
            {
                foreach (var id in chest.ItemIds)
                {
                    var def = inv.FindById(id);
                    if (def != null) _contents.Add(def);
                }
            }
            if (UIManager.Instance != null) UIManager.Instance.OpenPanel(this);
            Refresh();
        }

        public void Take(int index)
        {
            if (index < 0 || index >= _contents.Count) return;
            InventoryModel.Instance?.Add(_contents[index]);
            _contents.RemoveAt(index);
            Refresh();
        }

        void Update()
        {
            if (!IsOpen || InputRouter.Instance == null) return;
            if (InputRouter.Instance.EscapePressed || Input.GetKeyDown(KeyCode.F))
            {
                if (UIManager.Instance != null) UIManager.Instance.ClosePanel();
            }
        }

        void Refresh()
        {
            if (SlotGridRoot == null) return;
            // 清旧槽
            for (int i = SlotGridRoot.childCount - 1; i >= 0; i--)
            {
                var go = SlotGridRoot.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(go);
                else DestroyImmediate(go);
            }
            // 按需实例化
            if (SlotPrefab != null)
            {
                for (int i = 0; i < _contents.Count; i++)
                {
                    var go = Instantiate(SlotPrefab, SlotGridRoot);
                    var cs = go.GetComponent<ChestSlot>();
                    if (cs == null) cs = go.AddComponent<ChestSlot>();
                    cs.Init(this, i);
                    cs.Item = _contents[i];
                    // ChestSlot.Icon 是 AddComponent 后未接线的字段，InventorySlot.prefab 的 Icon 是子物体 "Icon"。
                    // 自动接线：复用背包的图标渲染路径。
                    if (cs.Icon == null)
                    {
                        var iconT = go.transform.Find("Icon");
                        if (iconT != null) cs.Icon = iconT.GetComponent<UnityEngine.UI.Image>();
                    }
                    if (cs.Icon != null)
                    {
                        cs.Icon.enabled = true;
                        cs.Icon.sprite = ItemIconFactory.Get(_contents[i]);
                    }
                }
            }
            if (HeaderLabel != null)
                HeaderLabel.text = _contents.Count == 0 ? "箱子空了" : "宝箱";
        }
    }
}
