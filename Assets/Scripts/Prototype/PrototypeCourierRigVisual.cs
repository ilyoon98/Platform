using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ForestGunPrototype
{
    public sealed class PrototypeCourierRigVisual : MonoBehaviour
    {
        static readonly string[] Arguments = Environment.GetCommandLineArgs();
        static bool HasArgument(string argument) => Array.IndexOf(Arguments, argument) >= 0;
        static bool V08Requested => HasArgument("--courier-v8");
        public static bool V09Requested => HasArgument("--courier-v9");
        public static bool SDRequested => HasArgument("--courier-sd");
        // The original character smoke suite exercises the V06 art when no preview flag is supplied.
        public static bool UsesSD => (SDRequested ||
            (!V08Requested && !V09Requested && !HasArgument("--courier-v06") && !HasArgument("--courier-v6") && !HasArgument("--character-smoke"))) &&
            PrototypeCourierRigArt.SD != null;
        public static bool Requested => UsesSD || V09Requested || V08Requested;
        public bool IsSD { get; private set; }
        PrototypeCourierRigArt art;Transform parts;Camera capture;RenderTexture texture;GameObject output;
        readonly Dictionary<string,SpriteRenderer> renderers=new Dictionary<string,SpriteRenderer>();
        Material composite;Camera mainCamera;MaterialPropertyBlock tintBlock;Color tint=Color.white;
        float shotAge=99,reloadProgress;int shotSlot=-1;bool reloading;
        public bool HoldsWeapon=>Visible&&renderers["weapon"].enabled;
        public bool FlashVisible=>IsSD&&Visible&&renderers["flash"].enabled;
        public bool MagazineVisible=>IsSD&&Visible&&renderers["magazine"].enabled;
        public Vector2 SupportShift{get;private set;}
        public void SetCombat(float age,int slot,bool reload,float progress){shotAge=age;shotSlot=slot;reloading=reload;reloadProgress=progress;}
        static readonly Dictionary<Camera,Vector2Int> masks=new Dictionary<Camera,Vector2Int>();
        public bool Visible=>output!=null&&output.activeSelf;
        public string PoseId{get;private set;}
        public int BodyFrameIndex{get;private set;}
        public int BodyFrameCount=>art.clips==null?3:Array.FindAll(art.items,i=>i.file.StartsWith("Bodies/")).Length;
        public Vector2 RegistrationOrigin{get;private set;}
        public float MaxJointError{get;private set;}
        public Vector3 Muzzle{get;private set;}
        public Transform MuzzleAnchor{get;private set;}
        public bool Initialize()
        {
            IsSD = UsesSD;
            art = IsSD ? PrototypeCourierRigArt.SD :
                Resources.Load<PrototypeCourierRigArt>(V09Requested ? "ForestCourierRigV09" : "ForestCourierRigV08");
            if (art == null) return false;
            MuzzleAnchor=new GameObject("Rig muzzle anchor").transform;MuzzleAnchor.SetParent(transform,false);
            parts=new GameObject("V08 separate parts").transform;parts.SetParent(transform,false);
            var order=new List<string>{"upper_far","body","fore_far","upper_near","fore_near","weapon","hand_far","hand_near"};
            if(IsSD)order.AddRange(new[]{"flash","case","magazine"});
            for(int i=0;i<order.Count;i++)
            {var go=new GameObject(order[i]);go.layer=30;go.transform.SetParent(parts,false);var sr=go.AddComponent<SpriteRenderer>();sr.sortingOrder=i;sr.sharedMaterial=art.partMaterial;renderers.Add(order[i],sr);}
            texture=new RenderTexture(1024,1024,24,RenderTextureFormat.ARGB32){name="V08 assembled silhouette",filterMode=FilterMode.Point,antiAliasing=1};texture.Create();
            var cameraGo=new GameObject("V08 silhouette camera");cameraGo.transform.SetParent(transform,false);cameraGo.transform.localPosition=new Vector3(0,.15f,-5);
            capture=cameraGo.AddComponent<Camera>();capture.orthographic=true;capture.orthographicSize=1.65f;capture.nearClipPlane=.1f;capture.farClipPlane=8;capture.cullingMask=1<<30;
            capture.clearFlags=CameraClearFlags.SolidColor;capture.backgroundColor=Color.clear;capture.allowHDR=false;capture.allowMSAA=false;capture.depth=-20;capture.targetTexture=texture;
            var data=capture.GetUniversalAdditionalCameraData();data.renderPostProcessing=false;data.renderShadows=false;data.antialiasing=AntialiasingMode.None;
            mainCamera=Camera.main;
            if(masks.TryGetValue(mainCamera,out var lease))masks[mainCamera]=new Vector2Int(lease.x,lease.y+1);
            else masks.Add(mainCamera,new Vector2Int(mainCamera.cullingMask,1));
            mainCamera.cullingMask&=~(1<<30);
            output=GameObject.CreatePrimitive(PrimitiveType.Quad);output.name="V08 composite outline";DestroyImmediate(output.GetComponent<Collider>());output.transform.SetParent(transform,false);
            output.transform.localPosition=new Vector3(0,.15f,0);output.transform.localScale=Vector3.one*3.3f;
            composite=new Material(art.compositeMaterial);composite.mainTexture=texture;composite.SetFloat("_Width",3f/(3.3f*PrototypeCourierRigArt.PixelsPerUnit));
            var renderer=output.GetComponent<MeshRenderer>();renderer.sharedMaterial=composite;renderer.sortingOrder=22;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Hide();return true;
        }
        public void Hide(){if(output!=null)output.SetActive(false);if(parts!=null)parts.gameObject.SetActive(false);if(capture!=null)capture.enabled=false;if(MuzzleAnchor!=null)MuzzleAnchor.gameObject.SetActive(false);}
        void Place(string renderer,string item,Vector2 pivot,Vector2 target,float angle,Vector2 root,float scale=1)
        {
            var sr=renderers[renderer];sr.sprite=art.Find(item).sprite;
            Vector2 p=target-PrototypeCourierRigSolver.Rotate(pivot*scale,angle)-root;
            sr.transform.localPosition=new Vector3(p.x,-p.y,0)/PrototypeCourierRigArt.PixelsPerUnit;
            sr.transform.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
            sr.transform.localScale=Vector3.one*scale;
        }
        void Limb(string name,Vector2 start,Vector2 end,Vector2 root)
        {
            var item=art.Find(name);bool upper=name.StartsWith("upper");Vector2 pivot=item.At(upper?"shoulder":"elbow");Vector2 original=item.At(upper?"elbow":"wrist")-pivot;
            Vector2 delta=end-start;float angle=Mathf.Atan2(delta.y,delta.x)-Mathf.Atan2(original.y,original.x);
            Place(name,name,pivot,start,angle,root);
            MaxJointError=Mathf.Max(MaxJointError,Mathf.Abs(delta.magnitude-original.magnitude));
        }
        float Fps(PrototypeCourierRigArt.Clip clip,string action)=>!IsSD&&action=="walk"?clip.fps*.65f:clip.fps;
        // Seconds per loop, or 0 when this action is not a rig loop. Lets the caller share one stride phase.
        public float CycleDuration(string action)
        {var clip=art==null?null:art.FindClip(!IsSD&&action=="walk"?"run":action);return clip==null||!clip.loop?0:clip.frames.Length/Fps(clip,action);}
        public void Tint(Color color)
        {
            if(color==tint||renderers.Count==0)return;tint=color;if(tintBlock==null)tintBlock=new MaterialPropertyBlock();
            foreach(var sr in renderers.Values){sr.GetPropertyBlock(tintBlock);tintBlock.SetColor("_Tint",color);sr.SetPropertyBlock(tintBlock);}
        }
        public bool Show(string action,int slot,Vector2 aim,bool visible,float elapsed=0,bool grounded=false,float verticalSpeed=0,PrototypeCourierPose motion=default)
        {
            if(art==null||slot<0||slot>(IsSD?4:3))return false;
            bool unarmed=slot==4;
            string pose=!IsSD&&action=="walk"?"run":action;
            if(IsSD){if(action=="struggle")pose="crouch";else if(art.FindClip(pose)==null)pose="idle";}
            else if(pose!="idle"&&pose!="run"&&pose!="jump")return false;
            bool fullBody=IsSD&&(pose=="death"||pose=="melee");
            var clip=art.FindClip(pose);BodyFrameIndex=0;
            if(clip!=null)
            {
                float fps=Fps(clip,action);
                BodyFrameIndex=clip.loop?(int)(elapsed*fps)%clip.frames.Length:Mathf.Min(clip.frames.Length-1,(int)(elapsed*fps));
                if(pose=="jump")BodyFrameIndex=grounded?5:verticalSpeed>3?(elapsed<.035f?0:elapsed<.10f?1:2):verticalSpeed< -3?4:3;
            }
            var b=art.Find(clip==null?pose:clip.frames[BodyFrameIndex]);string gunId=PrototypeCourierRigArt.WeaponId(unarmed?0:slot);var gun=art.Find(gunId);
            if(IsSD&&reloading)motion.raise-=25*Mathf.Sin(Mathf.Clamp01(reloadProgress)*Mathf.PI);
            int facing=aim.x<0?-1:1;float angle=Mathf.Atan2(-aim.y,Mathf.Abs(aim.x));
            if(motion.lean!=0||motion.raise!=0||motion.stretch!=Vector2.zero)
            {
                // Solve in the leaned/squashed frame so the barrel still points along the requested world direction.
                float up=-angle+motion.raise*Mathf.Deg2Rad;
                Vector2 local=Quaternion.Euler(0,0,-motion.lean)*new Vector2(facing*Mathf.Cos(up),Mathf.Sin(up));
                angle=Mathf.Atan2(-local.y/(1+motion.stretch.y),local.x*facing/(1+motion.stretch.x));
            }
            float gunScale=IsSD||clip==null?1:PrototypeCourierRigSolver.WeaponScale(gunId);
            Vector2 root=clip==null?b.At("root"):clip.origin;
            SupportShift=Vector2.zero;
            if(IsSD&&!unarmed&&!fullBody)
            {
                if(reloading)
                {
                    float reach=Mathf.Sin(Mathf.Clamp01(reloadProgress)*Mathf.PI);
                    Vector2 reloadGrip=gun.At("grip")+new Vector2(slot==1?22:8,26+14*reach);
                    SupportShift=(reloadGrip-gun.At("supportGrip"))*reach;
                }
                else if(shotSlot==slot&&slot==1&&shotAge>.08f&&shotAge<.4f)SupportShift=Vector2.left*(18*Mathf.Sin((shotAge-.08f)/.32f*Mathf.PI));
                else if(shotSlot==slot&&slot==3&&shotAge>.10f&&shotAge<.55f)SupportShift=new Vector2(-30,-8)*Mathf.Sin((shotAge-.10f)/.45f*Mathf.PI);
            }
            var p=default(PrototypeCourierRigSolver.Pose);
            if(!unarmed&&!fullBody&&!PrototypeCourierRigSolver.Solve(art,b,gun,angle,out p,gunScale,root,motion.recoil*PrototypeCourierRigArt.PixelsPerUnit,SupportShift))return false;
            PoseId=pose;MaxJointError=0;RegistrationOrigin=root;
            // One origin per animation preserves the artist's frame-to-frame body motion. It is also the lean/squash pivot.
            parts.localScale=motion.Scale(facing);parts.localRotation=motion.Rotation;
            parts.localPosition=new Vector3(motion.shift,-.70f+(clip==null?235f/PrototypeCourierRigArt.PixelsPerUnit:0),0);
            Place("body",b.id,root,root,0,root,PrototypeCourierRigArt.BodyScale(b.id));
            foreach(var entry in renderers)entry.Value.enabled=entry.Key=="body"||!fullBody;
            if(IsSD){renderers["flash"].enabled=false;renderers["case"].enabled=false;renderers["magazine"].enabled=false;}
            if(fullBody){MuzzleAnchor.gameObject.SetActive(false);output.SetActive(visible);parts.gameObject.SetActive(visible);capture.enabled=visible;return true;}
            renderers["weapon"].enabled=!unarmed;
            if(unarmed)
            {
                float swing=clip!=null&&clip.loop&&pose!="idle"&&pose!="crouch"?Mathf.Sin(elapsed*clip.fps/clip.frames.Length*Mathf.PI*2)*(pose=="run"?.65f:.35f):0;
                float punch=action=="melee"?Mathf.Sin(Mathf.Clamp01(elapsed/.38f)*Mathf.PI):0;
                void FreeArm(string side,string handRenderer,float rotation)
                {
                    Vector2 shoulder=b.At(side=="near"?"shoulderNear":"shoulderFar");var upper=art.Find("upper_"+side);var fore=art.Find("fore_"+side);
                    float a=Vector2.Distance(upper.At("shoulder"),upper.At("elbow")),z=Vector2.Distance(fore.At("elbow"),fore.At("wrist"));
                    Vector2 elbow=shoulder+PrototypeCourierRigSolver.Rotate(new Vector2(a,0),rotation),wrist=elbow+PrototypeCourierRigSolver.Rotate(new Vector2(z,0),rotation-.3f);
                    Limb("upper_"+side,shoulder,elbow,root);Limb("fore_"+side,elbow,wrist,root);var hand=art.Find("hand_melee");Place(handRenderer,hand.id,hand.At("wrist"),wrist,rotation-.3f,root);
                }
                FreeArm("near","hand_near",Mathf.Lerp(1.4f+swing,0,punch));FreeArm("far","hand_far",1.4f-swing);
                Muzzle=transform.position;MuzzleAnchor.gameObject.SetActive(false);output.SetActive(visible);parts.gameObject.SetActive(visible);capture.enabled=visible;return true;
            }
            Limb("upper_near",PrototypeCourierRigArt.BodyAnchor(b,"shoulderNear",root),p.nearElbow,root);Limb("fore_near",p.nearElbow,p.nearWrist,root);
            Limb("upper_far",PrototypeCourierRigArt.BodyAnchor(b,"shoulderFar",root),p.farElbow,root);Limb("fore_far",p.farElbow,p.farWrist,root);
            Place("weapon",gunId,gun.At("grip"),p.grip,angle,root,gunScale);
            var hand=art.Find("hand_pistol");Place("hand_near",hand.id,hand.At("grip"),p.grip,angle,root);
            hand=art.Find(slot==0?"hand_pistol":"hand_support");Vector2 support=p.grip+PrototypeCourierRigSolver.Rotate((gun.At("supportGrip")-gun.At("grip"))*gunScale+SupportShift,angle);
            Place("hand_far",hand.id,hand.At("grip"),support,angle,root);
            Vector2 muzzle=p.grip+PrototypeCourierRigSolver.Rotate((gun.At("muzzle")-gun.At("grip"))*gunScale,angle)-root;
            Muzzle=parts.TransformPoint(new Vector3(muzzle.x,-muzzle.y,0)/PrototypeCourierRigArt.PixelsPerUnit);
            MuzzleAnchor.position=Muzzle;MuzzleAnchor.gameObject.SetActive(visible);
            if(IsSD)
            {
                if(shotSlot==slot&&shotAge<.075f)
                {var flash=art.Find("flash_"+gunId);Place("flash",flash.id,flash.At("origin"),muzzle+root,angle,root,1-shotAge*4);renderers["flash"].enabled=true;}
                if(shotSlot==slot&&shotAge<.35f)
                {var shell=art.Find("case");Vector2 at=p.grip+PrototypeCourierRigSolver.Rotate(gun.At("eject")-gun.At("grip"),angle)+new Vector2(-shotAge*85,-shotAge*150+shotAge*shotAge*350);Place("case",shell.id,shell.At("origin"),at,shotAge*10,root);renderers["case"].enabled=true;}
                if(reloading&&reloadProgress>.12f&&reloadProgress<.86f)
                {var mag=art.Find(slot==1?"case":"mag_"+gunId);Place("magazine",mag.id,mag.At("origin"),support+new Vector2(0,8),angle,root);renderers["magazine"].enabled=true;}
            }
            output.SetActive(visible);parts.gameObject.SetActive(visible);capture.enabled=visible;return true;
        }
        void OnDestroy()
        {
            // Restart can create the new player before Unity destroys the previous one.
            if(mainCamera!=null&&masks.TryGetValue(mainCamera,out var lease))
            {if(lease.y==1){mainCamera.cullingMask=(mainCamera.cullingMask&~(1<<30))|(lease.x&(1<<30));masks.Remove(mainCamera);}else masks[mainCamera]=new Vector2Int(lease.x,lease.y-1);}
            if(texture!=null){texture.Release();Destroy(texture);}if(composite!=null)Destroy(composite);
        }
    }
}
