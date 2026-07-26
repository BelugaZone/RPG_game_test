using UnityEngine;

namespace RPG.Gameplay {
    public class AnimEventReceiver : MonoBehaviour
    {
        public void OnAnimEvent() { }
        public void OnAnimEvent(int i) { }
        public void OnAnimEvent(float f) { }
        public void OnAnimEvent(string s) { }
        public void OnAnimEvent(UnityEngine.AnimationEvent evt) { }
    }
}
