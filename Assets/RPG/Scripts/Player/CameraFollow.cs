using UnityEngine;
using RPG.Core;
namespace RPG.Player
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform Target;
        public Vector3 PivotOffset = new Vector3(0, 1.6f, 0);
        public float Sensitivity = 3f;
        public float MinPitch = -30f, MaxPitch = 60f;
        public float Distance = 4f, MinDist = 2f, MaxDist = 6f;
        public float ZoomStep = 0.5f;
        public float CollisionRadius = 0.25f;
        public LayerMask CollisionMask;

        float _yaw, _pitch;
        float _shakeT, _shakeMag;

        void Start()
        {
            // Runtime fallback: Forest scene's Player is a prefab instance,
            // so serialized references cannot be wired at editor time.
            if (Target == null && PlayerController.Instance != null)
                Target = PlayerController.Instance.transform;
            if (CollisionMask == 0)
                CollisionMask = LayerMask.GetMask("Environment");
        }

        public void Shake(float duration, float magnitude) { _shakeT = duration; _shakeMag = magnitude; }

        /// <summary>供存档恢复等外部调用：直接设置相机 yaw（不影响 pitch）。</summary>
        public void SyncYaw(float yaw) { _yaw = yaw; }

        void LateUpdate()
        {
            if (Target == null) return;
            var input = InputRouter.Instance;
            if (input == null) return;
            Vector2 look = input.LookAxis;
            _yaw += look.x * Sensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * Sensitivity, MinPitch, MaxPitch);
            Distance = Mathf.Clamp(Distance - input.ZoomDelta * ZoomStep * 10f, MinDist, MaxDist);

            Vector3 pivot = Target.position + PivotOffset;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0);
            Vector3 wantDir = rot * Vector3.back;
            float dist = Distance;
            if (Physics.SphereCast(pivot, CollisionRadius, wantDir, out RaycastHit hit, Distance, CollisionMask))
                dist = hit.distance - 0.1f;

            Vector3 shake = Vector3.zero;
            if (_shakeT > 0f)
            {
                _shakeT -= Time.deltaTime;
                shake = Random.insideUnitSphere * _shakeMag * (_shakeT > 0 ? 1 : 0);
            }
            transform.position = pivot + wantDir * dist + shake;
            transform.rotation = rot;
        }
    }
}
