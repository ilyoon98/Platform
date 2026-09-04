using UnityEngine;
using UnityEngine.Rendering;

namespace ForestGunPrototype
{
    public sealed class PrototypeImportedArt : MonoBehaviour
    {
        public string AssetId {get;private set;}
        public static GameObject Model(string id,Transform parent,Vector2 position,Vector2 box,Color tint,int order)
        {
            var model=PrototypeImportedAssets.Current?.GetModel(id);
            if(model==null||model.mesh==null)return null;
            var root=new GameObject("Imported "+id);root.transform.SetParent(parent,false);root.transform.localPosition=position;
            root.AddComponent<PrototypeImportedArt>().AssetId=id;
            var size=model.mesh.bounds.size;
            float scale=Mathf.Min(box.x/Mathf.Max(.001f,size.x),box.y/Mathf.Max(.001f,size.y));
            root.transform.localScale=Vector3.one*scale;
            root.AddComponent<MeshFilter>().sharedMesh=model.mesh;
            var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterials=model.materials;
            renderer.sortingOrder=order;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            var properties=new MaterialPropertyBlock();properties.SetColor("_Tint",tint);renderer.SetPropertyBlock(properties);
            return root;
        }
        public static bool Pickup(Transform parent,bool healing,bool weapon,int index)
        {
            if(weapon&&PrototypeCourierArt.Current!=null&&index>=0&&index<4)
            {
                string family=index==0?"pistol":index==1?"shotgun":index==2?"smg":"sniper";
                var part=PrototypeCourierArt.Current.FindPart("field-"+family);
                var go=new GameObject("Courier pickup "+family);go.transform.SetParent(parent,false);
                go.AddComponent<MeshFilter>().sharedMesh=part.mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=part.material;mr.sortingOrder=12;
                go.transform.localPosition=-part.mesh.bounds.center;go.transform.localScale=Vector3.one;
                return true;
            }
            string id=healing?"potion":weapon?"shotgun":"ammo";
            var model=Model(id,parent,Vector2.zero,healing?new Vector2(.45f,.65f):weapon?new Vector2(1.3f,.6f):new Vector2(.62f,.5f),Color.white,12);
            if(model==null)return false;
            if(!healing&&!weapon)
                PrototypeArt.Block("Ammo band",parent,new Vector2(0,-.24f),new Vector2(.48f,.055f),index==0?new Color(.94f,.79f,.39f):new Color(.89f,.47f,.3f),13);
            return true;
        }
        public static void DressStage(Transform parent)
        {
            Color wood=new Color(.64f,.73f,.64f),stone=new Color(.36f,.56f,.53f);
            foreach(float x in new[]{15,31,52,73,87,108,118,121,148})
            {
                float top=x==31||x==73||x==148?2.3f:x==121?3.4f:x==118?1.4f:x==108?2.1f:x==52?2:1.8f;
                foreach(float side in new[]{-1.6f,1.6f})
                {
                    var post=Model("support",parent,new Vector2(x+side,top*.5f),new Vector2(.22f,top),wood,-1);
                    if(post!=null){var size=post.GetComponent<MeshFilter>().sharedMesh.bounds.size;post.transform.localScale=new Vector3(.18f/size.x,top/size.y,.18f/size.z);}
                }
            }
            foreach(float x in new[]{21,48,99,134})
            {
                Model("chest",parent,new Vector2(x-.9f,.35f),new Vector2(.9f,.7f),new Color(.7f,.8f,.63f),-1);
                Model("flag",parent,new Vector2(x-1.8f,1),new Vector2(1.7f,2),wood,-2);
            }
            foreach(float x in new[]{44,96,137})
                Model("arch",parent,new Vector2(x,2.5f),new Vector2(4.8f,5),stone,-8);
            foreach(float x in new[]{40,93})
                foreach(float side in new[]{-2.15f,2.15f})
                    Model("pillar",parent,new Vector2(x+side,-1.1f),new Vector2(.8f,2.4f),stone,-1);
            foreach(float x in new[]{33,58,105,130,145})
                Model("rock",parent,new Vector2(x,.3f),new Vector2(1.05f,.6f),stone,-4);
            foreach(float x in new[]{52,108})
                foreach(float side in new[]{-1.65f,1.65f})
                {
                    float bottom=x==52?2.4f:2.5f,height=7.2f-bottom;
                    Model("chain",parent,new Vector2(x+side,bottom+height*.5f),new Vector2(.36f,height),new Color(.4f,.56f,.56f),-2);
                }
        }
    }
}
