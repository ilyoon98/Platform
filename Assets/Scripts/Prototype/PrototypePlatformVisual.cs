using UnityEngine;
using UnityEngine.Rendering;

namespace ForestGunPrototype
{
    // The 3D mesh is decoration. Only the existing, unmodified 2D terrain colliders block movement and shots.
    public sealed class PrototypePlatformVisual : MonoBehaviour
    {
        public Rect ProjectedArea { get; private set; }
        public MeshRenderer Renderer { get; private set; }
        public bool IsWalkable { get; private set; }

        static PrototypePlatformVisual Create(string name, Transform parent, Mesh mesh, Rect area, float depth, Color tint, int order, bool walkable)
        {
            var assets=PrototypePlatformAssets.Current;
            var root=new GameObject(name);root.transform.SetParent(parent,false);
            root.transform.localPosition=new Vector3(area.center.x,area.center.y,0);
            var visual=root.AddComponent<PrototypePlatformVisual>();visual.ProjectedArea=area;visual.IsWalkable=walkable;
            var tilt=new GameObject("Side view tilt").transform;tilt.SetParent(root.transform,false);
            const float angle=-8;
            // The sign's imported front faces +Z; turn it toward the side-view camera so it points east.
            tilt.localRotation=Quaternion.Euler(angle,walkable?0:180,0);
            var geometry=new GameObject("KayKit mesh");geometry.transform.SetParent(tilt,false);
            var bounds=mesh.bounds;
            // Fit the projected silhouette, including the small visible top face, to the original 2D rectangle.
            float radians=Mathf.Abs(angle)*Mathf.Deg2Rad;
            float meshHeight=(area.height-Mathf.Sin(radians)*depth)/Mathf.Cos(radians);
            var size=new Vector3(area.width/bounds.size.x,meshHeight/bounds.size.y,depth/bounds.size.z);
            geometry.transform.localScale=size;
            geometry.transform.localPosition=-Vector3.Scale(bounds.center,size);
            geometry.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=geometry.AddComponent<MeshRenderer>();renderer.sharedMaterial=assets.material;
            renderer.sortingOrder=order;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            var properties=new MaterialPropertyBlock();properties.SetColor("_Tint",tint);renderer.SetPropertyBlock(properties);
            visual.Renderer=renderer;return visual;
        }

        public static bool Ground(Transform parent,float a,float b,float? routeSignX=null)
        {
            var assets=PrototypePlatformAssets.Current;
            if(assets==null||!assets.Ready)return false;
            var group=new GameObject("KayKit forest ground").transform;group.SetParent(parent,false);
            for(float x=a;x<b;x+=4)
            {
                float width=Mathf.Min(4,b-x);
                Create("Moss platform module",group,assets.ground,new Rect(x,-4,width,4),1.35f,new Color(.48f,.63f,.56f),0,true);
            }
            // Keep route cues separate from collision and let authored stretches move them past hazards.
            float signWidth=1.35f;
            float signHeight=assets.sign.bounds.size.y*signWidth/assets.sign.bounds.size.x;
            Create("Forest route sign",group,assets.sign,new Rect(routeSignX??(a<0?4.8f:a+2.8f),.02f,signWidth,signHeight),.3f,new Color(.76f,.83f,.76f),-1,false);
            return true;
        }

        public static bool Ledge(GameObject ledge)
        {
            var assets=PrototypePlatformAssets.Current;
            if(assets==null||!assets.Ready)return false;
            var collider=ledge.GetComponent<BoxCollider2D>();
            Vector3 center=ledge.transform.TransformPoint(collider.offset);
            Vector3 size=Vector3.Scale(collider.size,ledge.transform.lossyScale);
            // Attach to the unscaled terrain parent, never to the collider's scaled transform.
            var area=new Rect(center.x-size.x*.5f,center.y-size.y*.5f,size.x,size.y);
            Create("KayKit timber ledge",ledge.transform.parent,assets.woodFloor,area,.8f,new Color(.80f,.84f,.74f),2,true);
            ledge.GetComponent<SpriteRenderer>().enabled=false;
            return true;
        }
    }
}
