using UnityEngine;

namespace ForestGunPrototype
{
    // Frame art is shared; hazards own damage and drive the persistent animation clock.
    public sealed class PrototypeSporeMistVisual : MonoBehaviour
    {
        public const float BurstTime=.25f;
        public static readonly Vector2 Footprint=new Vector2(2,1.1f);
        static PrototypeSporeArt art;
        PrototypeSporeArt.Clip clip;
        MeshFilter mesh;
        float clock;
        bool transient,dissolving;
        public int FrameIndex{get;private set;}
        public bool Dissolving=>dissolving;
        public static PrototypeSporeMistVisual Attach(Transform parent,bool charge=false)
        {
            if(art==null)art=Resources.Load<PrototypeSporeArt>("ForestSporeMist");
            if(art==null)return null;
            var go=new GameObject(charge?"Pixel spore charge":"Pixel spore mist");go.transform.SetParent(parent,false);
            var v=go.AddComponent<PrototypeSporeMistVisual>();v.clip=art.Find("mist");v.transient=charge;
            v.mesh=go.AddComponent<MeshFilter>();var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=v.clip.material;renderer.sortingOrder=charge?16:14;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            if(charge)
            {
                go.transform.localScale=Vector3.one*.32f;
                var body=parent.GetComponent<Collider2D>();
                if(body!=null)go.transform.position=new Vector3(parent.position.x,body.bounds.min.y+Footprint.y*.32f*.5f,parent.position.z);
            }
            v.Pose(0);return v;
        }
        public void Tick(float elapsed)
        {
            if(dissolving)return;
            Pose(elapsed<BurstTime?Mathf.Min(1,Mathf.FloorToInt(elapsed*8)):
                elapsed<.375f?2:3+Mathf.FloorToInt((elapsed-.375f)*8)%3);
        }
        public void Dissolve()
        {
            if(dissolving)return;
            // The hazard can be removed immediately; these last two frames cannot damage.
            var area=transform.parent!=null?transform.parent.parent:null;
            transform.SetParent(area,true);dissolving=true;clock=0;Pose(6);
        }
        void Update()
        {
            if(!transient&&!dissolving)return;
            var g=PrototypeGame.Instance;
            if(g==null||g.Mode!=GameMode.Playing&&g.Mode!=GameMode.WeaponWheel)return;
            clock+=Time.deltaTime;
            if(dissolving){Pose(clock<.125f?6:7);if(clock>=.25f)Destroy(gameObject);}
            else {Pose(clock<.22f?0:1);if(clock>=.45f)Destroy(gameObject);}
        }
        void Pose(int frame){FrameIndex=frame;mesh.sharedMesh=clip.frames[frame];}
    }
}
