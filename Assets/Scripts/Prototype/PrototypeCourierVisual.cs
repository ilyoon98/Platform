using UnityEngine;

namespace ForestGunPrototype
{
    // Presentation only: animation never changes collision, movement, damage or reload timing.
    public sealed class PrototypeCourierVisual : MonoBehaviour
    {
        PrototypePlayer player;Rigidbody2D body;Transform visual,gunPivot;
        PrototypeCourierArt art;MeshFilter figure,torso,tail,upperArm,forearm,weapon;
        PrototypeCourierRigVisual rig;
        public PrototypeCourierRigVisual Rig=>rig;
        string actionId="idle";float elapsed,shotTime,landingTime,hitTime,shotAge=99;int shotWeapon=-1;bool wasGrounded;
        // Secondary motion layered on the delivered frames. The shot muzzle is always resolved from the neutral pose.
        PrototypeSpring squash,lean,pinch,hurt,lunge,kick,dip;float stride,peakFall,lastHealth,hurtSide,flinch;int lastFacing=1,kickWeapon,pendingShot=-1;bool leaning;
        static readonly float[] KickDistance={.045f,.12f,.022f,.15f},KickRaise={6,16,2.8f,11},KickFrequency={7,4.2f,11,3.5f};
        MeshRenderer[] tinted;MaterialPropertyBlock tintBlock;Color tint=Color.white;
        public PrototypeCourierPose Motion{get;private set;}
        public float Stride=>stride;
        public string ActionId=>actionId;public int FrameIndex{get;private set;}
        public bool Ready=>art!=null&&figure!=null;public bool ArmedTorsoVisible=>(rig!=null&&rig.Visible)||(torso!=null&&torso.gameObject.activeSelf);
        public bool WeaponVisible=>(rig!=null&&rig.HoldsWeapon)||(weapon!=null&&weapon.gameObject.activeSelf);
        public int Facing=>visual.localScale.x<0?-1:1;
        public static PrototypeCourierVisual Attach(PrototypePlayer p,Transform root,Transform pivot)
        {
            if(PrototypeCourierArt.Current==null)return null;
            var v=p.gameObject.AddComponent<PrototypeCourierVisual>();v.player=p;v.body=p.GetComponent<Rigidbody2D>();v.visual=root;v.gunPivot=pivot;v.art=PrototypeCourierArt.Current;
            foreach(Transform child in root)child.gameObject.SetActive(false);
            v.figure=v.Mesh("V06 action",root,22);v.torso=v.Part("torso",root,23);v.tail=v.Part("tail",root,20);
            v.upperArm=v.Part("upper-arm",p.transform,25);v.forearm=v.Part("forearm",p.transform,27);
            v.weapon=v.Mesh("V06 held weapon",pivot,26);v.wasGrounded=p.Grounded;v.lastHealth=p.Health;
            v.tinted=System.Array.ConvertAll(new[]{v.figure,v.torso,v.upperArm,v.forearm,v.weapon},m=>m.GetComponent<MeshRenderer>());
            if(PrototypeCourierRigVisual.Requested){v.rig=p.gameObject.AddComponent<PrototypeCourierRigVisual>();if(!v.rig.Initialize()){Destroy(v.rig);v.rig=null;}}
            v.UpdatePose(0);return v;
        }
        MeshFilter Mesh(string name,Transform parent,int order)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);var mf=go.AddComponent<MeshFilter>();
            var mr=go.AddComponent<MeshRenderer>();mr.sortingOrder=order;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;return mf;
        }
        MeshFilter Part(string id,Transform parent,int order)
        {var result=Mesh("Courier "+id,parent,order);var part=art.FindPart(id);result.sharedMesh=part.mesh;result.GetComponent<MeshRenderer>().sharedMaterial=part.material;return result;}
        public void Shot(int slot){shotWeapon=slot;shotAge=0;shotTime=slot==1?.34f:slot==3?.42f:slot==PrototypeCatalog.Melee?.38f:.10f;pendingShot=slot;}
        public bool TryGetShotMuzzle(out Vector2 muzzle)
        {
            // Shooting runs in Update, before presentation LateUpdate. Resolve this frame's pose now.
            // Neutral: recoil, lean and squash never move the gameplay shot origin.
            UpdatePose(0,true);muzzle=default;
            if(rig==null||!rig.Visible||player.Melee)return false;
            muzzle=rig.Muzzle;return true;
        }
        void LateUpdate()
        {
            var mode=PrototypeGame.Instance.Mode;
            if(mode==GameMode.Paused||mode==GameMode.Settings)return;
            float dt=mode==GameMode.Exit||mode==GameMode.Defeat||mode==GameMode.Struggle?Time.unscaledDeltaTime:Time.deltaTime;
            UpdatePose(dt);
        }
        static bool StrideAction(string id)=>id=="walk"||id=="run"||id=="crouch-walk";
        void UpdatePose(float dt,bool neutral=false)
        {
            if(!Ready)return;
            var mode=PrototypeGame.Instance.Mode;float speed=Mathf.Abs(body.linearVelocity.x),vy=body.linearVelocity.y;
            shotAge=Mathf.Min(99,shotAge+dt);hitTime=Mathf.Max(0,hitTime-dt);
            bool live=mode==GameMode.Playing||mode==GameMode.WeaponWheel;
            bool landed=!wasGrounded&&player.Grounded,tookOff=wasGrounded&&!player.Grounded&&vy>5;
            if(landed)landingTime=.12f;wasGrounded=player.Grounded;
            landingTime=Mathf.Max(0,landingTime-dt);shotTime=Mathf.Max(0,shotTime-dt);
            if(!player.Grounded)peakFall=Mathf.Max(peakFall,-vy);
            if(landed)
            {
                // Squash and dust scale with the fall speed so short hops stay quiet.
                float impact=Mathf.InverseLerp(3,16,peakFall);
                if(live&&peakFall>3)squash.Set(-Mathf.Lerp(.05f,.2f,impact));
                if(live&&peakFall>6)PrototypeGame.Instance.ImportedEffects.Play("dust",(Vector2)player.transform.position+Vector2.down*.65f,.18f+.12f*impact,.5f);
                peakFall=0;
            }
            if(tookOff&&live)squash.Set(.13f);
            if(player.Health<lastHealth-.01f&&live){hurt.Set(1);hurtSide=PrototypeGame.Instance.DamageDirection<0?-1:1;flinch=.22f;hitTime=.333f;}
            lastHealth=player.Health;
            bool walking=speed>.2f,exit=mode==GameMode.Exit;
            bool stationary=player.Grounded&&!walking&&!player.Crouched&&!player.Sliding;
            bool bakedCombat=stationary&&Mathf.Abs(player.AimDirection.y)<.32f;
            string next=exit?"walk":player.Sliding?"slide":!player.Grounded?"jump":player.Crouched?(walking?"crouch-walk":"crouch"):landingTime>0?"jump":walking?(player.Running?"run":"walk"):"idle";
            if((rig==null||!rig.IsSD)&&bakedCombat&&player.Reloading&&(player.ActiveWeapon==0||player.ActiveWeapon==1))next=player.ActiveWeapon==0?"pistol-reload":"shell-load";
            else if(stationary&&shotTime>0&&shotWeapon==player.ActiveWeapon)
            {if(player.Melee)next="melee";else if(rig==null&&bakedCombat&&shotWeapon==1)next="pump";else if(rig==null&&bakedCombat&&shotWeapon==3)next="bolt";}
            if(rig!=null&&rig.IsSD)
            {
                if(mode==GameMode.Defeat)next="death";
                else if(mode==GameMode.Struggle||mode==GameMode.Landing)next="struggle";
                else if(hitTime>0)next="hit";
                else if(player.Melee&&shotWeapon==PrototypeCatalog.Melee&&shotTime>0)next="melee";
            }
            // Walk and run share one stride phase so switching gait never restarts the foot cycle.
            if(next!=actionId){if(!((next=="walk"||next=="run")&&(actionId=="walk"||actionId=="run")))stride=0;actionId=next;elapsed=0;}else elapsed+=dt;
            var action=art.Find(actionId)??art.Find("idle");int count=action.frames.Length;
            int index=action.loop?(int)(elapsed*action.fps)%count:Mathf.Min(count-1,(int)(elapsed*action.fps));
            float rigLoop=rig!=null&&(!player.Melee||rig.IsSD)?rig.CycleDuration(actionId):0,rigElapsed=elapsed;
            if(StrideAction(actionId))
            {
                // Playback follows ground speed, which keeps the feet planted while accelerating or pushing into walls.
                float nominal=actionId=="run"?7:actionId=="crouch-walk"?2.2f:4.5f;
                stride+=dt*Mathf.Clamp((exit?2:speed)/nominal,0,1.2f)/(rigLoop>0?rigLoop:count/action.fps);
                float phase=Mathf.Repeat(stride,1);index=Mathf.Min(count-1,(int)(phase*count));if(rigLoop>0)rigElapsed=phase*rigLoop;
            }
            if(actionId=="jump")index=player.Grounded?5:body.linearVelocity.y>3?2:body.linearVelocity.y< -3?4:3;
            if(actionId=="crouch")index=Mathf.Min(3,1+(int)(elapsed*15));
            if(actionId=="slide")index=Mathf.Min(3,1+(int)(elapsed*10));
            if(actionId=="pistol-reload"||actionId=="shell-load")index=Mathf.Min(count-1,(int)(player.ReloadProgress*count));
            if(actionId=="melee")index=Mathf.Clamp((int)((.38f-shotTime)/.38f*count),0,count-1);
            if(actionId=="pump")index=Mathf.Clamp((int)((.34f-shotTime)/.34f*count),0,count-1);
            if(actionId=="bolt")index=Mathf.Clamp((int)((.42f-shotTime)/.42f*count),0,count-1);
            FrameIndex=index;
            int facing=exit?1:player.AimDirection.x<0?-1:1;
            if(facing!=lastFacing){if(live)pinch.Set(-.13f);lastFacing=facing;}
            bool bakedWeapon=actionId=="pistol-reload"||actionId=="shell-load"||actionId=="pump"||actionId=="bolt"||actionId=="melee";
            if(!neutral)Animate(dt,live,bakedWeapon);
            var motion=default(PrototypeCourierPose);
            if(!neutral&&live)
            {
                bool swing=actionId=="melee"; // The delivered melee frames already swing; lunge only when moving or airborne.
                motion.stretch=new Vector2(-squash.value*.55f+pinch.value,squash.value);
                motion.lean=lean.value-hurt.value*11*hurtSide-(swing?0:lunge.value*7*facing);
                motion.shift=swing?0:lunge.value*.07f*facing;
                motion.recoil=kick.value*KickDistance[kickWeapon];motion.raise=kick.value*KickRaise[kickWeapon]-dip.value*28;
            }
            Motion=motion;
            if(rig!=null&&rig.IsSD&&mode==GameMode.Struggle)motion.lean=Mathf.Sin(Time.unscaledTime*11)*4;
            // Struggle shakes the visual root from its own script. Only write rotation while this layer owns it.
            visual.localScale=motion.Scale(facing);visual.localPosition=new Vector3(motion.shift,-.70f,0);
            if(live){visual.localRotation=motion.Rotation;leaning=true;}else if(leaning){visual.localRotation=Quaternion.identity;leaning=false;}
            Tint(Color.Lerp(Color.white,new Color(1,.45f,.4f),flinch/.22f));
            if(rig!=null)
            {
                rig.SetCombat(shotAge,shotWeapon,player.Reloading,player.ReloadProgress);
                int renderSlot=rig.IsSD&&(actionId=="death"||actionId=="struggle")?4:player.ActiveWeapon;
                bool renderVisible=visual.gameObject.activeSelf||rig.IsSD&&(actionId=="hit"||actionId=="death");
                if((!player.Melee||rig.IsSD)&&rig.Show(actionId,renderSlot,player.AimDirection,renderVisible,rigElapsed,player.Grounded,vy,motion))
                {figure.gameObject.SetActive(false);torso.gameObject.SetActive(false);tail.gameObject.SetActive(false);upperArm.gameObject.SetActive(false);forearm.gameObject.SetActive(false);weapon.gameObject.SetActive(false);return;}
                rig.Hide();
            }
            figure.gameObject.SetActive(true);
            bool assembled=!player.Melee&&(actionId=="idle"||actionId=="walk"||actionId=="run");
            var frame=action.frames[index];figure.sharedMesh=assembled?frame.legs:frame.mesh;figure.GetComponent<MeshRenderer>().sharedMaterial=action.material;
            torso.gameObject.SetActive(assembled);tail.gameObject.SetActive(false); // Lower-body frames already include the tail.
            tail.transform.localPosition=new Vector3(-.19f,.78f,0);tail.transform.localRotation=Quaternion.Euler(0,0,-15+Mathf.Sin(elapsed*6)*8);
            bool showWeapon=!player.Melee&&!bakedWeapon&&visual.gameObject.activeSelf;
            weapon.gameObject.SetActive(showWeapon);
            if(showWeapon)
            {
                string id=player.ActiveWeapon==0?"field-pistol":player.ActiveWeapon==1?"field-shotgun":player.ActiveWeapon==2?"field-smg":"field-sniper";
                var part=art.FindPart(id);weapon.sharedMesh=part.mesh;weapon.GetComponent<MeshRenderer>().sharedMaterial=part.material;
                // The mesh pivot is the grip, so raise turns the barrel around the hand.
                weapon.transform.localPosition=new Vector3(.25f-motion.recoil,0,0);weapon.transform.localRotation=Quaternion.Euler(0,0,motion.raise);
            }
            bool arms=assembled&&showWeapon;upperArm.gameObject.SetActive(arms);forearm.gameObject.SetActive(arms);
            if(arms)
            {
                Vector2 shoulder=visual.TransformPoint(new Vector3(-.12f,1.18f,0)); // Follows the torso through lean and squash.
                Vector2 hand=gunPivot.TransformPoint(new Vector3(.26f-motion.recoil,-.035f,0));
                Vector2 delta=hand-shoulder;float distance=delta.magnitude;Vector2 direction=distance>.001f?delta/distance:Vector2.right*facing;
                const float a=.275f,b=.29f;float d=Mathf.Clamp(distance,.04f,a+b-.005f);
                float along=(a*a-b*b+d*d)/(2*d);float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                Vector2 elbow=shoulder+direction*along+new Vector2(direction.y,-direction.x)*height*facing;
                Bone(upperArm,shoulder,elbow,.28f,facing);Bone(forearm,elbow,hand,.29f,facing);
            }
        }
        void Animate(float dt,bool live,bool bakedWeapon)
        {
            if(!live){squash.Set(0);lean.Set(0);pinch.Set(0);hurt.Set(0);lunge.Set(0);kick.Set(0);dip.Set(0);flinch=0;pendingShot=-1;return;}
            if(pendingShot>=0)
            {
                // Recoil starts after this frame's shot has left the neutral muzzle.
                if(pendingShot==PrototypeCatalog.Melee)lunge.Set(1);else if(pendingShot<KickDistance.Length){kickWeapon=pendingShot;kick.Set(1);dip.Set(0);}
                pendingShot=-1;
            }
            float vx=body.linearVelocity.x,vy=body.linearVelocity.y;bool low=player.Sliding||player.Crouched;
            squash.Step(player.Grounded?0:Mathf.Min(.07f,Mathf.Abs(vy)/16*.07f),5,.42f,dt);
            // Underdamped lean gives a small counter-sway when the courier stops.
            lean.Step(low?0:-Mathf.Clamp(vx/7,-1.2f,1.2f)*(player.Grounded?4:2.5f),3.2f,.5f,dt);
            pinch.Step(0,9,.6f,dt);hurt.Step(0,3.5f,.5f,dt);lunge.Step(0,5,.7f,dt);
            kick.Step(0,KickFrequency[kickWeapon],.55f,dt);
            dip.Step(player.Reloading&&!bakedWeapon&&(rig==null||!rig.IsSD)?1:0,6,.8f,dt); // SD owns its continuous reload arc in the rig.
            flinch=Mathf.Max(0,flinch-dt);
        }
        void Tint(Color color)
        {
            if(rig!=null)rig.Tint(color);
            if(color==tint)return;tint=color;if(tintBlock==null)tintBlock=new MaterialPropertyBlock();
            foreach(var r in tinted){r.GetPropertyBlock(tintBlock);tintBlock.SetColor("_Tint",color);r.SetPropertyBlock(tintBlock);}
        }
        static void Bone(MeshFilter part,Vector2 start,Vector2 end,float length,int facing)
        {
            part.transform.position=start;part.transform.rotation=Quaternion.FromToRotation(Vector3.down,(Vector3)(end-start));
            part.transform.localScale=new Vector3(facing,(end-start).magnitude/length,1);
        }
    }
}
