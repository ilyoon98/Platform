using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ForestGunPrototype
{
    [Serializable]
    public sealed class WeaponDefinition
    {
        public string name;
        public string shortName;
        public Color color;
        public float damage;
        public float shotInterval;
        public float projectileSpeed;
        public int pellets;
        public float spreadDegrees;
        public int magazineSize;
        public int startingAmmo;
        public int maxAmmo;
        public int pierce;
    }

    public sealed class PrototypePlayer : MonoBehaviour, IDamageable
    {
        public const float MaxHealth = 100f;

        private readonly List<WeaponDefinition> definitions = new List<WeaponDefinition>();
        private readonly bool[] unlocked = new bool[4];
        private readonly int[] ammo = new int[4];

        private Rigidbody2D body;
        private CapsuleCollider2D bodyCollider;
        private Transform visualRoot;
        private Transform gunPivot;
        private SpriteRenderer gunRenderer;
        private Camera mainCamera;
        private float health = MaxHealth;
        private float lastDamageTime = -100f;
        private float lastShotTime = -100f;
        private float groundedGrace;
        private float jumpBuffer;
        private float contactDamageLock;
        private int activeWeapon;
        private bool weaponWheelOpen;
        private int wheelHoverIndex;
        private bool dead;
        private Vector2 aimDirection = Vector2.right;

        public bool IsAlive { get { return !dead; } }
        public float Health { get { return health; } }
        public float HealthNormalized { get { return health / MaxHealth; } }
        public int ActiveWeapon { get { return activeWeapon; } }
        public string ActiveWeaponName { get { return definitions.Count == 0 ? "" : definitions[activeWeapon].name; } }
        public int ActiveAmmo { get { return ammo[activeWeapon]; } }
        public bool WeaponWheelOpen { get { return weaponWheelOpen; } }
        public int WheelHoverIndex { get { return wheelHoverIndex; } }
        public IReadOnlyList<WeaponDefinition> Definitions { get { return definitions; } }
        public bool[] UnlockedWeapons { get { return unlocked; } }
        public int[] Ammunition { get { return ammo; } }

        public static PrototypePlayer Create(Vector2 position)
        {
            GameObject root = new GameObject("Player - Cat Adventurer");
            root.transform.position = position;
            PrototypePlayer player = root.AddComponent<PrototypePlayer>();
            player.BuildComponents();
            return player;
        }

        private void BuildComponents()
        {
            body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 3.2f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            bodyCollider = gameObject.AddComponent<CapsuleCollider2D>();
            bodyCollider.size = new Vector2(0.72f, 1.45f);
            bodyCollider.offset = new Vector2(0f, 0.04f);

            visualRoot = new GameObject("Cat Visual").transform;
            visualRoot.SetParent(transform, false);
            PrototypeArt.Block("Body", visualRoot, Vector2.zero, new Vector2(0.62f, 0.82f), new Color(0.91f, 0.74f, 0.36f), 20);
            PrototypeArt.Dot("Head", visualRoot, new Vector2(0f, 0.58f), new Vector2(0.68f, 0.58f), new Color(0.96f, 0.79f, 0.42f), 21);
            GameObject leftEar = PrototypeArt.Block("Left Ear", visualRoot, new Vector2(-0.21f, 0.92f), new Vector2(0.25f, 0.25f), new Color(0.96f, 0.79f, 0.42f), 20);
            leftEar.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            GameObject rightEar = PrototypeArt.Block("Right Ear", visualRoot, new Vector2(0.21f, 0.92f), new Vector2(0.25f, 0.25f), new Color(0.96f, 0.79f, 0.42f), 20);
            rightEar.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            PrototypeArt.Dot("Eye", visualRoot, new Vector2(0.19f, 0.64f), new Vector2(0.08f, 0.1f), new Color(0.08f, 0.09f, 0.1f), 23);
            GameObject tail = PrototypeArt.Block("Tail", visualRoot, new Vector2(-0.4f, -0.1f), new Vector2(0.16f, 0.72f), new Color(0.83f, 0.62f, 0.27f), 18);
            tail.transform.rotation = Quaternion.Euler(0f, 0f, -28f);

            gunPivot = new GameObject("Gun Pivot").transform;
            gunPivot.SetParent(transform, false);
            gunPivot.localPosition = new Vector3(0f, 0.22f, 0f);
            GameObject gun = PrototypeArt.Block("Weapon", gunPivot, new Vector2(0.42f, 0f), new Vector2(0.84f, 0.17f), Color.white, 25);
            gun.transform.localPosition = new Vector3(0.42f, 0f, 0f);
            gunRenderer = gun.GetComponent<SpriteRenderer>();
        }

        private void Awake()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
                bodyCollider = GetComponent<CapsuleCollider2D>();
            }

            mainCamera = Camera.main;
            CreateWeaponDefinitions();
            unlocked[0] = true;
            ammo[0] = definitions[0].startingAmmo;
        }

        private void Start()
        {
            ApplySnapshotIfPresent();
            UpdateWeaponVisual();
        }

        private void CreateWeaponDefinitions()
        {
            if (definitions.Count > 0)
            {
                return;
            }

            definitions.Add(new WeaponDefinition
            {
                name = "Trail Pistol",
                shortName = "PISTOL",
                color = new Color(0.95f, 0.83f, 0.3f),
                damage = 20f,
                shotInterval = 0.25f,
                projectileSpeed = 27f,
                pellets = 1,
                spreadDegrees = 1f,
                magazineSize = 12,
                startingAmmo = 84,
                maxAmmo = 120,
                pierce = 0
            });
            definitions.Add(new WeaponDefinition
            {
                name = "Bark Scattergun",
                shortName = "SHOTGUN",
                color = new Color(0.82f, 0.42f, 0.2f),
                damage = 11f,
                shotInterval = 0.72f,
                projectileSpeed = 23f,
                pellets = 6,
                spreadDegrees = 16f,
                magazineSize = 6,
                startingAmmo = 30,
                maxAmmo = 54,
                pierce = 0
            });
            definitions.Add(new WeaponDefinition
            {
                name = "Firefly SMG",
                shortName = "SMG",
                color = new Color(0.35f, 0.95f, 0.66f),
                damage = 9f,
                shotInterval = 0.085f,
                projectileSpeed = 31f,
                pellets = 1,
                spreadDegrees = 5f,
                magazineSize = 32,
                startingAmmo = 180,
                maxAmmo = 260,
                pierce = 0
            });
            definitions.Add(new WeaponDefinition
            {
                name = "Moonspike Rifle",
                shortName = "RIFLE",
                color = new Color(0.62f, 0.72f, 1f),
                damage = 58f,
                shotInterval = 0.85f,
                projectileSpeed = 40f,
                pellets = 1,
                spreadDegrees = 0f,
                magazineSize = 4,
                startingAmmo = 18,
                maxAmmo = 32,
                pierce = 2
            });
        }

        private void Update()
        {
            if (dead || Keyboard.current == null || Mouse.current == null)
            {
                return;
            }

            UpdateAim();
            UpdateWeaponWheel();
            UpdateJumpInput();
            UpdateRegeneration();
            contactDamageLock -= Time.deltaTime;

            if (!weaponWheelOpen && Mouse.current.leftButton.isPressed)
            {
                TryShoot();
            }

            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                BeginRespawn();
            }

            if (transform.position.y < -12f)
            {
                TakeDamage(999f, Vector2.up);
            }
        }

        private void FixedUpdate()
        {
            if (dead || Keyboard.current == null)
            {
                return;
            }

            float input = 0f;
            if (Keyboard.current.aKey.isPressed)
            {
                input -= 1f;
            }
            if (Keyboard.current.dKey.isPressed)
            {
                input += 1f;
            }

            float targetSpeed = input * 7.2f;
            body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x, targetSpeed, 35f * Time.fixedDeltaTime), body.linearVelocity.y);

            bool grounded = IsGrounded();
            groundedGrace = grounded ? 0.12f : groundedGrace - Time.fixedDeltaTime;
            jumpBuffer -= Time.fixedDeltaTime;
            if (jumpBuffer > 0f && groundedGrace > 0f)
            {
                body.linearVelocity = new Vector2(body.linearVelocity.x, 11.4f);
                jumpBuffer = 0f;
                groundedGrace = 0f;
            }

            if (input != 0f && Mathf.Abs(aimDirection.x) < 0.12f)
            {
                visualRoot.localScale = new Vector3(Mathf.Sign(input), 1f, 1f);
            }
        }

        private bool IsGrounded()
        {
            Vector2 origin = (Vector2)transform.position + Vector2.down * 0.68f;
            RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, new Vector2(0.55f, 0.08f), 0f, Vector2.down, 0.12f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && hits[i].collider != bodyCollider && !hits[i].collider.isTrigger)
                {
                    return true;
                }
            }
            return false;
        }

        private void UpdateJumpInput()
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
            {
                jumpBuffer = 0.13f;
            }

            if ((Keyboard.current.spaceKey.wasReleasedThisFrame || Keyboard.current.wKey.wasReleasedThisFrame) && body.linearVelocity.y > 3f)
            {
                body.linearVelocity = new Vector2(body.linearVelocity.x, body.linearVelocity.y * 0.55f);
            }
        }

        private void UpdateAim()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Vector2 direction = (Vector2)(mouseWorld - gunPivot.position);
            if (direction.sqrMagnitude > 0.01f)
            {
                aimDirection = direction.normalized;
            }

            float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            gunPivot.rotation = Quaternion.Euler(0f, 0f, angle);
            gunPivot.localScale = new Vector3(1f, aimDirection.x < 0f ? -1f : 1f, 1f);
            visualRoot.localScale = new Vector3(aimDirection.x < 0f ? -1f : 1f, 1f, 1f);
        }

        private void UpdateWeaponWheel()
        {
            bool qHeld = Keyboard.current.qKey.isPressed;
            if (qHeld && !weaponWheelOpen)
            {
                weaponWheelOpen = true;
                wheelHoverIndex = activeWeapon;
                Time.timeScale = 0.06f;
                Time.fixedDeltaTime = 0.02f * Time.timeScale;
            }

            if (weaponWheelOpen)
            {
                Vector2 fromCenter = Mouse.current.position.ReadValue() - new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                if (fromCenter.sqrMagnitude > 900f)
                {
                    float angle = Mathf.Atan2(fromCenter.y, fromCenter.x) * Mathf.Rad2Deg;
                    if (angle < 0f)
                    {
                        angle += 360f;
                    }
                    wheelHoverIndex = Mathf.FloorToInt((angle + 45f) / 90f) % 4;
                }
            }

            if (!qHeld && weaponWheelOpen)
            {
                weaponWheelOpen = false;
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
                if (unlocked[wheelHoverIndex])
                {
                    activeWeapon = wheelHoverIndex;
                    UpdateWeaponVisual();
                }
            }
        }

        private void TryShoot()
        {
            WeaponDefinition weapon = definitions[activeWeapon];
            if (Time.unscaledTime < lastShotTime + weapon.shotInterval || ammo[activeWeapon] <= 0)
            {
                return;
            }

            lastShotTime = Time.unscaledTime;
            ammo[activeWeapon]--;
            for (int i = 0; i < weapon.pellets; i++)
            {
                float spread = weapon.pellets == 1
                    ? UnityEngine.Random.Range(-weapon.spreadDegrees, weapon.spreadDegrees)
                    : Mathf.Lerp(-weapon.spreadDegrees, weapon.spreadDegrees, i / (float)(weapon.pellets - 1));
                Vector2 direction = Quaternion.Euler(0f, 0f, spread) * aimDirection;
                PrototypeProjectile.Create(
                    (Vector2)gunPivot.position + direction * 0.82f,
                    direction,
                    weapon.projectileSpeed,
                    weapon.damage,
                    true,
                    weapon.color,
                    weapon.pierce);
            }

            body.AddForce(-aimDirection * (activeWeapon == 1 ? 1.7f : activeWeapon == 3 ? 1.1f : 0.25f), ForceMode2D.Impulse);
        }

        public void TakeDamage(float amount, Vector2 hitDirection)
        {
            if (dead || contactDamageLock > 0f)
            {
                return;
            }

            health = Mathf.Max(0f, health - amount);
            lastDamageTime = Time.time;
            contactDamageLock = 0.35f;
            body.AddForce((hitDirection.normalized + Vector2.up * 0.45f) * 4f, ForceMode2D.Impulse);
            PrototypeGame.Instance.ShowMessage("OUCH!", 0.5f);
            if (health <= 0f)
            {
                BeginRespawn();
            }
        }

        public void Heal(float amount)
        {
            health = Mathf.Min(MaxHealth, health + amount);
        }

        private void UpdateRegeneration()
        {
            const float regenerationCap = 30f;
            if (health < regenerationCap && Time.time > lastDamageTime + 3f)
            {
                health = Mathf.MoveTowards(health, regenerationCap, 11f * Time.deltaTime);
            }
        }

        public void UnlockWeapon(int index)
        {
            if (index < 0 || index >= unlocked.Length)
            {
                return;
            }

            bool firstUnlock = !unlocked[index];
            unlocked[index] = true;
            ammo[index] = Mathf.Min(definitions[index].maxAmmo, ammo[index] + definitions[index].startingAmmo);
            activeWeapon = index;
            UpdateWeaponVisual();
            PrototypeGame.Instance.ShowMessage(firstUnlock ? definitions[index].name + " acquired" : definitions[index].shortName + " ammo", 2f);
        }

        public void AddAmmo(int weaponIndex, int amount)
        {
            if (weaponIndex < 0 || weaponIndex >= ammo.Length || !unlocked[weaponIndex])
            {
                return;
            }
            ammo[weaponIndex] = Mathf.Min(definitions[weaponIndex].maxAmmo, ammo[weaponIndex] + amount);
        }

        public void RefillUnlockedWeapons()
        {
            for (int i = 0; i < ammo.Length; i++)
            {
                if (unlocked[i])
                {
                    ammo[i] = Mathf.Max(ammo[i], Mathf.CeilToInt(definitions[i].startingAmmo * 0.65f));
                }
            }
        }

        public void ActivateCheckpoint(Vector2 respawnPosition)
        {
            health = MaxHealth;
            RefillUnlockedWeapons();
            PlayerSnapshot snapshot = new PlayerSnapshot
            {
                valid = true,
                checkpointPosition = respawnPosition,
                unlockedWeapons = (bool[])unlocked.Clone(),
                ammunition = (int[])ammo.Clone(),
                activeWeapon = activeWeapon
            };
            PrototypeSession.Snapshot = snapshot;
            PrototypeGame.Instance.ShowMessage("CHECKPOINT  •  health and supplies restored", 2.5f);
        }

        private void ApplySnapshotIfPresent()
        {
            PlayerSnapshot snapshot = PrototypeSession.Snapshot;
            if (!snapshot.valid)
            {
                return;
            }

            transform.position = snapshot.checkpointPosition;
            if (snapshot.unlockedWeapons != null)
            {
                Array.Copy(snapshot.unlockedWeapons, unlocked, Mathf.Min(unlocked.Length, snapshot.unlockedWeapons.Length));
            }
            if (snapshot.ammunition != null)
            {
                Array.Copy(snapshot.ammunition, ammo, Mathf.Min(ammo.Length, snapshot.ammunition.Length));
            }
            activeWeapon = Mathf.Clamp(snapshot.activeWeapon, 0, unlocked.Length - 1);
        }

        private void UpdateWeaponVisual()
        {
            if (gunRenderer != null && definitions.Count > activeWeapon)
            {
                gunRenderer.color = definitions[activeWeapon].color;
                Vector3 scale = gunRenderer.transform.localScale;
                scale.x = activeWeapon == 1 ? 1.15f : activeWeapon == 3 ? 1.35f : activeWeapon == 2 ? 0.95f : 0.82f;
                gunRenderer.transform.localScale = scale;
            }
        }

        private void BeginRespawn()
        {
            if (dead)
            {
                return;
            }
            dead = true;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            PrototypeGame.Instance.ShowMessage("Returning to checkpoint...", 1f);
            Invoke("ReloadScene", 0.85f);
        }

        private void ReloadScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
