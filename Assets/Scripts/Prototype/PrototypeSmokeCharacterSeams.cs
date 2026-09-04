using System.Collections;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator CharacterSeamSheet()
        {
            G.Pause();G.Follow.enabled=false;G.GetComponent<PrototypeUI>().enabled=false;
            var camera=Camera.main;int mask=camera.cullingMask;var background=camera.backgroundColor;
            camera.cullingMask=1<<30;camera.orthographicSize=5;camera.backgroundColor=new Color(.12f,.19f,.22f);
            G.Follow.SetPreviewPosition(new Vector3(0,0,-10));
            var sheet=new GameObject("Character seam inspection");var art=PrototypeCourierArt.Current;
            var torso=art.FindPart("torso");int cell=0;
            foreach(string id in new[]{"idle","walk","run"})
            {
                var action=art.Find(id);
                for(int frame=0;frame<action.frames.Length;frame++)
                {
                    var root=new GameObject(id+" "+frame);root.transform.SetParent(sheet.transform,false);
                    root.transform.localPosition=new Vector3(-7+cell%5*3.5f,2.8f-cell/5*2.2f,0);cell++;
                    Mesh("Torso",torso.mesh,torso.material,23);Mesh("Legs",action.frames[frame].legs,action.material,22);
                    void Mesh(string name,Mesh mesh,Material material,int order)
                    {var go=new GameObject(name);go.layer=30;go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=material;mr.sortingOrder=order;}
                    var title=new GameObject("Label");title.layer=30;title.transform.SetParent(root.transform,false);title.transform.localPosition=new Vector3(-.5f,1.85f,0);
                    var text=title.AddComponent<TextMesh>();text.text=id+" "+(frame+1);text.fontSize=28;text.characterSize=.07f;text.color=new Color(.84f,.91f,.89f);
                }
            }
            yield return Capture("character-seams-right");
            foreach(Transform pose in sheet.transform){foreach(Transform child in pose)if(child.name!="Label")child.localScale=new Vector3(-1,1,1);}
            yield return Capture("character-seams-left");
            Check(cell==20,"ART-SEAM-01","Rendered all 20 armed idle/walk/run poses in both directions for silhouette inspection");
            Destroy(sheet);camera.cullingMask=mask;camera.backgroundColor=background;camera.orthographicSize=PrototypeCameraFollow.GameplaySize;G.Follow.enabled=true;G.GetComponent<PrototypeUI>().enabled=true;
        }
    }
}
