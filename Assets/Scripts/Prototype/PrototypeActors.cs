using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeProjectile : MonoBehaviour
    {
        private Vector2 velocity;
        private float damage;
        private bool friendly;
        private int remainingPierces;
        private float life = 3f;

        public static PrototypeProjectile Create(
            Vector2 position,
            Vector2 direction,
            float speed,
            float damage,
            bool friendly,
            Color color,
            int pierce = 0)
        {
            GameObject root = PrototypeArt.Dot("Projectile", null, position, friendly ? new Vector2(0.22f, 0.12f) : new Vector2(0.25f, 0.25f), color, 30);
            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.42f;
            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            PrototypeProjectile projectile = root.AddComponent<PrototypeProjectile>();
            projectile.velocity = direction.normalized * speed;
            projectile.damage = damage;
            projectile.friendly = friendly;
            projectile.remainingPierces = pierce;
            return projectile;
        }

        private void Update()
        {
            transform.position += (Vector3)(velocity * Time.deltaTime);
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (friendly)
            {
                PrototypeEnemy enemy = other.GetComponent<PrototypeEnemy>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage, velocity.normalized);
                    if (remainingPierces-- <= 0)
                    {
                        Destroy(gameObject);
                    }
                    return;
                }

                if (other.GetComponent<PrototypePlayer>() != null || other.isTrigger)
                {
                    return;
                }
            }
            else
            {
                PrototypePlayer player = other.GetComponent<PrototypePlayer>();
                if (player != null)
                {
                    player.TakeDamage(damage, velocity.normalized);
                    Destroy(gameObject);
                    return;
                }

                if (other.GetComponent<PrototypeEnemy>() != null || other.isTrigger)
                {
                    return;
                }
            }

            Destroy(gameObject);
        }
    }

    public enum EnemyKind
    {
        BrambleRunner,
        SporeShooter,
        LanternMoth,
        ForestGuardian
    }

    public sealed class PrototypeEnemy : MonoBehaviour, IDamageable
    {
        private EnemyKind kind;
        private Rigidbody2D body;
        private PrototypePlayer player;
        private float health;
        private float maxHealth;
        private float attackTimer;
        private float contactTimer;
        private Vector2 home;
        private bool alive = true;
        private bool flying;
        private SpriteRenderer spriteRenderer;

        public bool IsAlive { get { return alive; } }
        public bool IsBoss { get { return kind == EnemyKind.ForestGuardian; } }
        public float HealthNormalized { get { return maxHealth <= 0f ? 0f : health / maxHealth; } }

        public static PrototypeEnemy Create(EnemyKind kind, Vector2 position)
        {
            Color color = new Color(0.72f, 0.24f, 0.2f);
            Vector2 size = new Vector2(0.9f, 0.8f);
            float health = 55f;
            if (kind == EnemyKind.SporeShooter)
            {
                color = new Color(0.45f, 0.24f, 0.58f);
                size = new Vector2(0.9f, 1.15f);
                health = 75f;
            }
            else if (kind == EnemyKind.LanternMoth)
            {
                color = new Color(0.92f, 0.62f, 0.2f);
                size = new Vector2(1.05f, 0.62f);
                health = 42f;
            }
            else if (kind == EnemyKind.ForestGuardian)
            {
                color = new Color(0.18f, 0.48f, 0.28f);
                size = new Vector2(2.4f, 3f);
                health = 780f;
            }

            GameObject root = PrototypeArt.Dot(kind.ToString(), null, position, size, color, 15);
            CapsuleCollider2D collider = root.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.85f, 0.9f);
            Rigidbody2D rigidbody = root.AddComponent<Rigidbody2D>();
            rigidbody.freezeRotation = true;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            PrototypeEnemy enemy = root.AddComponent<PrototypeEnemy>();
            enemy.kind = kind;
            enemy.health = health;
            enemy.maxHealth = health;
            enemy.body = rigidbody;
            enemy.spriteRenderer = root.GetComponent<SpriteRenderer>();
            enemy.home = position;
            enemy.flying = kind == EnemyKind.LanternMoth;
            if (enemy.flying)
            {
                rigidbody.gravityScale = 0f;
                collider.isTrigger = true;
            }

            if (kind == EnemyKind.ForestGuardian)
            {
                PrototypeArt.Block("Guardian Horn L", root.transform, new Vector2(-0.62f, 1.52f), new Vector2(0.38f, 0.85f), new Color(0.8f, 0.76f, 0.53f), 14).transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
                PrototypeArt.Block("Guardian Horn R", root.transform, new Vector2(0.62f, 1.52f), new Vector2(0.38f, 0.85f), new Color(0.8f, 0.76f, 0.53f), 14).transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            }
            return enemy;
        }

        private void Start()
        {
            player = FindFirstObjectByType<PrototypePlayer>();
            if (IsBoss)
            {
                PrototypeGame.Instance.RegisterBoss(this);
            }
        }

        private void Update()
        {
            if (!alive || player == null || !player.IsAlive)
            {
                return;
            }

            attackTimer -= Time.deltaTime;
            contactTimer -= Time.deltaTime;
            Vector2 toPlayer = player.transform.position - transform.position;

            if (flying)
            {
                Vector2 desired = (Vector2)player.transform.position + new Vector2(-Mathf.Sign(toPlayer.x) * 3.5f, 2.4f + Mathf.Sin(Time.time * 2.5f));
                transform.position = Vector2.MoveTowards(transform.position, desired, 2.6f * Time.deltaTime);
                if (toPlayer.magnitude < 10f && attackTimer <= 0f)
                {
                    ShootAtPlayer(13f, 11f, 0f);
                    attackTimer = 1.75f;
                }
                return;
            }

            if (kind == EnemyKind.BrambleRunner)
            {
                if (Mathf.Abs(toPlayer.x) < 10f)
                {
                    body.linearVelocity = new Vector2(Mathf.Sign(toPlayer.x) * 3.3f, body.linearVelocity.y);
                }
            }
            else if (kind == EnemyKind.SporeShooter)
            {
                if (Mathf.Abs(toPlayer.x) < 11f && attackTimer <= 0f)
                {
                    ShootAtPlayer(15f, 10f, 3f);
                    attackTimer = 1.55f;
                }
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            }
            else if (kind == EnemyKind.ForestGuardian)
            {
                UpdateBoss(toPlayer);
            }
        }

        private void UpdateBoss(Vector2 toPlayer)
        {
            if (Mathf.Abs(toPlayer.x) > 14f)
            {
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }

            if (attackTimer <= 0f)
            {
                int pattern = Random.Range(0, 3);
                if (pattern == 0)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        ShootAtPlayer(18f, 11f, i * 10f);
                    }
                    attackTimer = 2.1f;
                }
                else if (pattern == 1)
                {
                    body.linearVelocity = new Vector2(Mathf.Sign(toPlayer.x) * 9f, 8f);
                    attackTimer = 1.5f;
                }
                else
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 direction = Quaternion.Euler(0f, 0f, i * 18f) * Vector2.up;
                        PrototypeProjectile.Create(transform.position, direction, 8f, 16f, false, new Color(0.42f, 0.95f, 0.4f));
                    }
                    attackTimer = 1.8f;
                }
            }
            else if (Mathf.Abs(body.linearVelocity.x) < 1f)
            {
                body.linearVelocity = new Vector2(Mathf.Sign(toPlayer.x) * 1.7f, body.linearVelocity.y);
            }
        }

        private void ShootAtPlayer(float damage, float speed, float spread)
        {
            Vector2 direction = ((Vector2)player.transform.position + Vector2.up * 0.25f - (Vector2)transform.position).normalized;
            direction = Quaternion.Euler(0f, 0f, spread) * direction;
            PrototypeProjectile.Create(transform.position, direction, speed, damage, false, new Color(0.84f, 0.34f, 0.86f));
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            PrototypePlayer hitPlayer = collision.collider.GetComponent<PrototypePlayer>();
            if (hitPlayer == null || contactTimer > 0f)
            {
                return;
            }

            float amount = IsBoss ? 24f : kind == EnemyKind.BrambleRunner ? 16f : 10f;
            hitPlayer.TakeDamage(amount, (hitPlayer.transform.position - transform.position).normalized);
            contactTimer = 0.75f;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!flying || contactTimer > 0f)
            {
                return;
            }
            PrototypePlayer hitPlayer = other.GetComponent<PrototypePlayer>();
            if (hitPlayer != null)
            {
                hitPlayer.TakeDamage(12f, (hitPlayer.transform.position - transform.position).normalized);
                contactTimer = 0.8f;
            }
        }

        public void TakeDamage(float amount, Vector2 hitDirection)
        {
            if (!alive)
            {
                return;
            }

            health -= amount;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(spriteRenderer.color, Color.white, 0.4f);
            }
            if (!flying && body != null)
            {
                body.AddForce(hitDirection.normalized * 1.4f, ForceMode2D.Impulse);
            }
            if (health <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            alive = false;
            if (IsBoss)
            {
                PrototypeGame.Instance.BossDefeated();
            }
            else if (Random.value < 0.55f)
            {
                PrototypePickup.CreateSupply(transform.position, Random.value < 0.38f);
            }
            Destroy(gameObject);
        }
    }

    public sealed class PrototypePickup : MonoBehaviour
    {
        private int weaponIndex = -1;
        private bool healing;

        public static PrototypePickup CreateWeapon(Vector2 position, int index, Color color)
        {
            GameObject root = PrototypeArt.Block("Weapon Pickup " + index, null, position, new Vector2(0.9f, 0.28f), color, 12);
            root.transform.rotation = Quaternion.Euler(0f, 0f, -12f);
            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 1.2f;
            PrototypePickup pickup = root.AddComponent<PrototypePickup>();
            pickup.weaponIndex = index;
            return pickup;
        }

        public static PrototypePickup CreateSupply(Vector2 position, bool healing)
        {
            Color color = healing ? new Color(0.95f, 0.25f, 0.28f) : new Color(0.28f, 0.8f, 0.96f);
            GameObject root = PrototypeArt.Dot(healing ? "Health Fruit" : "Ammo Seed", null, position + Vector2.up * 0.45f, new Vector2(0.42f, 0.42f), color, 13);
            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            PrototypePickup pickup = root.AddComponent<PrototypePickup>();
            pickup.healing = healing;
            return pickup;
        }

        private void Update()
        {
            transform.Rotate(0f, 0f, 45f * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PrototypePlayer player = other.GetComponent<PrototypePlayer>();
            if (player == null)
            {
                return;
            }

            if (weaponIndex >= 0)
            {
                player.UnlockWeapon(weaponIndex);
            }
            else if (healing)
            {
                player.Heal(28f);
                PrototypeGame.Instance.ShowMessage("Forest fruit  +28 health", 1.3f);
            }
            else
            {
                int index = player.ActiveWeapon;
                player.AddAmmo(index, Mathf.Max(8, player.Definitions[index].startingAmmo / 3));
                PrototypeGame.Instance.ShowMessage(player.Definitions[index].shortName + " ammunition", 1.3f);
            }
            Destroy(gameObject);
        }
    }

    public sealed class PrototypeCheckpoint : MonoBehaviour
    {
        private bool activated;
        private SpriteRenderer glowRenderer;

        public static PrototypeCheckpoint Create(Vector2 position)
        {
            GameObject root = PrototypeArt.Block("Checkpoint Lantern", null, position, new Vector2(0.34f, 2.5f), new Color(0.3f, 0.23f, 0.16f), 5);
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(3f, 1.2f);
            PrototypeCheckpoint checkpoint = root.AddComponent<PrototypeCheckpoint>();
            GameObject glow = PrototypeArt.Dot("Lantern Glow", root.transform, Vector2.up * 0.72f, new Vector2(0.55f, 0.55f), new Color(0.96f, 0.52f, 0.12f), 6);
            checkpoint.glowRenderer = glow.GetComponent<SpriteRenderer>();
            return checkpoint;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (activated)
            {
                return;
            }
            PrototypePlayer player = other.GetComponent<PrototypePlayer>();
            if (player == null)
            {
                return;
            }
            activated = true;
            glowRenderer.color = new Color(0.45f, 1f, 0.72f);
            player.ActivateCheckpoint((Vector2)transform.position + new Vector2(0f, 1.4f));
        }
    }

    public sealed class PrototypeHazard : MonoBehaviour
    {
        private float damage;
        private float cooldown;

        public static PrototypeHazard CreateSpikes(Vector2 position, Vector2 size, float damage)
        {
            GameObject root = PrototypeArt.Block("Thorn Trap", null, position, size, new Color(0.56f, 0.16f, 0.22f), 8);
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            PrototypeHazard hazard = root.AddComponent<PrototypeHazard>();
            hazard.damage = damage;
            return hazard;
        }

        private void Update()
        {
            cooldown -= Time.deltaTime;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (cooldown > 0f)
            {
                return;
            }
            PrototypePlayer player = other.GetComponent<PrototypePlayer>();
            if (player != null)
            {
                player.TakeDamage(damage, Vector2.up);
                cooldown = 0.8f;
            }
        }
    }

    public sealed class PrototypeCameraFollow : MonoBehaviour
    {
        private Transform target;
        private Vector3 velocity;

        public void SetTarget(Transform value)
        {
            target = value;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }
            float targetX = Mathf.Clamp(target.position.x + 2f, 0f, 146f);
            float targetY = Mathf.Clamp(target.position.y + 1.2f, 2.5f, 8f);
            Vector3 desired = new Vector3(targetX, targetY, -10f);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, 0.22f);
        }
    }
}
