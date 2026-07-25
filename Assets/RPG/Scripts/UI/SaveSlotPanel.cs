using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Player;
using RPG.UIMessages;
using UnityEngine.SceneManagement;

namespace RPG.UI
{
    public class SaveSlotPanel : UIPanel
    {
        public static SaveSlotPanel Instance;

        protected override void Awake() { base.Awake(); Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public enum SlotMode { Save, Load }

        [System.Serializable]
        public class SlotUI
        {
            public Button Button;
            public TMP_Text Label;
        }

        [Header("Slots (1..3)")]
        public SlotUI[] Slots = new SlotUI[3];

        [Header("Confirm")]
        public GameObject ConfirmDialog;
        public TMP_Text ConfirmText;
        public Button ConfirmYes;
        public Button ConfirmNo;

        [Header("Feedback")]
        public TMP_Text StatusText;

        SlotMode _mode;
        int _pendingSlot;
        Coroutine _statusRoutine;

        void OnEnable() { EventBus.Subscribe<SavePointTriggered>(OnSavePoint); }
        void OnDisable() { EventBus.Unsubscribe<SavePointTriggered>(OnSavePoint); }

        void OnSavePoint(SavePointTriggered _)
        {
            if (UIManager.Instance == null) return;
            if (!IsOpen && !UIManager.Instance.HasOpenPanel)
            {
                UIManager.Instance.OpenPanel(this);
                OpenSave();
            }
        }

        public void OpenSave() { _mode = SlotMode.Save; ShowConfirm(false); Refresh(); }
        public void OpenLoad() { _mode = SlotMode.Load; ShowConfirm(false); Refresh(); }

        public void OnSlotClicked(int slot)
        {
            if (slot < 1 || slot > 3) return;
            if (_mode == SlotMode.Load)
            {
                if (SaveSystem.Instance == null || !SaveSystem.Instance.HasSlot(slot)) return;
                Time.timeScale = 1f;
                // 场景切换会销毁所有面板，但 InputRouter 跨场景存活——先排空面板栈（含 UI 上下文），
                // 否则加载后 Current 仍是 UI，玩家无法移动。
                if (UIManager.Instance != null) UIManager.Instance.CloseAllPanels();
                SceneLoader.Instance.LoadFromSlot(slot);
                return;
            }
            // Save 模式：已有档 → 二次确认；空槽直接存
            if (SaveSystem.Instance != null && SaveSystem.Instance.HasSlot(slot))
            {
                _pendingSlot = slot;
                if (ConfirmText != null) ConfirmText.text = "覆盖槽位 " + slot + " 的存档？";
                ShowConfirm(true);
            }
            else DoSave(slot);
        }

        public void OnConfirmYes()
        {
            ShowConfirm(false);
            if (_pendingSlot < 1 || _pendingSlot > 3) return;
            DoSave(_pendingSlot);
        }

        public void OnConfirmNo() { ShowConfirm(false); }

        void DoSave(int slot)
        {
            if (SaveApplier.Instance != null)
                SaveApplier.Instance.Save(slot, SceneManager.GetActiveScene().name);
            Refresh();
            ShowStatus("已保存到槽位 " + slot);
        }

        void ShowConfirm(bool show)
        {
            if (ConfirmDialog != null) ConfirmDialog.SetActive(show);
        }

        void ShowStatus(string msg)
        {
            if (StatusText == null) return;
            StatusText.text = msg;
            if (_statusRoutine != null) StopCoroutine(_statusRoutine);
            _statusRoutine = StartCoroutine(ClearStatus(1.5f));
        }

        IEnumerator ClearStatus(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (StatusText != null) StatusText.text = "";
        }

        void Refresh()
        {
            if (Slots == null) return;
            SaveMeta meta = SaveSystem.Instance != null ? SaveSystem.Instance.GetMeta() : new SaveMeta();
            for (int i = 0; i < Slots.Length; i++)
            {
                var s = Slots[i];
                if (s?.Button == null) continue;
                int slot = i + 1;
                bool exists = i < meta.exists.Length && meta.exists[i];
                string time = i < meta.time.Length ? (meta.time[i] ?? "") : "";
                string scene = i < meta.scene.Length ? (meta.scene[i] ?? "") : "";
                if (s.Label != null)
                    s.Label.text = exists ? ("槽 " + slot + "\n" + time + "\n" + scene) : ("槽 " + slot + "\n（空）");
                if (_mode == SlotMode.Load) s.Button.interactable = exists;
                else s.Button.interactable = true;
            }
        }

        void Update()
        {
            if (InputRouter.Instance == null) return;
            if (!IsOpen) return;
            if (InputRouter.Instance.EscapePressed && UIManager.Instance.Current == this)
            {
                if (ConfirmDialog != null && ConfirmDialog.activeSelf) ShowConfirm(false);
                else UIManager.Instance.ClosePanel();
            }
        }
    }
}
