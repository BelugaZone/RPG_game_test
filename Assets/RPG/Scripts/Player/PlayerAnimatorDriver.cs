using UnityEngine;
namespace RPG.Player
{
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimatorDriver : MonoBehaviour
    {
        Animator _a;
        void Awake() { _a = GetComponent<Animator>(); }
        public void SetSpeed(float v)
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetFloat("Speed", v, 0.1f, Time.deltaTime);
        }
        public void SetGrounded(bool g)
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetBool("Grounded", g);
        }
        public void TriggerJump()
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetTrigger("Jump");
        }
        public void TriggerAttack()
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetTrigger("Attack");
        }
        public void SetBowCharging(bool charging)
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetBool("BowCharging", charging);
        }
        public void TriggerShootBow()
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.SetTrigger("ShootBow");
        }
        public void SetDash(bool d)
        {
            if (_a == null || _a.runtimeAnimatorController == null) return;
            _a.speed = d ? 1.6f : 1f;
        }
    }
}
