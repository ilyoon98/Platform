using UnityEngine;

namespace ForestGunPrototype
{
    // Enemy gameplay drives this renderer. No attack, movement or damage is owned by animation.
    public sealed class PrototypeSporeVisual : MonoBehaviour
    {
        public const float RecoveryDuration=.30f;
        public const float HitDuration=.42f;
        PrototypeSporeArt art;
        MeshFilter mesh;
        MeshRenderer drawing;
        Transform pivot;
        MaterialPropertyBlock tint;
        float clock,hurt,recovery,deathTime,landing,airborneTime;
        bool dying,wasGrounded=true;
        int facing=1;
        static readonly int TintId=Shader.PropertyToID("_Tint");
        public string ActionId{get;private set;}="idle";
        public int FrameIndex{get;private set;}
        public int Facing=>facing;
        public Vector2 Muzzle=>pivot.TransformPoint(art.proceduralPixelSize>0?(art.Find("attack").frames.Length==7?new Vector3(6,10):new Vector3(11,9))*art.proceduralPixelSize:new Vector3(.33f,.48f,0));
        public static PrototypeSporeVisual Attach(Transform visual)
        {
            var art=PrototypeSporeArt.Current;
            if(art==null)return null;
            foreach(Transform child in visual)child.gameObject.SetActive(false);
            var go=new GameObject("Spore mushroom");go.transform.SetParent(visual,false);
            var v=go.AddComponent<PrototypeSporeVisual>();v.art=art;v.pivot=go.transform;
            v.mesh=go.AddComponent<MeshFilter>();v.drawing=go.AddComponent<MeshRenderer>();
            v.drawing.sortingOrder=15;v.drawing.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;v.drawing.receiveShadows=false;
            v.tint=new MaterialPropertyBlock();v.Pose("idle",0);return v;
        }
        public void Face(float x){if(Mathf.Abs(x)>.01f)facing=x<0?-1:1;pivot.localScale=new Vector3(facing,1,1);}
        public void Release(float direction){Face(direction);hurt=0;recovery=RecoveryDuration;Pose("attack",3);}
        public void Hit(){if(!dying)hurt=HitDuration;}
        public void Die(){dying=true;deathTime=0;hurt=recovery=0;tint.SetColor(TintId,Color.white);drawing.SetPropertyBlock(tint);Pose("death",0);}
        public void Tick(float dt,Vector2 velocity,bool grounded,float windup,float windupTotal)
        {
            if(dying)
            {
                deathTime+=dt;Pose("death",art.Find("death").FrameAt(deathTime,false));
                if(deathTime>=.9f)Destroy(transform.parent.parent.gameObject);
                return;
            }
            if(grounded&&!wasGrounded)landing=.14f;
            airborneTime=grounded?0:airborneTime+dt;
            wasGrounded=grounded;clock+=dt;
            // Damage flashes still register, but ordinary bullets cannot hide or delay a committed attack.
            if(windup>=0){Pose("attack",AttackFrame(1-windup/Mathf.Max(.001f,windupTotal),0,3));}
            else if(recovery>0){Pose("attack",AttackFrame(1-recovery/RecoveryDuration,3,art.Find("attack").frames.Length-3));recovery=Mathf.Max(0,recovery-dt);}
            else if(hurt>0){Pose("hit",art.Find("hit").FrameAt(HitDuration-hurt,false));}
            else if(!grounded){Pose("jump",velocity.y>1?(airborneTime<.06f?0:1):2);}
            else if(landing>0){Pose("jump",3);landing=Mathf.Max(0,landing-dt);}
            else {string id=Mathf.Abs(velocity.x)>.1f?"walk":"idle";if(ActionId!=id)clock=0;var clip=art.Find(id);Pose(id,clip.FrameAt(clock));}
            tint.SetColor(TintId,hurt>HitDuration-.08f?new Color(1.2f,1.2f,1.2f,1):Color.white);drawing.SetPropertyBlock(tint);
            hurt=Mathf.Max(0,hurt-dt);
        }
        // Preserve gameplay windup/recovery lengths while retaining each preview's relative holds.
        int AttackFrame(float progress,int first,int count)
        {
            var clip=art.Find("attack");var durations=clip.frameDurations;
            if(durations==null||durations.Length!=clip.frames.Length)
                return first+Mathf.Min(count-1,Mathf.FloorToInt(Mathf.Clamp01(progress)*count));
            float total=0;for(int i=first;i<first+count;i++)total+=durations[i];
            float remaining=Mathf.Clamp01(progress)*total;
            for(int i=first;i<first+count;i++){if(remaining<durations[i])return i;remaining-=durations[i];}
            return first+count-1;
        }
        void Pose(string id,int index)
        {
            var clip=art.Find(id);ActionId=id;FrameIndex=Mathf.Clamp(index,0,clip.frames.Length-1);
            mesh.sharedMesh=clip.frames[FrameIndex];drawing.sharedMaterial=clip.material;
        }
    }
}
