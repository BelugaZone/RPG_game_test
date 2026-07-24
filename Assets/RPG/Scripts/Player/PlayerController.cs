using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }
        public float WalkSpeed = 2f, RunSpeed = 5f, DashSpeed = 12.5f;
        public float JumpHeight = 1.2f, Gravity = -20f;
        public float DashDuration = 0.3f, DashCooldown = 0.8f;
        public float TurnSpeed = 12f;

        CharacterController _cc;
        Transform _cam;
        float _vy;
        float _dashTimer, _dashCd;
        Vector3 _dashDir;
        PlayerAnimatorDriver _anim;

        void Awake() { Instance = this; _cc = GetComponent<CharacterController>(); _anim = GetComponent<PlayerAnimatorDriver>(); }
        void Start() { _cam = Camera.main.transform; _cc.slopeLimit = 45f; _cc.stepOffset = 0.4f; }

        public void Teleport(Vector3 pos, float yaw)
        {
            _cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            _cc.enabled = true;
        }

        void Update()
        {
            var input = InputRouter.Instance;
            if (input == null) return;
            Vector2 mv = input.MoveAxis;
            Vector3 dir = Quaternion.Euler(0, _cam.eulerAngles.y, 0) * new Vector3(mv.x, 0, mv.y);
            dir = Vector3.ClampMagnitude(dir, 1f);

            _dashCd -= Time.deltaTime;
            if (input.DashPressed && _dashCd <= 0f && dir.sqrMagnitude > 0.01f)
            { _dashTimer = DashDuration; _dashCd = DashDuration + DashCooldown; _dashDir = dir.normalized; }

            float speed;
            Vector3 moveDir;
            if (_dashTimer > 0f)
            {
                _dashTimer -= Time.deltaTime;
                speed = DashSpeed; moveDir = _dashDir;
                if (_anim != null) _anim.SetDash(true);
            }
            else
            {
                speed = input.SprintHeld ? RunSpeed : WalkSpeed;
                moveDir = dir;
                if (_anim != null) _anim.SetDash(false);
            }

            if (moveDir.sqrMagnitude > 0.001f)
            {
                var targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, TurnSpeed * Time.deltaTime);
            }

            if (_cc.isGrounded)
            {
                _vy = -2f;
                if (input.JumpPressed) { _vy = Mathf.Sqrt(2f * -Gravity * JumpHeight); if (_anim != null) _anim.TriggerJump(); }
            }
            else _vy += Gravity * Time.deltaTime;

            Vector3 vel = moveDir * speed + Vector3.up * _vy;
            _cc.Move(vel * Time.deltaTime);

            float planar = new Vector2(mv.x, mv.y).magnitude * (input.SprintHeld ? 1f : 0.5f);
            if (_anim != null)
            {
                _anim.SetSpeed(planar);
                _anim.SetGrounded(_cc.isGrounded);
            }
        }
    }
}
