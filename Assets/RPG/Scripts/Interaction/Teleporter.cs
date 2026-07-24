using UnityEngine;
using RPG.Core;
namespace RPG.Interaction
{
    public class Teleporter : MonoBehaviour, IInteractable
    {
        public string TargetScene = "Forest";
        public string TargetSpawnPoint = "SpawnPoint";
        public string GetHint() => "按 F 前往 " + TargetScene;
        public void Interact() => SceneLoader.Instance.LoadScene(TargetScene, TargetSpawnPoint);
    }
}
