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
        string actionId="idle";float elapsed,shotTime,landingTime;int shotWeapon=-1;bool wasGrounded;
        public string ActionId=>actionId;public int FrameIndex{get;private set;}
        public bool Ready=>art!=null&&figure!=null;public bool ArmedTorsoVisible=>(rig!=null&&rig.Visible)||(torso!=null&&torso.gameObject.activeSelf);
        public bool WeaponVisible=>(rig!=null&&rig.Visible)||(weapon!=null&&weapon.gameObject.activeSelf);
        public int Facing=>visual.localScale.x<0?-1:1;
        public static PrototypeCourierVisual Attach(PrototypePlayer p,Transform root,Transform pivot)
        {
            if(PrototypeCourierArt.Current==null)return null;
            var v=p.gameObject.AddComponent<PrototypeCourierVisual>();v.player=p;v.body=p.GetComponent<Rigidbody2D>();v.visual=root;v.gunPivot=pivot;v.art=PrototypeCourierArt.Current;
            foreach(Transform child in root)child.gameObject.SetActive(false);
            v.figure=v.Mesh("V06 action",root,22);v.torso=v.Part("torso",root,23);v.tail=v.Part("tail",root,20);
            v.upperArm=v.Part("upper-arm",p.transform,25);v.forearm=v.Part("forearm",p.transform,27);
            v.weapon=v.Mesh("V06 held weapon",pivot,26);v.wasGrounded=p.Grounded;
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
        public void Shot(int slot){shotWeapon=slot;shotTime=slot==1?.34f:slot==3?.42f:slot==PrototypeCatalog.Melee?.38f:.10f;}
        public bool TryGetShotMuzzle(out Vector2 muzzle)
        {
            // Shooting runs in Update, before presentation LateUpdate. Resolve this frame's pose now.
            UpdatePose(0);muzzle=default;
            if(rig==null||!rig.Visible)return false;
            muzzle=rig.Muzzle;return true;
        }
        void LateUpdate()
        {
            var mode=PrototypeGame.Instance.Mode;
            if(mode==GameMode.Paused||mode==GameMode.Settings)return;
            float dt=mode==GameMode.Exit?Time.unscaledDeltaTime:Time.deltaTime;
            UpdatePose(dt);
        }
        void UpdatePose(float dt)
        {
            if(!Ready)return;
            var mode=PrototypeGame.Instance.Mode;float speed=Mathf.Abs(body.linearVelocity.x);
            if(!wasGrounded&&player.Grounded)landingTime=.12f;wasGrounded=player.Grounded;
            landingTime=Mathf.Max(0,landingTime-dt);shotTime=Mathf.Max(0,shotTime-dt);
            bool walking=speed>.2f,exit=mode==GameMode.Exit;
            bool stationary=player.Grounded&&!walking&&!player.Crouched&&!player.Sliding;
            bool bakedCombat=stationary&&Mathf.Abs(player.AimDirection.y)<.32f;
            string next=exit?"walk":player.Sliding?"slide":!player.Grounded?"jump":player.Crouched?(walking?"crouch-walk":"crouch"):landingTime>0?"jump":walking?(player.Running?"run":"walk"):"idle";
            if(bakedCombat&&player.Reloading&&(player.ActiveWeapon==0||player.ActiveWeapon==1))next=player.ActiveWeapon==0?"pistol-reload":"shell-load";
            else if(stationary&&shotTime>0&&shotWeapon==player.ActiveWeapon)
            {if(player.Melee)next="melee";else if(rig==null&&bakedCombat&&shotWeapon==1)next="pump";else if(rig==null&&bakedCombat&&shotWeapon==3)next="bolt";}
            if(next!=actionId){actionId=next;elapsed=0;}else elapsed+=dt;
            var action=art.Find(actionId);int count=action.frames.Length;
            int index=action.loop?(int)(elapsed*action.fps)%count:Mathf.Min(count-1,(int)(elapsed*action.fps));
            if(actionId=="jump")index=player.Grounded?5:body.linearVelocity.y>3?2:body.linearVelocity.y< -3?4:3;
            if(actionId=="crouch")index=Mathf.Min(3,1+(int)(elapsed*15));
            if(actionId=="slide")index=Mathf.Min(3,1+(int)(elapsed*10));
            if(actionId=="pistol-reload"||actionId=="shell-load")index=Mathf.Min(count-1,(int)(player.ReloadProgress*count));
            if(actionId=="melee")index=Mathf.Clamp((int)((.38f-shotTime)/.38f*count),0,count-1);
            if(actionId=="pump")index=Mathf.Clamp((int)((.34f-shotTime)/.34f*count),0,count-1);
            if(actionId=="bolt")index=Mathf.Clamp((int)((.42f-shotTime)/.42f*count),0,count-1);
            FrameIndex=index;
            int facing=exit?1:player.AimDirection.x<0?-1:1;
            visual.localScale=new Vector3(facing,1,1);visual.localPosition=new Vector3(0,-.70f,0);
            if(rig!=null)
            {
                if(!player.Melee&&rig.Show(actionId,player.ActiveWeapon,player.AimDirection,visual.gameObject.activeSelf,elapsed,player.Grounded,body.linearVelocity.y))
                {figure.gameObject.SetActive(false);torso.gameObject.SetActive(false);tail.gameObject.SetActive(false);upperArm.gameObject.SetActive(false);forearm.gameObject.SetActive(false);weapon.gameObject.SetActive(false);return;}
                rig.Hide();
            }
            figure.gameObject.SetActive(true);
            bool assembled=!player.Melee&&(actionId=="idle"||actionId=="walk"||actionId=="run");
            var frame=action.frames[index];figure.sharedMesh=assembled?frame.legs:frame.mesh;figure.GetComponent<MeshRenderer>().sharedMaterial=action.material;
            torso.gameObject.SetActive(assembled);tail.gameObject.SetActive(false); // Lower-body frames already include the tail.
            tail.transform.localPosition=new Vector3(-.19f,.78f,0);tail.transform.localRotation=Quaternion.Euler(0,0,-15+Mathf.Sin(elapsed*6)*8);
            bool bakedWeapon=actionId=="pistol-reload"||actionId=="shell-load"||actionId=="pump"||actionId=="bolt"||actionId=="melee";
            bool showWeapon=!player.Melee&&!bakedWeapon&&visual.gameObject.activeSelf;
            weapon.gameObject.SetActive(showWeapon);
            if(showWeapon)
            {
                string id=player.ActiveWeapon==0?"field-pistol":player.ActiveWeapon==1?"field-shotgun":player.ActiveWeapon==2?"field-smg":"field-sniper";
                var part=art.FindPart(id);weapon.sharedMesh=part.mesh;weapon.GetComponent<MeshRenderer>().sharedMaterial=part.material;
                weapon.transform.localPosition=new Vector3(.25f-(shotTime>0?.035f:0),0,0);
            }
            bool arms=assembled&&showWeapon;upperArm.gameObject.SetActive(arms);forearm.gameObject.SetActive(arms);
            if(arms)
            {
                Vector2 shoulder=(Vector2)player.transform.position+new Vector2(-.12f*facing,.48f);
                Vector2 hand=gunPivot.TransformPoint(new Vector3(.26f,-.035f,0));
                Vector2 delta=hand-shoulder;float distance=delta.magnitude;Vector2 direction=distance>.001f?delta/distance:Vector2.right*facing;
                const float a=.275f,b=.29f;float d=Mathf.Clamp(distance,.04f,a+b-.005f);
                float along=(a*a-b*b+d*d)/(2*d);float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                Vector2 elbow=shoulder+direction*along+new Vector2(direction.y,-direction.x)*height*facing;
                Bone(upperArm,shoulder,elbow,.28f,facing);Bone(forearm,elbow,hand,.29f,facing);
            }
        }
        static void Bone(MeshFilter part,Vector2 start,Vector2 end,float length,int facing)
        {
            part.transform.position=start;part.transform.rotation=Quaternion.FromToRotation(Vector3.down,(Vector3)(end-start));
            part.transform.localScale=new Vector3(facing,(end-start).magnitude/length,1);
        }
    }
}
