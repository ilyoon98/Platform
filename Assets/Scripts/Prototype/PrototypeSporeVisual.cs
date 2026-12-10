using UnityEngine;

namespace ForestGunPrototype
{
    // Enemy gameplay drives this renderer. No attack, movement or damage is owned by animation.
    public sealed class PrototypeSporeVisual : MonoBehaviour
    {
        public const float RecoveryDuration=.30f;
        PrototypeSporeArt art;
        MeshFilter mesh;
        MeshRenderer drawing;
        Transform pivot;
        MaterialPropertyBlock tint;
        float clock,hurt,recovery,deathTime,landing;
        bool dying,wasGrounded=true;
        int facing=1;
        static readonly int TintId=Shader.PropertyToID("_Tint");
        public string ActionId{get;private set;}="idle";
        public int FrameIndex{get;private set;}
        public int Facing=>facing;
        public Vector2 Muzzle=>pivot.TransformPoint(art.proceduralPixelSize>0?new Vector3(11,9)*art.proceduralPixelSize:new Vector3(.33f,.48f,0));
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
        public void Hit(){if(!dying)hurt=.20f;}
        public void Die(){dying=true;deathTime=0;hurt=recovery=0;tint.SetColor(TintId,Color.white);drawing.SetPropertyBlock(tint);Pose("death",0);}
        public void Tick(float dt,Vector2 velocity,bool grounded,float windup,float windupTotal)
        {
            if(dying)
            {
                deathTime+=dt;Pose("death",Mathf.FloorToInt(deathTime*8));
                if(deathTime>=.9f)Destroy(transform.parent.parent.gameObject);
                return;
            }
            if(grounded&&!wasGrounded)landing=.14f;
            wasGrounded=grounded;clock+=dt;
            // Damage flashes still register, but ordinary bullets cannot hide or delay a committed attack.
            if(windup>=0){Pose("attack",Mathf.Min(2,Mathf.FloorToInt((1-windup/Mathf.Max(.001f,windupTotal))*3)));}
            else if(recovery>0){Pose("attack",3+Mathf.Min(2,Mathf.FloorToInt((RecoveryDuration-recovery)*10)));recovery=Mathf.Max(0,recovery-dt);}
            else if(hurt>0){Pose("hit",hurt>.1f?0:1);}
            else if(!grounded){Pose("jump",velocity.y>1?1:2);}
            else if(landing>0){Pose("jump",3);landing=Mathf.Max(0,landing-dt);}
            else {string id=Mathf.Abs(velocity.x)>.1f?"walk":"idle";if(id=="idle"&&ActionId!=id)clock=0;var clip=art.Find(id);Pose(id,clip.FrameAt(clock));}
            tint.SetColor(TintId,hurt>.12f?new Color(1.2f,1.2f,1.2f,1):Color.white);drawing.SetPropertyBlock(tint);
            hurt=Mathf.Max(0,hurt-dt);
        }
        void Pose(string id,int index)
        {
            var clip=art.Find(id);ActionId=id;FrameIndex=Mathf.Clamp(index,0,clip.frames.Length-1);
            mesh.sharedMesh=clip.frames[FrameIndex];drawing.sharedMaterial=clip.material;
        }
    }
}
