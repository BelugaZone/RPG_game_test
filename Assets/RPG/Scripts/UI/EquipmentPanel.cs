using UnityEngine;
namespace RPG.UI
{
    /// <summary>
    /// 已废弃：换装功能已并入 <see cref="InventoryPanel"/>（暗黑式：左预览右背包，点击换装）。
    /// 此类仅保留以兼容场景中的旧组件引用，运行时不再做任何事。
    /// 清理场景时可直接从 EquipmentPanel 物体上移除该组件并删除该物体。
    /// </summary>
    public class EquipmentPanel : UIPanel
    {
        protected override void Awake()
        {
            // 不参与 UIPanel 淡入淡出，直接隐藏整个物体，避免旧面板残留遮挡。
            base.Awake();
            gameObject.SetActive(false);
        }
    }
}
