using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ForestGunPrototype
{
    public sealed class PrototypeCourierRigVisual : MonoBehaviour
    {
        static readonly string[] Arguments = Environment.GetCommandLineArgs();
        public static bool Requested { get; } = Array.IndexOf(Arguments, "--courier-v6") < 0;
        public static bool V09Requested { get; } = Requested &&
            (Array.IndexOf(Arguments, "--courier-v9") >= 0 || Array.IndexOf(Arguments, "--courier-v8") < 0);
        PrototypeCourierRigArt art;Transform parts;Camera capture;RenderTexture texture;GameObject output;
        readonly Dictionary<string,SpriteRenderer> renderers=new Dictionary<string,SpriteRenderer>();
        Material composite;Camera mainCamera;
        static readonly Dictionary<Camera,Vector2Int> masks=new Dictionary<Camera,Vector2Int>();
        public bool Visible=>output!=null&&output.activeSelf;
        public string PoseId{get;private set;}
        public int BodyFrameIndex{get;private set;}
        public int BodyFrameCount=>art.clips==null?3:Array.FindAll(art.items,i=>i.id.StartsWith("idle_")||i.id.StartsWith("run_")||i.id.StartsWith("jump_")).Length;
        public Vector2 RegistrationOrigin{get;private set;}
        public float MaxJointError{get;private set;}
        public Vector3 Muzzle{get;private set;}
        public Transform MuzzleAnchor{get;private set;}
        public bool Initialize()
        {
            art=Resources.Load<PrototypeCourierRigArt>(V09Requested?"ForestCourierRigV09":"ForestCourierRigV08");if(art==null)return false;
            MuzzleAnchor=new GameObject("Rig muzzle anchor").transform;MuzzleAnchor.SetParent(transform,false);
            parts=new GameObject("V08 separate parts").transform;parts.SetParent(transform,false);
            string[] order={"upper_far","body","fore_far","upper_near","fore_near","weapon","hand_far","hand_near"};
            for(int i=0;i<order.Length;i++)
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
        public bool Show(string action,int slot,Vector2 aim,bool visible,float elapsed=0,bool grounded=false,float verticalSpeed=0)
        {
            if(art==null||slot<0||slot>3)return false;
            string pose=action=="walk"?"run":action;if(pose!="idle"&&pose!="run"&&pose!="jump")return false;
            var clip=art.FindClip(pose);BodyFrameIndex=0;
            if(clip!=null)
            {
                float fps=action=="walk"?clip.fps*.65f:clip.fps;
                BodyFrameIndex=clip.loop?(int)(elapsed*fps)%clip.frames.Length:Mathf.Min(clip.frames.Length-1,(int)(elapsed*fps));
                if(pose=="jump")BodyFrameIndex=grounded?5:verticalSpeed>3?(elapsed<.035f?0:elapsed<.10f?1:2):verticalSpeed< -3?4:3;
            }
            var b=art.Find(clip==null?pose:clip.frames[BodyFrameIndex]);string gunId=new[]{"pistol","shotgun","smg","sniper"}[slot];var gun=art.Find(gunId);
            int facing=aim.x<0?-1:1;float angle=Mathf.Atan2(-aim.y,Mathf.Abs(aim.x));
            float gunScale=clip==null?1:PrototypeCourierRigSolver.WeaponScale(gunId);
            Vector2 root=clip==null?b.At("root"):clip.origin;
            if(!PrototypeCourierRigSolver.Solve(art,b,gun,angle,out var p,gunScale,root))return false;
            PoseId=pose;MaxJointError=0;RegistrationOrigin=root;
            // One origin per animation preserves the artist's frame-to-frame body motion.
            parts.localScale=new Vector3(facing,1,1);parts.localPosition=new Vector3(0,-.70f+(clip==null?235f/PrototypeCourierRigArt.PixelsPerUnit:0),0);
            Place("body",b.id,root,root,0,root,PrototypeCourierRigArt.BodyScale(b.id));
            Limb("upper_near",PrototypeCourierRigArt.BodyAnchor(b,"shoulderNear",root),p.nearElbow,root);Limb("fore_near",p.nearElbow,p.nearWrist,root);
            Limb("upper_far",PrototypeCourierRigArt.BodyAnchor(b,"shoulderFar",root),p.farElbow,root);Limb("fore_far",p.farElbow,p.farWrist,root);
            Place("weapon",gunId,gun.At("grip"),p.grip,angle,root,gunScale);
            var hand=art.Find("hand_pistol");Place("hand_near",hand.id,hand.At("grip"),p.grip,angle,root);
            hand=art.Find(slot==0?"hand_pistol":"hand_support");Vector2 support=p.grip+PrototypeCourierRigSolver.Rotate((gun.At("supportGrip")-gun.At("grip"))*gunScale,angle);
            Place("hand_far",hand.id,hand.At("grip"),support,angle,root);
            Vector2 muzzle=p.grip+PrototypeCourierRigSolver.Rotate((gun.At("muzzle")-gun.At("grip"))*gunScale,angle)-root;
            Muzzle=parts.TransformPoint(new Vector3(muzzle.x,-muzzle.y,0)/PrototypeCourierRigArt.PixelsPerUnit);
            MuzzleAnchor.position=Muzzle;MuzzleAnchor.gameObject.SetActive(visible);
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
