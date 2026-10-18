using System;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Health System")]
    public class HealthSystem : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float invulnerabilityDuration = 0.4f;
        [SerializeField] private bool destroyOnDeath = false;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public bool IsDead => CurrentHealth <= 0;
        public bool IsInvulnerable => _invulnTimer > 0f;
        public float HealthFraction => Mathf.Clamp01((float)CurrentHealth / Mathf.Max(1, maxHealth));

        public event Action<int, Vector3> OnDamaged;
        public event Action OnDied;
        public event Action OnHealed;

        private float _invulnTimer;
        private Renderer[] _renderers;

        private void Awake()
        {
            CurrentHealth = maxHealth;
            _renderers = GetComponentsInChildren<Renderer>();

            if (CompareTag("Player") || gameObject.name == "Ari")
            {
                if (GetComponent<Collider>() == null)
                {
                    var col = gameObject.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0f, 0.9f, 0f);
                    col.radius = 0.38f;
                    col.height = 1.8f;
                }
                gameObject.tag = "Player";
            }
        }

        private void Update()
        {
            if (_invulnTimer > 0f)
            {
                _invulnTimer -= Time.deltaTime;
                // Subtle flicker during invulnerability
                if (_renderers != null && _renderers.Length > 0)
                {
                    bool visible = (Mathf.FloorToInt(_invulnTimer * 20f) % 2) == 0;
                    for (int i = 0; i < _renderers.Length; i++)
                    {
                        if (_renderers[i] != null) _renderers[i].enabled = visible;
                    }
                }
            }
            else if (_renderers != null && _renderers.Length > 0 && !_renderers[0].enabled && !IsDead)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null) _renderers[i].enabled = true;
                }
            }
        }

        public void SetMaxHealth(int amount, bool fill = true)
        {
            maxHealth = amount;
            if (fill) CurrentHealth = maxHealth;
        }

        public bool TakeDamage(int damage, Vector3 hitPoint = default)
        {
            if (IsDead || IsInvulnerable) return false;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            _invulnTimer = invulnerabilityDuration;

            OnDamaged?.Invoke(damage, hitPoint);

            if (CurrentHealth <= 0)
            {
                Die();
            }

            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealed?.Invoke();
        }

        public void ResetInvulnerability()
        {
            _invulnTimer = 0f;
        }

        public void FullHeal()
        {
            CurrentHealth = maxHealth;
            _invulnTimer = 0f;
            OnHealed?.Invoke();
        }

        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            _invulnTimer = 0f;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null) _renderers[i].enabled = true;
                }
            }
        }

        private void Die()
        {
            OnDied?.Invoke();
            if (destroyOnDeath)
            {
                Destroy(gameObject, 0.1f);
            }
        }
    }
}
