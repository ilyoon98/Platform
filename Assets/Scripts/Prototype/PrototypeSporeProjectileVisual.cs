using UnityEngine;

namespace ForestGunPrototype
{
    // Presentation only: the existing projectile raycast remains authoritative.
    public sealed class PrototypeSporeProjectileVisual : MonoBehaviour
    {
        static PrototypeSporeArt art;
        PrototypeSporeArt.Clip clip;
        MeshFilter mesh;
        float clock;
        public bool IsImpact{get;private set;}
        public int FrameIndex{get;private set;}
        public const float ImpactDuration=.31f;
        static bool Load(){if(art==null)art=Resources.Load<PrototypeSporeArt>("ForestSporeProjectile");return art!=null;}
        public static bool AttachFlight(GameObject root)
        {
            if(!Load())return false;
            root.GetComponent<SpriteRenderer>().enabled=false;root.transform.localScale=Vector3.one;
            Add(root,false);return true;
        }
        public static void Impact(Vector2 position)
        {
            if(!Load())return;
            var go=new GameObject("Spore impact");go.transform.position=position;Add(go,true);
        }
        public static void ClearImpacts()
        {
            foreach(var v in FindObjectsByType<PrototypeSporeProjectileVisual>(FindObjectsSortMode.None))
                if(v.IsImpact){v.gameObject.SetActive(false);Destroy(v.gameObject);}
        }
        static void Add(GameObject go,bool impact)
        {
            var v=go.AddComponent<PrototypeSporeProjectileVisual>();v.IsImpact=impact;v.clip=art.Find(impact?"impact":"flight");
            var graphics=new GameObject("Spore pixel art");graphics.transform.SetParent(go.transform,false);
            v.mesh=graphics.AddComponent<MeshFilter>();var renderer=graphics.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=v.clip.material;renderer.sortingOrder=impact?31:30;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;v.Pose(0);
        }
        void Update()
        {
            var g=PrototypeGame.Instance;if(g==null)return;
            if(g.Mode!=GameMode.Playing&&g.Mode!=GameMode.WeaponWheel)return;
            clock+=Time.deltaTime;
            if(IsImpact&&clock>=ImpactDuration){Destroy(gameObject);return;}
            Pose(clip.FrameAt(clock));
        }
        void Pose(int frame){FrameIndex=frame;mesh.sharedMesh=clip.frames[frame];}
    }
}
