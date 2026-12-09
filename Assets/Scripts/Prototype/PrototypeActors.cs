using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed class PrototypeProjectile : MonoBehaviour
    {
        int attackId;public string TrapId="gallery.trap.arrow"; Vector2 velocity; float damage, remaining;bool friendly;int pierces;PrototypeEnemy owner;
        public static void CancelOwner(PrototypeEnemy e){foreach(var p in FindObjectsByType<PrototypeProjectile>(FindObjectsSortMode.None))if(p.owner==e){p.enabled=false;Destroy(p.gameObject);}} readonly HashSet<int> hitIds=new HashSet<int>();
        public static PrototypeProjectile Create(Vector2 p,Vector2 d,float speed,float damage,bool friendly,Color color,int pierce=0,PrototypeEnemy owner=null,float range=24)
        {
            var root=PrototypeArt.Block("Projectile",null,p,friendly?new Vector2(.38f,.055f):new Vector2(.23f,.23f),color,30);
            root.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            var b=root.AddComponent<PrototypeProjectile>();b.velocity=d.normalized*speed;b.damage=damage;b.friendly=friendly;b.pierces=pierce;b.owner=owner;b.attackId=owner!=null?owner.AttackId:0;b.remaining=range;if(!friendly)PrototypeImportedEffects.Attach("projectile",root.transform,Vector3.zero,.13f,new Color(.65f,.54f,.87f),Quaternion.Euler(0,90,0));return b;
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
                    if(player!=null){PrototypeGame.Instance.QueueDamage(player,damage,velocity.normalized,owner,owner==null?TrapId:"",attackId);PrototypeGame.Instance.ImportedEffects.Play("impact",hit.point,.2f,.6f);Destroy(gameObject);return;}
                }
                if(c.isTrigger||c.GetComponent<PrototypeBulletPass>()!=null)continue;
                PrototypeGame.Instance.Effects.Burst(hit.point,new Color(.85f,.76f,.5f),3);Destroy(gameObject);return;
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
        float brambleStrikeRemaining;
        internal CircleCollider2D BrambleWeakPoint => bramble?.WeakCollider;
        Rigidbody2D body;CapsuleCollider2D hitbox;SpriteRenderer sprite,weak;float health,maxHealth,cooldown=.8f,windup=-1,flash;int pattern;Color baseColor;Vector2 spawn,attackDirection;
        PrototypeGame G=>PrototypeGame.Instance;
        public static PrototypeEnemy Create(EnemyKind kind,Vector2 p,int room=0)
        {
            Color color=kind==EnemyKind.BrambleRunner?new Color(.64f,.3f,.24f):kind==EnemyKind.SporeShooter?new Color(.46f,.34f,.61f):kind==EnemyKind.LanternMoth?new Color(.86f,.62f,.27f):new Color(.25f,.49f,.37f);
            Vector2 size=kind==EnemyKind.ForestGuardian?new Vector2(2.5f,3.3f):kind==EnemyKind.LanternMoth?new Vector2(1.1f,.65f):new Vector2(.95f,1.2f);
            var root=new GameObject(kind.ToString());root.transform.position=p;
            var e=root.AddComponent<PrototypeEnemy>();e.Kind=kind;e.Room=room;e.spawn=p;e.baseColor=color;
            e.hitbox=root.AddComponent<CapsuleCollider2D>();e.hitbox.size=size;
            e.body=root.AddComponent<Rigidbody2D>();e.body.freezeRotation=true;e.body.gravityScale=kind==EnemyKind.LanternMoth?0:2;
            e.body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            e.health=e.maxHealth=kind==EnemyKind.ForestGuardian?640:kind==EnemyKind.SporeShooter?75:kind==EnemyKind.LanternMoth?42:60;
            if(kind==EnemyKind.BrambleRunner)e.bramble=PrototypeBrambleVisual.Create(root.transform,size.y);
            if(e.bramble==null)
            {
                e.sprite=PrototypeArt.Dot("Body",root.transform,Vector2.zero,size,color,15).GetComponent<SpriteRenderer>();
                Vector2 weakPos=kind==EnemyKind.ForestGuardian?new Vector2(0,.7f):new Vector2(0,size.y*.28f);
                e.weak=PrototypeArt.Dot("Visible Weak Point",root.transform,weakPos,Vector2.one*(e.IsBoss?.55f:.22f),new Color(1,.8f,.42f),18).GetComponent<SpriteRenderer>();
                if(kind==EnemyKind.LanternMoth)foreach(float x in new[]{-.6f,.6f})PrototypeArt.Dot("Wing",root.transform,new Vector2(x,.12f),new Vector2(.65f,.55f),new Color(.74f,.62f,.43f),14);
                else foreach(float x in new[]{-.3f,.3f})PrototypeArt.Block("Horn",root.transform,new Vector2(x*(e.IsBoss?2.5f:1),size.y*.5f),new Vector2(.2f,e.IsBoss?.8f:.35f),new Color(.79f,.74f,.55f),14).transform.localRotation=Quaternion.Euler(0,0,x*80);
            }
            if(e.IsBoss)GStatic().RegisterBoss(e);if(GStatic().Player!=null)Physics2D.IgnoreCollision(e.hitbox,GStatic().Player.GetComponent<Collider2D>());return e;
        }
        static PrototypeGame GStatic()=>PrototypeGame.Instance;
        void Update()
        {
            if(!IsAlive||G.Player==null)return;
            flash=Mathf.MoveTowards(flash,0,Time.deltaTime*8);
            if(bramble!=null)bramble.Tint(flash);
            else sprite.color=Color.Lerp(baseColor,Color.white,flash);
            if(G.Mode!=GameMode.Playing&&G.Mode!=GameMode.WeaponWheel)return;
            var p=G.Player;Vector2 delta=p.transform.position-transform.position;
            float screenWidth=Camera.main.orthographicSize*2*Camera.main.aspect;
            if(!Activated&&Mathf.Abs(delta.x)<screenWidth*.5f+.5f)Activated=true;
            if(!Activated){bramble?.Idle(delta.x,Time.time);return;}
            if(IsBoss&&!G.BossArena)return;
            cooldown-=Time.deltaTime;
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
                    Attack(attackDirection);windup=-1;cooldown=IsBoss?1.5f:Kind==EnemyKind.BrambleRunner?1.1f:1.8f;
                }
                else if(bramble!=null)bramble.Windup(attackDirection.x,1-windup/BrambleWindupDuration);
                else sprite.color=Color.Lerp(baseColor,new Color(1,.5f,.24f),.6f+Mathf.Sin(Time.time*24)*.2f);
                return;
            }
            float distance=delta.magnitude;bool inRange=Kind==EnemyKind.BrambleRunner?distance<1.5f:distance<12;
            if(cooldown<=0&&inRange&&G.Follow.Visible(transform.position,.5f))
            {
                attackDirection=delta.normalized;
                windup=IsBoss?.85f:Kind==EnemyKind.BrambleRunner?BrambleWindupDuration:.5f;
                if(bramble!=null)
                {
                    body.linearVelocity=new Vector2(0,body.linearVelocity.y);
                    bramble.Windup(attackDirection.x,0);
                }
                G.Audio.Play("warn",.35f);
                if(Kind!=EnemyKind.BrambleRunner)G.ImportedEffects.Play("cast",transform.position,IsBoss?.22f:.12f,.45f);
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
            body.linearVelocity=new Vector2(floor?direction*speed:0,body.linearVelocity.y);
        }
        void Attack(Vector2 delta)
        {
            AttackId=++nextAttackId;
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
            else {Fire(direction,Kind==EnemyKind.LanternMoth?7:8,Kind==EnemyKind.LanternMoth?15:20);if(Kind==EnemyKind.SporeShooter&&++pattern%3==0)PrototypeStageHazard.Create((Vector2)transform.position+direction*2,StageHazardKind.Mist,this);}
        }
        void Fire(Vector2 d,float speed,float damage){PrototypeProjectile.Create(transform.position,d,speed,damage,false,new Color(.94f,.48f,.57f),0,this,28);G.Audio.Play("enemy",.5f);}
        internal bool IsWeakPoint(RaycastHit2D hit)
        {
            if(bramble!=null)return hit.collider==bramble.WeakCollider;
            return IsBoss?Vector2.Distance(hit.point,weak.transform.position)<.55f:hit.point.y>transform.position.y+hitbox.size.y*.18f;
        }
        public void TakeDamage(float amount,Vector2 d)=>TakeHit(amount,d,transform.position,false);
        public void TakeHit(float amount,Vector2 d,Vector2 position,bool critical)
        {
            if(!IsAlive)return;Activated=true;health-=amount;flash=1;G.ImportedEffects.Play(critical?"critical":"hit",position,critical?.3f:.22f,.35f,critical?new Color(1,.82f,.4f):baseColor);G.HitMarker=.13f;G.Audio.Play(critical?"critical":"hit",.55f);if(critical)G.Critical(position);
            if(health>0)return;
            IsAlive=false;PrototypeProjectile.CancelOwner(this);PrototypeStageHazard.CancelOwner(this);body.linearVelocity=Vector2.zero;body.simulated=false;hitbox.enabled=false;G.Kills++;G.Effects.Corpse(transform.position,baseColor,IsBoss?2:1);G.Audio.Play("kill");
            if(IsBoss)G.BossDefeated();else PrototypePickup.CreateAmmo(PrototypePickup.SafeDropPosition(transform.position),Kind==EnemyKind.SporeShooter?1:0,Kind==EnemyKind.SporeShooter?8:18);
            Destroy(gameObject);
        }
    }
    public sealed class PrototypePickup : PrototypeInteraction
    {
        public new static readonly List<PrototypePickup> All=new List<PrototypePickup>();
        public int WeaponIndex=-1;public bool Weapon,Healing;public int Amount,Model=1;Vector2 origin;GameObject presentation;Color itemColor;
        public override int Priority=>Weapon?2:Healing?4:3;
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
            PrototypeArt.Dot("Glow",t,Vector2.zero,Vector2.one*(Weapon?1.2f:.7f),new Color(itemColor.r,itemColor.g,itemColor.b,.13f),10);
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
        bool activated;string id;int ordinal;SpriteRenderer glow; public override int Priority=>1;
        public override string DisplayName => !PrototypeSave.Data.checkpoint.valid || ordinal > PrototypeSave.Data.checkpoint.ordinal
            ? "등불 · 저장 및 체력 회복" : "등불 · 체력 회복";
        public override void Use(PrototypePlayer p){activated=true;glow.color=new Color(.4f,1,.8f,.4f);p.ActivateCheckpoint(new Vector2(transform.position.x,.78f),id,ordinal);}
        public static PrototypeCheckpoint Create(Vector2 p,int order=1)
        {
            var root=new GameObject("Checkpoint Lantern");root.transform.position=p;var cp=root.AddComponent<PrototypeCheckpoint>();cp.ordinal=order;cp.id="checkpoint.prototype."+order;
            var col=root.AddComponent<BoxCollider2D>();col.isTrigger=true;col.size=new Vector2(1.4f,3);
            PrototypeArt.Block("Post",root.transform,Vector2.zero,new Vector2(.13f,2.5f),new Color(.4f,.29f,.2f),5);
            cp.glow=PrototypeScenery.Halo(root.transform,Vector2.up*.9f,Vector2.one*2.4f,new Color(.96f,.65f,.3f,.28f),6).GetComponent<SpriteRenderer>();
            PrototypeArt.Block("Lantern roof",root.transform,new Vector2(0,1.17f),new Vector2(.5f,.08f),new Color(.25f,.25f,.2f),8);
            PrototypeArt.Block("Lantern base",root.transform,new Vector2(0,.65f),new Vector2(.44f,.08f),new Color(.25f,.25f,.2f),8);
            foreach(float side in new[]{-.17f,.17f})PrototypeArt.Block("Lantern frame",root.transform,new Vector2(side,.9f),new Vector2(.045f,.5f),new Color(.35f,.3f,.2f),8);
            PrototypeArt.Block("Lantern",root.transform,Vector2.up*.9f,new Vector2(.35f,.43f),new Color(.97f,.75f,.38f),7);
            PrototypeImportedEffects.Attach("fire",root.transform,new Vector3(0,.73f,0),.1f,null,null,8);
            cp.activated=PrototypeSave.Data.checkpoint.valid&&PrototypeSave.Data.checkpoint.id==cp.id;if(cp.activated)cp.glow.color=new Color(.4f,1,.8f,.4f);return cp;
        }

    }
    public sealed class PrototypeHazard : MonoBehaviour
    {
        public static PrototypeHazard CreateSpikes(Vector2 p,Vector2 size,float ignored)
        {
            var root=PrototypeArt.Block("Thorn Trap",null,p,size,new Color(.56f,.24f,.25f),8);var c=root.AddComponent<BoxCollider2D>();c.isTrigger=true;var h=root.AddComponent<PrototypeHazard>();
            var model=PrototypeImportedArt.Model("spikes",null,p,size,new Color(.88f,.6f,.4f),9);
            if(model!=null)
            {
                var bounds=model.GetComponent<MeshFilter>().sharedMesh.bounds;
                model.transform.localScale=new Vector3(size.x/bounds.size.x,.5f/bounds.size.y,.45f/Mathf.Max(.001f,bounds.size.z));
                model.transform.position=p+Vector2.up*.11f;model.transform.SetParent(root.transform,true);root.GetComponent<SpriteRenderer>().enabled=false;
            }
            else for(float x=-size.x*.5f;x<size.x*.5f;x+=.4f)PrototypeArt.Block("Visible Thorn",null,p+new Vector2(x,.14f),new Vector2(.28f,.28f),new Color(.95f,.69f,.42f),9).transform.rotation=Quaternion.Euler(0,0,45);
            foreach(float x in new[]{-size.x*.5f-.65f,size.x*.5f+.65f}){PrototypeArt.Block("Danger Stake",null,p+new Vector2(x,.3f),new Vector2(.09f,.9f),new Color(.62f,.42f,.26f),6);PrototypeArt.Block("Warning",null,p+new Vector2(x,.7f),new Vector2(.45f,.35f),new Color(.95f,.49f,.27f),7);}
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
