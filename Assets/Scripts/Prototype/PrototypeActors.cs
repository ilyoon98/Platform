using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed class PrototypeProjectile : MonoBehaviour
    {
        int attackId;public string TrapId="gallery.trap.arrow"; Vector2 velocity; float damage, remaining;bool friendly,sporeVisual;int pierces;PrototypeEnemy owner;
        public static void CancelOwner(PrototypeEnemy e){foreach(var p in FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None))if(p.owner==e){p.enabled=false;Destroy(p.gameObject);}} readonly HashSet<int> hitIds=new HashSet<int>();
        public static PrototypeProjectile Create(Vector2 p,Vector2 d,float speed,float damage,bool friendly,Color color,int pierce=0,PrototypeEnemy owner=null,float range=24)
        {
            var root=PrototypeArt.Block("Projectile",null,p,friendly?new Vector2(.38f,.055f):new Vector2(.23f,.23f),color,30);
            var asset = owner == null && !friendly ? "TrapArrow" : owner != null && owner.Kind == EnemyKind.SporeShooter ? "SporeShot" : "AmberShot";
            if (asset == "TrapArrow") root.transform.localScale = new Vector3(.48f, .18f, 1);
            bool spore=asset=="SporeShot"&&!friendly&&PrototypeSporeProjectileVisual.AttachFlight(root);
            if(!spore)PrototypeWorldArt.Fit(root, asset, friendly ? color : null);
            root.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            var b=root.AddComponent<PrototypeProjectile>();b.sporeVisual=spore;b.velocity=d.normalized*speed;b.damage=damage;b.friendly=friendly;b.pierces=pierce;b.owner=owner;b.attackId=owner!=null?owner.AttackId:0;b.remaining=range;return b;
        }
        void Update()
        {
            if(owner!=null&&!owner.IsAlive){Destroy(gameObject);return;}if(Time.deltaTime<=0)return;
            float distance=Mathf.Min(remaining,velocity.magnitude*Time.deltaTime);
            var hits=Physics2D.RaycastAll(transform.position,velocity.normalized,distance);
            for(int i=0;i<hits.Length;i++)
            {
                var hit=hits[i];
                var c=hit.collider;var enemy=c.GetComponentInParent<PrototypeEnemy>();var player=c.GetComponentInParent<PrototypePlayer>();
                if(friendly)
                {
                    if(player!=null)continue;
                    if(enemy!=null)
                    {
                        if(!enemy.IsAlive||!hitIds.Add(enemy.GetInstanceID()))continue;
                        hit=PrototypeCombat.PreferWeakPoint(enemy,hits,i);
                        bool critical=enemy.IsWeakPoint(hit);
                        enemy.TakeHit(damage*(critical?1.5f:1),velocity.normalized,hit.point,critical);
                        if(enemy.IsBoss||pierces--<=0){Destroy(gameObject);return;}continue;
                    }
                }
                else
                {
                    if(enemy!=null)continue;
                    if(player!=null){PrototypeGame.Instance.QueueDamage(player,damage,velocity.normalized,owner,owner==null?TrapId:"",attackId);if(owner!=null && owner.Kind==EnemyKind.LanternMoth)LanternMothVisual.Impact(hit.point);else if(sporeVisual)PrototypeSporeProjectileVisual.Impact(hit.point);else PrototypeGame.Instance.ImportedEffects.Play("impact",hit.point,.2f,.6f);Destroy(gameObject);return;}
                }
                if(c.isTrigger||c.GetComponent<PrototypeBulletPass>()!=null)continue;
                if(owner!=null && owner.Kind==EnemyKind.LanternMoth)LanternMothVisual.Impact(hit.point);else if(sporeVisual)PrototypeSporeProjectileVisual.Impact(hit.point);else PrototypeGame.Instance.Effects.Burst(hit.point,new Color(.85f,.76f,.5f),3);Destroy(gameObject);return;
            }
            transform.position+=(Vector3)(velocity.normalized*distance);remaining-=distance;if(remaining<=0)Destroy(gameObject);
        }
    }
    public enum EnemyKind { BrambleRunner, SporeShooter, LanternMoth, ForestGuardian }
    public sealed class PrototypeEnemy : MonoBehaviour, IDamageable
    {
        public EnemyKind Kind {get;private set;}
        public bool IsAlive {get;private set;}=true;
        public bool IsBoss=>Kind==EnemyKind.ForestGuardian;
        public float HealthNormalized=>Mathf.Max(0,health)/maxHealth;
        public string GalleryId=>"gallery.enemy."+Kind;
        public int Room; public int AttackId{get;private set;}static int nextAttackId;
        public bool Activated;
        const float BrambleWindupDuration = .5f;
        const float BrambleStrikeDuration = .24f;
        PrototypeBrambleVisual bramble;
        LanternMothVisual moth;
        float brambleStrikeRemaining;
        internal CircleCollider2D BrambleWeakPoint => bramble?.WeakCollider;
        public bool PreparingAttack=>windup>=0;
        public bool RecoveringAttack=>attackRecovery>0;
        float attackRecovery;
        Rigidbody2D body;CapsuleCollider2D hitbox;SpriteRenderer sprite;float health,maxHealth,cooldown=.8f,windup=-1,flash;int pattern;Color baseColor,bodyTint;Vector2 spawn,attackDirection;
        Transform visual;Transform[] wings;Vector3 wingRest;Vector2 weakRest;float foot,windupTotal,gait;PrototypeSpring squash,sway,knock;
        PrototypeSporeVisual mushroom;readonly RaycastHit2D[] groundHits=new RaycastHit2D[8];
        PrototypeGame G=>PrototypeGame.Instance;
        public static PrototypeEnemy Create(EnemyKind kind,Vector2 p,int room=0)
        {
            Color color=kind==EnemyKind.BrambleRunner?new Color(.64f,.3f,.24f):kind==EnemyKind.SporeShooter?new Color(.46f,.34f,.61f):kind==EnemyKind.LanternMoth?new Color(.86f,.62f,.27f):new Color(.25f,.49f,.37f);
            Vector2 size=kind==EnemyKind.ForestGuardian?new Vector2(2.5f,3.3f):kind==EnemyKind.LanternMoth?new Vector2(1.1f,.65f):new Vector2(.95f,1.2f);
            var root=new GameObject(kind.ToString());root.transform.position=p;
            var e=root.AddComponent<PrototypeEnemy>();e.Kind=kind;e.Room=room;e.spawn=p;e.baseColor=color;
            var bodyArt = PrototypeWorldArt.Load(kind.ToString());
            e.bodyTint = bodyArt == null ? color : Color.white;
            if (bodyArt == null) e.sprite = PrototypeArt.Dot("Body", root.transform, Vector2.zero, size, color, 15).GetComponent<SpriteRenderer>();
            else
            {
                Vector2 artSize = bodyArt.bounds.size;
                Vector2 artCenter = kind == EnemyKind.LanternMoth ? Vector2.zero : Vector2.up * ((artSize.y - size.y) * .5f);
                e.sprite = PrototypeScenery.SpriteObject("Body", root.transform, bodyArt, artCenter, artSize, e.bodyTint, 15)
                    .GetComponent<SpriteRenderer>();
            }
            e.hitbox=root.AddComponent<CapsuleCollider2D>();e.hitbox.size=size;
            e.body=root.AddComponent<Rigidbody2D>();e.body.freezeRotation=true;e.body.gravityScale=kind==EnemyKind.LanternMoth?0:2;
            e.body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            e.health=e.maxHealth=kind==EnemyKind.ForestGuardian?640:kind==EnemyKind.SporeShooter?75:kind==EnemyKind.LanternMoth?42:60;
            Vector2 weakPos=kind==EnemyKind.ForestGuardian?new Vector2(0,.7f):new Vector2(0,size.y*.28f);
            if (kind != EnemyKind.SporeShooter && kind != EnemyKind.BrambleRunner)
                PrototypeWorldArt.Place("WeakRune", root.transform, weakPos, 18, Vector2.one * (e.IsBoss ? .4f : .15f));
            // One animated child root, pivoting at the feet. Physics and hit tests stay on the unmoved root.
            e.weakRest=weakPos;e.foot=kind==EnemyKind.LanternMoth?0:size.y*.5f;
            e.visual=new GameObject("Visual").transform;e.visual.SetParent(root.transform,false);e.visual.localPosition=Vector3.down*e.foot;
            var parts=new List<Transform>();foreach(Transform child in root.transform)if(child!=e.visual)parts.Add(child);
            foreach(var t in parts)t.SetParent(e.visual,true);
            e.wings=parts.FindAll(t=>t.name=="Wing").ToArray();e.wingRest=e.wings.Length>0?e.wings[0].localScale:Vector3.one;
            if(kind==EnemyKind.LanternMoth){e.moth=root.AddComponent<LanternMothVisual>();e.moth.Attach(e.sprite);}
            if(kind==EnemyKind.SporeShooter)e.mushroom=PrototypeSporeVisual.Attach(e.visual);
            if(kind==EnemyKind.BrambleRunner){e.bramble=PrototypeBrambleVisual.Create(root.transform,size.y);if(e.bramble!=null)e.sprite.enabled=false;}
            if(e.IsBoss)GStatic().RegisterBoss(e);if(GStatic().Player!=null)Physics2D.IgnoreCollision(e.hitbox,GStatic().Player.GetComponent<Collider2D>());return e;
        }
        static PrototypeGame GStatic()=>PrototypeGame.Instance;
        void Update()
        {
            if(!IsAlive||G.Player==null)return;
            flash=Mathf.MoveTowards(flash,0,Time.deltaTime*8);
            if(bramble!=null)bramble.Tint(flash);
            else sprite.color=Color.Lerp(bodyTint,new Color(1,.70f,.57f),flash);
            if(G.Mode!=GameMode.Playing&&G.Mode!=GameMode.WeaponWheel)return;
            var p=G.Player;Vector2 delta=p.transform.position-transform.position;
            if (Kind == EnemyKind.BrambleRunner && Mathf.Abs(delta.x) > .05f) sprite.flipX = (PreparingAttack ? attackDirection.x : delta.x) < 0;
            if(mushroom!=null)mushroom.Face(PreparingAttack||RecoveringAttack?attackDirection.x:delta.x);
            float screenWidth=Camera.main.orthographicSize*2*Camera.main.aspect;
            if(!Activated&&Mathf.Abs(delta.x)<screenWidth*.5f+.5f)Activated=true;
            if(!Activated){bramble?.Idle(delta.x,Time.time);return;}
            if(IsBoss&&!G.BossArena)return;
            cooldown-=Time.deltaTime;
            if(RecoveringAttack)
            {
                attackRecovery=Mathf.Max(0,attackRecovery-Time.deltaTime);
                body.linearVelocity=new Vector2(0,body.linearVelocity.y);return;
            }
            if(brambleStrikeRemaining>0)
            {
                brambleStrikeRemaining=Mathf.Max(0,brambleStrikeRemaining-Time.deltaTime);
                if(brambleStrikeRemaining>0)
                {
                    bramble.Strike(1-brambleStrikeRemaining/BrambleStrikeDuration);
                    return;
                }
            }
            if(windup>=0)
            {
                windup-=Time.deltaTime;
                body.linearVelocity=new Vector2(0,body.linearVelocity.y);
                if(windup<=0)
                {
                    if(bramble!=null){brambleStrikeRemaining=BrambleStrikeDuration;bramble.Strike(0);}
                    Attack(attackDirection);windup=-1;attackRecovery=Kind==EnemyKind.SporeShooter?PrototypeSporeVisual.RecoveryDuration:0;cooldown=IsBoss?1.5f:Kind==EnemyKind.BrambleRunner?1.1f:1.8f;
                }
                else if(bramble!=null)bramble.Windup(attackDirection.x,1-windup/BrambleWindupDuration);
                else sprite.color=Color.Lerp(bodyTint,new Color(1,.5f,.24f),.6f+Mathf.Sin(Time.time*24)*.2f);
                return;
            }
            float distance=delta.magnitude;bool inRange=Kind==EnemyKind.BrambleRunner?distance<1.5f:distance<12;
            if(cooldown<=0&&inRange&&G.Follow.Visible(transform.position,.5f))
            {
                attackDirection=delta.normalized;
                windupTotal=windup=IsBoss?.85f:Kind==EnemyKind.BrambleRunner?BrambleWindupDuration:.5f;
                if(bramble!=null)
                {
                    body.linearVelocity=new Vector2(0,body.linearVelocity.y);
                    bramble.Windup(attackDirection.x,0);
                }
                G.Audio.Play("warn",.35f);
                if(Kind==EnemyKind.SporeShooter)PrototypeSporeMistVisual.Attach(transform,true);else if(Kind!=EnemyKind.BrambleRunner)G.ImportedEffects.Play("cast",transform.position,IsBoss?.22f:.12f,.45f);
                return;
            }
            bramble?.Idle(delta.x,Time.time);
            if(Kind==EnemyKind.LanternMoth)
            {
                Vector2 desired=(Vector2)p.transform.position+new Vector2(-Mathf.Sign(delta.x)*4,2.6f+Mathf.Sin(Time.time*1.7f)*.4f);
                body.linearVelocity=(desired-(Vector2)transform.position).normalized*2.2f;return;
            }
            float direction=Mathf.Sign(delta.x);float speed=Kind==EnemyKind.BrambleRunner?2.65f:Kind==EnemyKind.SporeShooter?1.1f:1.2f;
            if((Kind==EnemyKind.SporeShooter&&Mathf.Abs(delta.x)<7)||Mathf.Abs(delta.x)<1.2f)speed=0;
            bool floor=false;
            foreach(var h in Physics2D.RaycastAll((Vector2)transform.position+new Vector2(direction*(hitbox.size.x*.5f+.18f),-.1f),Vector2.down,hitbox.size.y*.5f+.55f))if(!h.collider.isTrigger&&h.collider.GetComponentInParent<PrototypeEnemy>()==null&&h.collider.GetComponent<PrototypePlayer>()==null){floor=true;break;}
            bool wall=false;
            // Probe only the torso, above the feet, so supporting ground does not count as a wall.
            int wallHits=Physics2D.BoxCast((Vector2)transform.position+Vector2.up*.08f,new Vector2(hitbox.size.x*.9f,hitbox.size.y*.65f),0,Vector2.right*direction,new ContactFilter2D{useTriggers=false},groundHits,.18f);
            for(int i=0;i<wallHits;i++)if(PrototypeStrugglePlacement.Solid(groundHits[i].collider)){wall=true;break;}
            body.linearVelocity=new Vector2(floor&&!wall?direction*speed:0,body.linearVelocity.y);
        }
        void Attack(Vector2 delta)
        {
            if(moth!=null)moth.Release();
            if(mushroom!=null)mushroom.Release(delta.x);
            AttackId=++nextAttackId;squash.Set(IsBoss?.1f:.22f);sway.Set(-Mathf.Sign(delta.x)*(IsBoss?4:12)); // Release: stretch and lunge at the target.
            if(Kind==EnemyKind.BrambleRunner)
            {if(Vector2.Distance(G.Player.transform.position,transform.position)<1.75f&&Vector2.Dot((G.Player.transform.position-transform.position).normalized,delta)>.2f)G.QueueDamage(G.Player,24,delta.normalized,this,"",AttackId);G.Effects.Burst((Vector2)transform.position+delta.normalized*.7f,new Color(.95f,.5f,.3f),5);return;}
            Vector2 direction=delta.normalized;
            if(IsBoss)
            {
                pattern=(pattern+1)%3;
                if(pattern==0){for(int i=-2;i<=2;i++)Fire(Quaternion.Euler(0,0,i*13)*direction,10,22);}
                else if(pattern==1){Fire(new Vector2(Mathf.Sign(delta.x),0),12,26);Fire(new Vector2(Mathf.Sign(delta.x),.3f),10,22);}
                else {Fire(direction,14,28);Fire(Quaternion.Euler(0,0,22)*direction,10,18);Fire(Quaternion.Euler(0,0,-22)*direction,10,18);}
                G.ImportedEffects.Play("boss",(Vector2)transform.position+Vector2.down*1.5f,.22f,1);G.Follow.Kick(.1f);
            }
            else {Fire(direction,Kind==EnemyKind.LanternMoth?7:8,Kind==EnemyKind.LanternMoth?15:20);if(Kind==EnemyKind.SporeShooter&&++pattern%3==0)PrototypeStageHazard.Create((Vector2)transform.position+Vector2.up*(PrototypeSporeMistVisual.Footprint.y*.5f-foot),StageHazardKind.Mist,this);}
        }
        void Fire(Vector2 d,float speed,float damage){PrototypeProjectile.Create(mushroom!=null?mushroom.Muzzle:(Vector2)transform.position,d,speed,damage,false,mushroom!=null?new Color(.95f,.8f,.3f):new Color(.94f,.48f,.57f),0,this,28);G.Audio.Play("enemy",.5f);}
        public bool IsWeakPoint(Vector2 hit)=>IsBoss?Vector2.Distance(hit,(Vector2)transform.position+weakRest)<.55f:hit.y>transform.position.y+hitbox.size.y*.18f;
        void LateUpdate()
        {
            if(moth!=null)
            {
                if(G.Player!=null && (G.Mode==GameMode.Playing || G.Mode==GameMode.WeaponWheel))
                    moth.Tick(body.linearVelocity, PreparingAttack ? attackDirection.x : G.Player.transform.position.x-transform.position.x, windup);
                return;
            }
            if(bramble!=null)return;
            if(mushroom!=null)
            {
                if(G.Mode!=GameMode.Playing&&G.Mode!=GameMode.WeaponWheel)return;
                visual.localPosition=Vector3.down*foot;visual.localRotation=Quaternion.identity;visual.localScale=Vector3.one;
                bool grounded=false;
                int hits=Physics2D.Raycast((Vector2)transform.position+Vector2.down*(foot-.05f),Vector2.down,new ContactFilter2D{useTriggers=false},groundHits,.15f);
                for(int i=0;i<hits;i++){var c=groundHits[i].collider;if(!c.isTrigger&&c.GetComponentInParent<PrototypeEnemy>()==null&&c.GetComponent<PrototypePlayer>()==null){grounded=true;break;}}
                mushroom.Tick(Time.deltaTime,body.linearVelocity,grounded,windup,windupTotal);return;
            }
            if(!IsAlive||visual==null)return;var mode=G.Mode;
            if(mode==GameMode.Paused||mode==GameMode.Settings)return;
            if(mode!=GameMode.Playing&&mode!=GameMode.WeaponWheel){visual.localPosition=Vector3.down*foot;visual.localRotation=Quaternion.identity;visual.localScale=Vector3.one;return;}
            // Presentation only: breathing, gait, wind-up anticipation and hit reactions.
            float dt=Time.deltaTime,t=Time.time+spawn.x*.37f,amp=IsBoss?.45f:1,vx=body.linearVelocity.x;
            bool flyer=Kind==EnemyKind.LanternMoth,walking=!flyer&&Mathf.Abs(vx)>.1f;
            gait+=dt*Mathf.Abs(vx)*(Kind==EnemyKind.BrambleRunner?4.2f:3);
            // Wind-up crouches and leans away from the target, so the existing warning reads from the silhouette too.
            float charge=windup>=0&&windupTotal>0?Mathf.SmoothStep(0,1,1-windup/windupTotal):0,side=Mathf.Sign(attackDirection.x);
            squash.Step(-.17f*charge*amp,5,.4f,dt);
            sway.Step((flyer?-vx*4:walking?-Mathf.Sign(vx)*5*amp:0)+side*9*charge*amp,4,.5f,dt);
            knock.Step(0,6,.5f,dt);
            float s=squash.value+Mathf.Sin(t*(IsBoss?1.6f:2.4f))*.035f*amp;
            float hop=walking?Mathf.Abs(Mathf.Sin(gait))*.07f*amp:0,tremble=Mathf.Sin(t*70)*.025f*charge*(IsBoss?2:1);
            visual.localScale=new Vector3(1-s*.6f,1+s,1);visual.localRotation=Quaternion.Euler(0,0,sway.value);
            visual.localPosition=new Vector3(knock.value+tremble,hop-foot,0);
            foreach(var w in wings)w.localScale=new Vector3(wingRest.x,wingRest.y*(.35f+.65f*Mathf.Abs(Mathf.Sin(t*16))),1);
        }
        internal bool IsWeakPoint(RaycastHit2D hit)
        {
            if(bramble!=null)return hit.collider==bramble.WeakCollider;
            return IsWeakPoint(hit.point);
        }
        public void TakeDamage(float amount,Vector2 d)=>TakeHit(amount,d,transform.position,false);
        public void TakeHit(float amount,Vector2 d,Vector2 position,bool critical)
        {
            if(!IsAlive)return;Activated=true;health-=amount;flash=1;squash.Set(IsBoss?-.06f:-.18f);knock.Set(Mathf.Clamp(d.x,-1,1)*(IsBoss?.05f:.14f));G.ImportedEffects.Play(critical?"critical":"hit",position,critical?.3f:.22f,.35f,critical?new Color(1,.82f,.4f):baseColor);G.HitMarker=.13f;G.Audio.Play(critical?"critical":"hit",.55f);if(critical)G.Critical(position);
            if(moth!=null)moth.Hurt();
            if(mushroom!=null)mushroom.Hit();
            if(health>0)return;
            IsAlive=false;PrototypeProjectile.CancelOwner(this);PrototypeStageHazard.CancelOwner(this);body.linearVelocity=Vector2.zero;body.simulated=false;hitbox.enabled=false;G.Kills++;if(mushroom==null)G.Effects.Corpse(transform.position,baseColor,IsBoss?2:1);G.Audio.Play("kill");
            if(IsBoss)G.BossDefeated();else PrototypePickup.CreateAmmo(PrototypePickup.SafeDropPosition(transform.position),Kind==EnemyKind.SporeShooter?1:0,Kind==EnemyKind.SporeShooter?8:18);
            if(mushroom!=null)mushroom.Die();else Destroy(gameObject);
        }
    }
    public sealed class PrototypePickup : PrototypeInteraction
    {
        public new static readonly List<PrototypePickup> All=new List<PrototypePickup>();
        public int WeaponIndex=-1;public bool Weapon,Healing;public int Amount,Model=1;Vector2 origin;GameObject presentation;Color itemColor;
        public override int Priority=>Weapon?2:Healing?4:3;
        protected override Vector2 FocusSize => Weapon ? new Vector2(1.28f, .65f) :
            Healing ? new Vector2(.76f, .9f) : new Vector2(.95f, .76f);
        public override string DisplayName=>Healing?"회복약 +"+Amount:Weapon?PrototypeCatalog.Names[WeaponIndex]+" Mk."+Model:PrototypeCatalog.Names[WeaponIndex]+" 탄약 +"+Amount;
        public override bool Useful(PrototypePlayer p)=>Healing?p.Health<100:Weapon&&!PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(WeaponIndex,Model))||p.Ammunition[WeaponIndex]<p.Definitions[WeaponIndex].maxAmmo;
        public override void Use(PrototypePlayer p)=>Collect(p);
        public static PrototypePickup CreateWeapon(Vector2 p,int i,Color c,int model=1){bool collected=PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(i,model));var item=Create(p,i,PrototypeCatalog.Magazines[i],!collected,false,c);item.Model=model;return item;}        public static PrototypePickup CreateAmmo(Vector2 p,int i,int n)=>Create(p,i,n,false,false,i==0?new Color(.94f,.79f,.39f):new Color(.89f,.47f,.3f));
        public static PrototypePickup CreateSupply(Vector2 p,bool healing)=>healing?Create(p,-1,25,false,true,new Color(.91f,.37f,.38f)):CreateAmmo(p,0,36);
        static PrototypePickup Create(Vector2 p,int i,int n,bool weapon,bool heal,Color c)
        {
            var root=new GameObject(heal?"Healing Potion":weapon?"Weapon Pickup":"Ammunition");root.transform.position=p;
            var item=root.AddComponent<PrototypePickup>();item.WeaponIndex=i;item.Amount=n;item.Weapon=weapon;item.Healing=heal;item.origin=p;All.Add(item);
            item.itemColor=c;item.RefreshPresentation();
            return item;
        }
        void RefreshPresentation()
        {
            if(presentation!=null){presentation.SetActive(false);Destroy(presentation);}
            presentation=new GameObject("Pickup appearance");presentation.transform.SetParent(transform,false);var t=presentation.transform;
            PrototypeWorldArt.Place("PickupGlint", t, new Vector2(Weapon ? .35f : .26f, Weapon ? .16f : .23f),
                13, Vector2.one * .14f);
            bool imported=PrototypeImportedArt.Pickup(t,Healing,Weapon,WeaponIndex);
            if(!imported)PrototypeArt.Block("Item",t,Vector2.zero,Weapon?new Vector2(.9f,.21f):new Vector2(.4f,.4f),itemColor,12);
            if(Healing&&!imported){PrototypeArt.Block("Cross",t,Vector2.zero,new Vector2(.08f,.26f),Color.white,13);PrototypeArt.Block("Cross",t,Vector2.zero,new Vector2(.26f,.08f),Color.white,13);}
        }
        void Update(){transform.position=origin+Vector2.up*(Mathf.Sin(Time.time*2.5f+origin.x)*.1f);}
        void OnDestroy(){All.Remove(this);}
        public static Vector2 SafeDropPosition(Vector2 p)
        {
            foreach(float offset in new[]{0f,.65f,-.65f,1.3f,-1.3f,2f,-2f})
            {
                Vector2 candidate=p+new Vector2(offset,1);RaycastHit2D? floor=null;foreach(var h in Physics2D.RaycastAll(candidate,Vector2.down,30))if(PrototypeCombat.IsWall(h.collider)){floor=h;break;}
                if(!floor.HasValue)continue;candidate=new Vector2(candidate.x,floor.Value.point.y+.65f);bool safe=true;
                foreach(var c in Physics2D.OverlapCircleAll(candidate,.5f))if(c.GetComponent<PrototypeHazard>()!=null||c.GetComponent<PrototypeStageHazard>()!=null)safe=false;
                foreach(var item in All)if(item!=null&&Vector2.Distance(candidate,item.origin)<.55f)safe=false;
                if(safe)return candidate;
            }
            return p;
        }        public void Collect(PrototypePlayer p)
        {
            if(!gameObject.activeInHierarchy)return;
            bool registered=false;
            if(Weapon&&PrototypeSave.Data.models[WeaponIndex]>=Model)
            {
                // Record the model once, then let ordinary supply collection retain every unused round.
                registered=p.UnlockWeapon(WeaponIndex,Model,0);Weapon=false;gameObject.name="Ammunition";RefreshPresentation();
            }
            int accepted=Healing?Mathf.Min(Amount,Mathf.CeilToInt(100-p.Health)):0;bool success=Healing?p.Heal(accepted):Weapon?p.UnlockWeapon(WeaponIndex,Model):(accepted=p.AcceptAmmo(WeaponIndex,Amount))>0;
            success|=registered;
            if(!success){PrototypeGame.Instance.ShowMessage("가득 참",1);return;}
            if(!Healing)PrototypeGame.Instance.ImportedEffects.Play("reward",transform.position,Weapon?.32f:.18f,.8f);PrototypeGame.Instance.Learn("pickup");PrototypeGame.Instance.Audio.Play("pickup");if(!Weapon){Amount-=accepted;if(Amount>0)return;}gameObject.SetActive(false);Destroy(gameObject);
        }
    }
    public sealed class PrototypeCheckpoint : PrototypeInteraction
    {
        string id;
        int ordinal;
        SpriteRenderer lamp;
        public override int Priority=>1;
        public override string DisplayName => !PrototypeSave.Data.checkpoint.valid || ordinal > PrototypeSave.Data.checkpoint.ordinal ? "등불 · 저장 및 체력 회복" : "등불 · 체력 회복";
        protected override Vector2 FocusCenter => new Vector2(.12f, .62f);
        protected override Vector2 FocusSize => new Vector2(.75f, 1.1f);
        public override void Use(PrototypePlayer p)
        {
            if (lamp != null) lamp.sprite = PrototypeWorldArt.Load("LanternLit") ?? lamp.sprite;
            p.ActivateCheckpoint(new Vector2(transform.position.x,.78f),id,ordinal);
        }
        public static PrototypeCheckpoint Create(Vector2 p,int order=1)
        {
            var root=new GameObject("Checkpoint Lantern");root.transform.position=p;var cp=root.AddComponent<PrototypeCheckpoint>();cp.ordinal=order;cp.id="checkpoint.prototype."+order;
            var col=root.AddComponent<BoxCollider2D>();col.isTrigger=true;col.size=new Vector2(1.4f,3);
            bool active = PrototypeSave.Data.checkpoint.valid && PrototypeSave.Data.checkpoint.id == cp.id;
            var lantern = PrototypeWorldArt.Place(active ? "LanternLit" : "Lantern", root.transform, Vector2.zero, 8);
            if (lantern != null) cp.lamp = lantern.GetComponent<SpriteRenderer>();
            return cp;
        }

    }
    public sealed class PrototypeHazard : MonoBehaviour
    {
        public static PrototypeHazard CreateSpikes(Vector2 p,Vector2 size,float ignored)
        {
            var root=PrototypeArt.Block("Thorn Trap",null,p,size,new Color(.56f,.24f,.25f),8);var c=root.AddComponent<BoxCollider2D>();c.isTrigger=true;var h=root.AddComponent<PrototypeHazard>();
            var art = PrototypeWorldArt.Place("Thorns", null, p + Vector2.up * .06f, 9, new Vector2(size.x, .42f));
            if (art != null)
            {
                art.transform.SetParent(root.transform, true);
                root.GetComponent<SpriteRenderer>().enabled = false;
            }
            foreach (float x in new[] { -size.x * .5f - .65f, size.x * .5f + .65f })
                PrototypeWorldArt.Place("WarningStake", null, p + new Vector2(x, .36f), 7);
            return h;
        }
        void OnTriggerEnter2D(Collider2D other){if(other.GetComponent<PrototypePlayer>()!=null)PrototypeGame.Instance.BeginDefeat("gallery.trap.thorns");}
    }
    public sealed class PrototypeCameraFollow:MonoBehaviour
    {
        public const float GameplaySize=3;
        Transform target;Vector3 velocity,basePosition;Vector2 look;float shake;
        public void SetPreviewPosition(Vector3 position){basePosition=position;transform.position=position;velocity=Vector3.zero;look=Vector2.zero;shake=0;}
        public void SetTarget(Transform t){target=t;look=Vector2.zero;var g=PrototypeGame.Instance;float size=GetComponent<Camera>().orthographicSize;float half=size*16f/9;float x=g.AreaBounds.width<half*2?g.AreaBounds.center.x:Mathf.Clamp(t.position.x,g.AreaBounds.xMin+half,g.AreaBounds.xMax-half);basePosition=new Vector3(x,Mathf.Max(size*.5f,t.position.y+size*.12f),-10);transform.position=basePosition;velocity=Vector3.zero;}
        public Vector3 UnshakenScreenToWorld(Vector2 p){var c=GetComponent<Camera>();return c.ScreenToWorldPoint(p)+(basePosition-transform.position);}
        public bool Visible(Vector3 p,float margin=0){var c=GetComponent<Camera>();return Mathf.Abs(p.x-basePosition.x)<c.orthographicSize*c.aspect-margin&&Mathf.Abs(p.y-basePosition.y)<c.orthographicSize-margin;}
        public void Kick(float amount){shake=Mathf.Min(.3f,shake+amount*PrototypeSave.Settings.shake);}
        void LateUpdate()
        {
            var c=GetComponent<Camera>();float aspect=Screen.width/(float)Screen.height;const float targetAspect=16f/9;
            c.rect=aspect>targetAspect?new Rect((1-targetAspect/aspect)*.5f,0,targetAspect/aspect,1):new Rect(0,(1-aspect/targetAspect)*.5f,1,aspect/targetAspect);c.aspect=targetAspect;
            if(target==null)return;var g=PrototypeGame.Instance;
            float size=c.orthographicSize;
            if(g.Mode==GameMode.Playing&&Mouse.current!=null){Vector2 n=(Mouse.current.position.ReadValue()-c.pixelRect.position)/c.pixelRect.size-Vector2.one*.5f;look=Vector2.Lerp(look,new Vector2(Mathf.Clamp(n.x,-.5f,.5f)*size*1.42f,Mathf.Clamp(n.y,-.5f,.5f)*size*.22f),1-Mathf.Exp(-Time.deltaTime/.18f));}
            float half=size*targetAspect;float min=g.BossArena?138+half:g.AreaBounds.xMin+half,max=g.BossArena?162-half:g.AreaBounds.xMax-half;
            if(g.RoomLocked){min=42+half;max=65-half;}if(min>max)min=max=(min+max)*.5f;
            float minY=size*.5f;
            var desired=new Vector3(Mathf.Clamp(target.position.x+look.x,min,max),Mathf.Clamp(target.position.y+size*.12f+look.y,minY,Mathf.Max(minY,g.AreaBounds.yMax-size)),-10);
            basePosition=Vector3.SmoothDamp(basePosition,desired,ref velocity,.18f,100,Time.deltaTime);
            if(g.Mode!=GameMode.Paused&&g.Mode!=GameMode.Settings)shake=Mathf.MoveTowards(shake,0,Time.deltaTime*.65f);
            transform.position=basePosition+new Vector3(Mathf.Sin(Time.time*83),Mathf.Cos(Time.time*71),0)*shake;
        }
    }
}
