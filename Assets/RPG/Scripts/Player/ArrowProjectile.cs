using UnityEngine;

namespace RPG.Player
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class ArrowProjectile : MonoBehaviour
    {
        public float Speed = 20f;
        public float Damage = 10f;
        public float Lifetime = 5f;
        public GameObject HitVfxPrefab;
        
        Rigidbody _rb;
        
        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false; 
            GetComponent<Collider>().isTrigger = true;
            Destroy(gameObject, Lifetime);
        }
        
        void FixedUpdate()
        {
            _rb.MovePosition(transform.position + transform.forward * Speed * Time.fixedDeltaTime);
        }
        
        void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) return; // Ignore shooter
            
            // Apply damage if the target has a TakeDamage method
            other.SendMessage("TakeDamage", Damage, SendMessageOptions.DontRequireReceiver);
            
            if (HitVfxPrefab != null)
            {
                Instantiate(HitVfxPrefab, transform.position, Quaternion.identity);
            }
            Destroy(gameObject);
        }
    }
}
