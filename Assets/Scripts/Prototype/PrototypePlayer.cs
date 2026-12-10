using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    [Serializable] public sealed class WeaponDefinition
    {
        public string id,name,shortName;
        public Color color;
        public float damage, shotInterval, projectileSpeed, spreadDegrees, reloadTime, range;
        public int pellets, magazineSize, startingAmmo, maxAmmo, pierce;
    }

    public sealed class PrototypePlayer : MonoBehaviour, IDamageable
    {
        public const float MaxHealth = 100;
        readonly List<WeaponDefinition> definitions = new List<WeaponDefinition>();
        readonly bool[] unlocked = new bool[PrototypeCatalog.Count];
        readonly int[] ammo = new int[PrototypeCatalog.Count], magazines = new int[PrototypeCatalog.Count];
        Rigidbody2D body;
        CapsuleCollider2D bodyCollider;
        Transform visual, gunPivot;
        PrototypeCourierVisual courierVisual;
        SpriteRenderer gun;GameObject shotgunVisual,gripVisual;
        float health=100, lastDamage=-100, invincible, grace, jumpBuffer, slide, slideDir, reload, spread=1;
        bool grounded, crouched, running, runToggle, reloading;
        Vector2 wheelCursor, aim=Vector2.right;
        int active, hover=-1;
        readonly float[] nextFire=new float[PrototypeCatalog.Count]; bool shotBlocked; public bool Melee=>active==PrototypeCatalog.Melee; public bool CanSelect(int i)=>i>=0&&i<definitions.Count&&unlocked[i]&&(i==PrototypeCatalog.Melee||magazines[i]+ammo[i]>0);

        PrototypeGame G => PrototypeGame.Instance;
        public bool IsAlive => health>0;
        public float Health => health;
        public float HealthNormalized => health/100;
        public int ActiveWeapon => active;
        public string ActiveWeaponName => definitions[active].name;
        public int ActiveAmmo => magazines[active];
        public int ActiveReserve => ammo[active];
        public bool WeaponWheelOpen => G.Mode==GameMode.WeaponWheel;
        public int WheelHoverIndex => hover;
        public Vector2 WheelCursor => wheelCursor;
        public IReadOnlyList<WeaponDefinition> Definitions => definitions;
        public bool[] UnlockedWeapons => unlocked;
        public int[] Ammunition => ammo;
        public int[] Magazines => magazines;
        public bool Reloading => reloading;
        public float ReloadProgress => reloading?1-reload/definitions[active].reloadTime:0;
        public float Spread => definitions[active].spreadDegrees*spread;
        public bool Grounded => grounded;
        public bool Running => running;
        public bool Crouched => crouched;
        public bool Sliding => slide>0;
        public Vector2 AimDirection => aim;
        public string MotionState => !grounded?"공중":Sliding?"슬라이딩":crouched?"앉기":Mathf.Abs(body.linearVelocity.x)<.15f?"서기":running?"달리기":"걷기";

        public static PrototypePlayer Create(Vector2 position)
        {
            var root=new GameObject("Player - Forest Courier");root.transform.position=position;
            var p=root.AddComponent<PrototypePlayer>();p.Build();return p;
        }
        void Build()
        {
            body=gameObject.AddComponent<Rigidbody2D>();body.gravityScale=4.66f;body.freezeRotation=true;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            bodyCollider=gameObject.AddComponent<CapsuleCollider2D>();bodyCollider.size=new Vector2(.65f,1.45f);bodyCollider.offset=new Vector2(0,.025f);
            bodyCollider.sharedMaterial=new PhysicsMaterial2D("Courier frictionless"){friction=0,bounciness=0};
            visual=new GameObject("Courier Visual").transform;visual.SetParent(transform,false);
            foreach(float x in new[]{-.18f,.18f}) PrototypeArt.Block("Boot",visual,new Vector2(x,-.57f),new Vector2(.23f,.26f),new Color(.15f,.18f,.2f),22);
            PrototypeArt.Block("Coat",visual,new Vector2(0,-.12f),new Vector2(.58f,.72f),new Color(.17f,.39f,.38f),21);
            PrototypeArt.Block("Satchel",visual,new Vector2(-.29f,-.05f),new Vector2(.23f,.4f),new Color(.49f,.27f,.17f),23);
            PrototypeArt.Block("Scarf",visual,new Vector2(-.2f,.28f),new Vector2(.75f,.14f),new Color(.87f,.39f,.24f),23);
            PrototypeArt.Dot("Head",visual,new Vector2(0,.53f),new Vector2(.64f,.55f),new Color(.94f,.73f,.43f),22);
            foreach(float x in new[]{-.21f,.21f}) PrototypeArt.Block("Ear",visual,new Vector2(x,.83f),new Vector2(.24f,.24f),new Color(.9f,.65f,.35f),21).transform.localRotation=Quaternion.Euler(0,0,45);
            PrototypeArt.Dot("Muzzle",visual,new Vector2(.21f,.43f),new Vector2(.25f,.2f),new Color(1,.9f,.68f),23);
            PrototypeArt.Block("Eye",visual,new Vector2(.18f,.6f),new Vector2(.07f,.1f),new Color(.08f,.14f,.15f),24);
            PrototypeArt.Block("Tail",visual,new Vector2(-.42f,-.25f),new Vector2(.14f,.59f),new Color(.9f,.65f,.35f),19).transform.localRotation=Quaternion.Euler(0,0,-40);
            gunPivot=new GameObject("Gun Pivot").transform;gunPivot.SetParent(transform,false);gunPivot.localPosition=new Vector3(0,.18f,0);
            gun=PrototypeArt.Block("Weapon",gunPivot,new Vector2(.4f,0),new Vector2(.7f,.17f),Color.white,26).GetComponent<SpriteRenderer>();
            gripVisual=PrototypeArt.Block("Grip",gunPivot,new Vector2(.25f,-.12f),new Vector2(.13f,.25f),new Color(.27f,.23f,.19f),25);
            shotgunVisual=PrototypeImportedArt.Model("shotgun",gunPivot,new Vector2(.42f,-.04f),new Vector2(1.08f,.4f),Color.white,26);
            definitions.AddRange(PrototypeCatalog.CreateDefinitions());
            Restore(PrototypeSave.Data.checkpoint.valid?PrototypeSave.Data.checkpoint:PrototypeSave.Data.stageStart,true);
            courierVisual=PrototypeCourierVisual.Attach(this,visual,gunPivot);UpdateWeaponVisual();
        }
        public CheckpointData Snapshot(string id="live",int ordinal=0)
        {
            return new CheckpointData{valid=true,id=id,ordinal=ordinal,stageId=PrototypeSave.Data.activeStageId,areaId=G.AreaId,x=transform.position.x,y=transform.position.y,health=Mathf.Max(1,health),facing=aim.x<0?-1:1,activeWeapon=active,models=(int[])PrototypeSave.Data.models.Clone(),revisions=(int[])PrototypeSave.Data.revisions.Clone(),magazines=(int[])magazines.Clone(),reserves=(int[])ammo.Clone()};
        }
        public void Restore(CheckpointData c,bool mergePermanent)
        {
            var d=PrototypeSave.Data;
            for(int i=0;i<definitions.Count;i++)
            {
                unlocked[i]=i==PrototypeCatalog.Melee||d.models[i]>0;
                definitions[i].magazineSize=PrototypeCatalog.Capacity(i,d.models[i]);
                bool exact=c!=null&&c.valid&&(!mergePermanent||c.revisions[i]>=d.revisions[i]);
                magazines[i]=exact?c.magazines[i]:d.safeMagazine[i];ammo[i]=exact?c.reserves[i]:d.safeReserve[i];
            }
            active=c!=null&&c.valid&&unlocked[c.activeWeapon]?c.activeWeapon:PrototypeCatalog.Melee;
            health=c!=null&&c.valid?c.health:100;
            if(c!=null&&c.valid){transform.position=new Vector2(c.x,c.y);aim=Vector2.right*c.facing;}
            UpdateWeaponVisual();
            foreach(var e in FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None))Physics2D.IgnoreCollision(bodyCollider,e.GetComponent<Collider2D>());
        }
        void Update()
        {
            if(G.Mode!=GameMode.Playing&&G.Mode!=GameMode.WeaponWheel)return;
            invincible-=Time.deltaTime;TickReload();
            if(health<30&&Time.time-lastDamage>=3)health=Mathf.Min(30,health+10*Time.deltaTime);
            if(WeaponWheelOpen){UpdateWheel();return;}
            if(PrototypeInput.Down(GameAction.Wheel)){OpenWheel();return;}
            if(Mouse.current!=null){Vector2 d=G.Follow.UnshakenScreenToWorld(Mouse.current.position.ReadValue())-gunPivot.position;if(d.sqrMagnitude>.01f)aim=d.normalized;}
            gunPivot.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);gunPivot.localScale=new Vector3(1,aim.x<0?-1:1,1);
            visual.localScale=new Vector3(aim.x<0?-1:1,crouched?.65f:1,1);visual.localPosition=new Vector3(0,crouched?-.25f:grounded?Mathf.Sin(Time.time*Mathf.Abs(body.linearVelocity.x)*3)*.025f:0,0);
            if(PrototypeInput.Down(GameAction.Jump))jumpBuffer=.13f;
            if(PrototypeInput.Down(GameAction.Run))runToggle=!runToggle;
            running=PrototypeSave.Settings.toggleRun?runToggle:PrototypeInput.Held(GameAction.Run);
            if(PrototypeInput.Down(GameAction.Crouch)&&grounded&&running&&Mathf.Abs(body.linearVelocity.x)>4.6f){slide=.45f;slideDir=Mathf.Sign(body.linearVelocity.x);G.Learn("slide");}
            bool reloadDown=PrototypeInput.Down(GameAction.Reload);
            if(reloadDown)StartReload();
            var mouse=Mouse.current;if(mouse==null||!mouse.leftButton.isPressed)shotBlocked=false;
            if(mouse!=null&&!shotBlocked&&!reloadDown)
            {
                if(mouse.leftButton.wasPressedThisFrame&&reloading&&magazines[active]>0)reloading=false;
                if(mouse.leftButton.isPressed&&!reloading)TryShoot();
            }
            if(PrototypeInput.Down(GameAction.Interact))G.Interact();
            if(transform.position.y< -7)G.BeginDefeat("gallery.trap.fall");
            float target=!grounded?1.65f:Sliding?1.3f:crouched?.75f:Mathf.Abs(body.linearVelocity.x)<.15f?1:running?1.45f:1.15f;
            spread=Mathf.MoveTowards(spread,target,Time.deltaTime*10);
            visual.gameObject.SetActive(invincible<=0||Mathf.FloorToInt(Time.time*18)%2==0);
        }
        void FixedUpdate()
        {
            if(G.Mode!=GameMode.Playing&&G.Mode!=GameMode.WeaponWheel)return;
            grounded=false;foreach(var h in Physics2D.BoxCastAll((Vector2)transform.position+Vector2.down*.67f,new Vector2(.48f,.04f),0,Vector2.down,.1f))if(Terrain(h.collider)){grounded=true;break;}
            grace=grounded&&body.linearVelocity.y<=.2f?.12f:grace-Time.fixedDeltaTime;jumpBuffer-=Time.fixedDeltaTime;
            if(WeaponWheelOpen){body.linearVelocity=new Vector2(0,body.linearVelocity.y);jumpBuffer=0;return;}
            float input=(PrototypeInput.Held(GameAction.Right)?1:0)-(PrototypeInput.Held(GameAction.Left)?1:0);
            if(input!=0){G.Learn("move");if(running)G.Learn("run");}
            SetCrouch(grounded&&(PrototypeInput.Held(GameAction.Crouch)||Sliding));if(crouched)G.Learn("crouch");
            float target=input*(crouched?2.2f:running?7:4.5f);
            if(Sliding){target=slideDir*Mathf.Lerp(2.2f,8,slide/.45f);slide-=Time.fixedDeltaTime;G.Effects.Dust(transform.position+Vector3.down*.65f);}
            body.linearVelocity=new Vector2(Mathf.MoveTowards(body.linearVelocity.x,target,(grounded?35:30)*Time.fixedDeltaTime),body.linearVelocity.y);
            if(jumpBuffer>0&&grace>0){SetCrouch(false);if(!crouched){body.linearVelocity=new Vector2(body.linearVelocity.x,16);jumpBuffer=0;grace=0;grounded=false;slide=0;G.Learn("jump");G.Audio.Play("jump");G.ImportedEffects.Play("dust",(Vector2)transform.position+Vector2.down*.65f,.25f,.6f);}}
            // Small ceiling-corner correction only into collision-free space.
            if(body.linearVelocity.y>0&&!grounded)
            {
                var above=Physics2D.OverlapBoxAll((Vector2)transform.position+Vector2.up*.79f,new Vector2(.56f,.08f),0);bool blocked=false;foreach(var c in above)if(Terrain(c))blocked=true;
                if(blocked)foreach(float side in new[]{-.12f,.12f}){bool free=true;foreach(var c in Physics2D.OverlapBoxAll((Vector2)transform.position+new Vector2(side,.04f),new Vector2(.63f,1.48f),0))if(Terrain(c))free=false;if(free){body.position+=Vector2.right*side;break;}}
            }
        }
        bool Terrain(Collider2D c)=>c!=null&&c!=bodyCollider&&!c.isTrigger&&c.GetComponentInParent<PrototypeEnemy>()==null;
        void SetCrouch(bool value)
        {
            if(!value&&crouched)foreach(var c in Physics2D.OverlapBoxAll((Vector2)transform.position+Vector2.up*.42f,new Vector2(.6f,.58f),0))if(Terrain(c)){value=true;break;}
            crouched=value;bodyCollider.size=new Vector2(.65f,value?.85f:1.45f);bodyCollider.offset=new Vector2(0,value?-.275f:.025f);gunPivot.localPosition=new Vector3(0,value?-.23f:.18f,0);
        }
        public void OpenWheel(){hover=-1;jumpBuffer=0;G.SetMode(GameMode.WeaponWheel);SampleWheel();G.Learn("wheel");}
        void SampleWheel()
        {
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            wheelCursor=Mouse.current==null?Vector2.zero:(Mouse.current.position.ReadValue()-new Vector2(Screen.width,Screen.height)*.5f)/s;
            if(wheelCursor.magnitude<65){hover=-1;return;}
            float angle=Mathf.Repeat(90-Mathf.Atan2(wheelCursor.y,wheelCursor.x)*Mathf.Rad2Deg,360);
            hover=Mathf.RoundToInt(angle/(360f/definitions.Count))%definitions.Count;
        }
        void UpdateWheel(){SampleWheel();if(!PrototypeInput.Held(GameAction.Wheel))CloseWheel(true);}
        public void CloseWheel(bool apply){if(apply&&CanSelect(hover))Equip(hover);hover=-1;G.SetMode(GameMode.Playing);}
        public void Equip(int i){if(!CanSelect(i))return;if(i!=active)reloading=false;active=i;UpdateWeaponVisual();if(!Melee&&magazines[i]==0&&ammo[i]>0)StartReload();}
        public void StartReload(){var w=definitions[active];if(Melee||reloading||magazines[active]>=w.magazineSize||ammo[active]<=0)return;reloading=true;reload=w.reloadTime;G.Audio.Play("reload");G.Learn("reload");}
        void TickReload(){if(!reloading)return;reload-=Time.deltaTime;if(reload>0)return;var w=definitions[active];int n=Mathf.Min(ammo[active],active==1?1:w.magazineSize-magazines[active]);magazines[active]+=n;ammo[active]-=n;reloading=active==1&&ammo[active]>0&&magazines[active]<w.magazineSize;reload=w.reloadTime;G.Audio.Play("load");}
        public void TryShoot()
        {
            if(G.Mode!=GameMode.Playing||Time.time<nextFire[active]||reloading)return;
            if(!Melee&&magazines[active]<=0){if(ammo[active]>0){StartReload();return;}Equip(PrototypeCatalog.Fallback(active,unlocked,magazines,ammo));return;}
            var w=definitions[active];nextFire[active]=Time.time+w.shotInterval;float damage=w.damage*(1+.12f*Mathf.Max(0,PrototypeSave.Data.models[active]-1));
            if(courierVisual!=null)courierVisual.Shot(active);
            bool hit=false;
            if(Melee)
            {
                var seen=new HashSet<PrototypeEnemy>();foreach(var c in Physics2D.OverlapCircleAll(gunPivot.position,w.range))
                {if(c.isTrigger)continue;var e=c.GetComponentInParent<PrototypeEnemy>();if(e==null||!e.IsAlive||!seen.Add(e))continue;Vector2 d=c.bounds.center-gunPivot.position;if(Vector2.Angle(aim,d)>65||PrototypeCombat.Blocked(gunPivot.position,c.bounds.center))continue;e.TakeHit(damage,d.normalized,c.ClosestPoint(gunPivot.position),false);hit=true;}
                G.Effects.Burst((Vector2)gunPivot.position+aim*.9f,w.color,5);
            }
            else
            {
                Vector2 muzzle=(Vector2)gunPivot.position+aim*.72f;
                Vector2 attachedMuzzle=default;
                bool rigMuzzle=courierVisual!=null&&courierVisual.TryGetShotMuzzle(out attachedMuzzle);
                if(rigMuzzle)muzzle=attachedMuzzle;
                Transform muzzleAnchor=rigMuzzle?courierVisual.Rig.MuzzleAnchor:null;
                magazines[active]--;for(int i=0;i<w.pellets;i++){Vector2 d=Quaternion.Euler(0,0,UnityEngine.Random.Range(-Spread,Spread))*aim;hit|=PrototypeCombat.Hitscan(gunPivot.position,muzzle,d,w.range,damage,w.pierce,w.color,muzzleAnchor);}
                if(courierVisual==null||courierVisual.Rig==null||!courierVisual.Rig.IsSD)G.Effects.Muzzle(rigMuzzle?muzzle:(Vector2)gunPivot.position+aim*.85f,aim,w.color);
            }
            G.Audio.Play(Melee?"hit":"shot"+active);G.Follow.Kick(active==1?.12f:active==3?.15f:active==2?.012f:.025f);if(!Melee)G.Learn("shoot");
            if(hit&&(active==1||active==3))G.HitStop(active==3?.055f:.035f);
            if(!Melee&&magazines[active]==0){if(ammo[active]>0)StartReload();else Equip(PrototypeCatalog.Fallback(active,unlocked,magazines,ammo));}
        }
        public void TakeDamage(float n,Vector2 d)=>ReceiveAttack(n,d,null);
        public void ReceiveAttack(float n,Vector2 d,PrototypeEnemy owner){G.QueueDamage(this,n,d,owner);}
        readonly HashSet<int> receivedAttacks=new HashSet<int>(); public void ApplyDamage(float amount,Vector2 direction,PrototypeEnemy attacker,string trap="",int attackId=0)
        {
            if(!IsAlive||invincible>0||(G.Mode!=GameMode.Playing&&G.Mode!=GameMode.WeaponWheel)||G.BossDead)return;
            if(attackId!=0&&!receivedAttacks.Add(attackId))return;if(receivedAttacks.Count>512)receivedAttacks.Clear();health=Mathf.Max(0,health-amount);lastDamage=Time.time;invincible=.7f;slide=0;body.linearVelocity=new Vector2(direction.x*4,Mathf.Max(body.linearVelocity.y,3));G.DamageFlash=.6f;G.DamageDirection=direction.x;G.Audio.Play("hurt");G.ImportedEffects.Play("hit",transform.position,.28f,.3f,new Color(.97f,.57f,.37f));G.Follow.Kick(.18f);
            if(health<=0){reloading=false;if(attacker!=null)G.BeginStruggle(attacker);else G.BeginDefeat(string.IsNullOrEmpty(trap)?"gallery.trap.mist":trap);}
        }
        public void Escape(Vector2 d)
        {
            health=5;invincible=2;lastDamage=Time.time;slide=0;visual.gameObject.SetActive(true);BlockHeldShot();
            float side=d.x<0?-1:1;Vector2 destination=(Vector2)transform.position+Vector2.right*side*.8f;bool safe=true;
            foreach(var c in Physics2D.OverlapBoxAll(destination+bodyCollider.offset,new Vector2(.62f,crouched?.8f:1.39f),0))if(Terrain(c)||c.GetComponent<PrototypeHazard>()!=null||c.GetComponent<PrototypeStageHazard>()!=null)safe=false; foreach(var h in Physics2D.BoxCastAll((Vector2)transform.position+bodyCollider.offset,new Vector2(.6f,crouched?.78f:1.37f),0,Vector2.right*side,.8f))if(Terrain(h.collider))safe=false; bool supported=false;foreach(var h in Physics2D.RaycastAll(destination,Vector2.down,1))if(Terrain(h.collider))supported=true;if(!supported)safe=false;
            if(safe)body.position=destination;body.linearVelocity=Vector2.zero;G.ImportedEffects.Play("escape",(Vector2)transform.position+Vector2.down*.65f,.45f,.8f);
        }
        public bool Heal(float n){if(health>=100)return false;health=Mathf.Min(100,health+n);G.ImportedEffects.Play("heal",transform.position,.3f,1.1f,new Color(.43f,.92f,.68f));return true;}
        public int AcceptAmmo(int i,int amount){if(i<0||i>=PrototypeCatalog.Count||i==PrototypeCatalog.Melee)return 0;int n=Mathf.Min(amount,Mathf.Max(0,definitions[i].maxAmmo-ammo[i]));ammo[i]+=n;return n;}
        public bool AddAmmo(int i,int amount)=>AcceptAmmo(i,amount)>0;
        public bool UnlockWeapon(int i,int model=1,int supplyAmount=-1)
        {
            var d=PrototypeSave.Data;string id=PrototypeCatalog.ModelId(i,model);bool collected=!d.acquiredModels.Contains(id);if(collected){d.acquiredModels.Add(id);G.NewWeapons.Add(definitions[i].shortName+" Mk."+model);}
            if(d.models[i]>=model){bool supplied=AddAmmo(i,supplyAmount<0?definitions[i].magazineSize:supplyAmount);if(collected)PrototypeSave.Save();return collected||supplied;}
            unlocked[i]=true;d.models[i]=model;definitions[i].magazineSize=PrototypeCatalog.Capacity(i,model);magazines[i]=definitions[i].magazineSize;
            d.revisions[i]++;d.safeMagazine[i]=magazines[i];d.safeReserve[i]=ammo[i];PrototypeSave.Save();Equip(i);G.ShowMessage(definitions[i].name+" Mk."+model+" 획득",3);G.Audio.Play("pickup");return true;
        }
        public void ActivateCheckpoint(Vector2 pos,string id,int ordinal=1)
        {
            health=100;var d=PrototypeSave.Data;
            if(!d.checkpoint.valid||ordinal>d.checkpoint.ordinal){var c=Snapshot(id,ordinal);c.x=pos.x;c.y=pos.y;d.checkpoint=c;PrototypeSave.Save();G.ShowMessage("체크포인트 · 체력 회복 / 현재 탄약 저장",2.4f);}
            else G.ShowMessage("등불 재방문 · 체력만 회복",2.4f);
            G.Audio.Play("checkpoint");G.ImportedEffects.Play("checkpoint",pos+Vector2.up*.6f,.4f,1.2f);
        }
        void UpdateWeaponVisual(){if(courierVisual!=null){gun.enabled=false;gripVisual.SetActive(false);if(shotgunVisual!=null)shotgunVisual.SetActive(false);return;}bool modeled=active==1&&shotgunVisual!=null;if(shotgunVisual!=null)shotgunVisual.SetActive(modeled);gun.enabled=!modeled;gripVisual.SetActive(!modeled&&!Melee);gun.color=definitions[active].color;gun.transform.localScale=new Vector3(Melee?.55f:active==3?1.2f:active==1?.95f:.7f,Melee?.09f:.17f,1);}
        public void BlockHeldShot(){shotBlocked=true;}
        public void ClearBufferedInput(){jumpBuffer=0;runToggle=false;} public void FreezeMotion(){body.linearVelocity=Vector2.zero;jumpBuffer=0;slide=0;reloading=false;visual.gameObject.SetActive(true);}
        public void SetStrugglePosition(Vector2 position){body.position=position;transform.position=position;Physics2D.SyncTransforms();}
        public void PrepareStrugglePose(){SetCrouch(false);grounded=true;FreezeMotion();visual.localScale=new Vector3(aim.x<0?-1:1,crouched?.65f:1,1);visual.localPosition=new Vector3(0,crouched?-.25f:0,0);}
        public void WalkExit(float dt){transform.position+=Vector3.right*2*dt;}
        public void DebugSetHealth(float value){health=value;invincible=0;}
        public void DebugAim(Vector2 value){aim=value.normalized;}
    }
}
