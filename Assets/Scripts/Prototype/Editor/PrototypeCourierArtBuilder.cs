using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestGunPrototype.Editor
{
    // Import the supplied reference sheets without repainting or rewriting their pixels.
    // Foreground coverage is stored as a 2D mesh. The renderer samples the original PNG.
    public static class PrototypeCourierArtBuilder
    {
        const string Root="Assets/ForestCourierArt/CourierV06";
        const float HipJoin=.55f;
        [Serializable] sealed class Manifest { public Item[] items; }
        [Serializable] sealed class Item { public string id,file;public int count;public float fps;public bool loop;public Region[] regions; }
        [Serializable] sealed class Region { public int x,y,w,h;public float anchorX,anchorY; }
        [MenuItem("Forest Courier/Prepare courier character")]
        public static void Prepare()
        {
            string source=Path.Combine(Root,"Source");
            if(!File.Exists(source+"/manifest.json"))throw new Exception("Courier V06 manifest missing");
            Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Materials");
            AssetDatabase.Refresh();
            const string assetPath="Assets/Resources/ForestCourierCharacter.asset";
            var library=AssetDatabase.LoadAssetAtPath<PrototypeCourierArt>(assetPath);
            if(library==null){library=ScriptableObject.CreateInstance<PrototypeCourierArt>();AssetDatabase.CreateAsset(library,assetPath);}
            var actions=new List<PrototypeCourierArt.Action>();var parts=new List<PrototypeCourierArt.Part>();
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(source+"/manifest.json"));
            foreach(var item in manifest.items)
            {
                if(item.count==0)continue;
                var texture=Texture(source+"/"+item.file);var material=Material(item.id,texture);
                var action=new PrototypeCourierArt.Action{id=item.id,fps=item.fps,loop=item.loop,material=material,frames=new PrototypeCourierArt.Frame[item.regions.Length]};
                float scale=1.65f/MaxHeight(item.regions);
                if(item.id=="jump")scale=1.65f/470;
                if(item.id=="crouch-walk")scale=1.03f/MaxHeight(item.regions);
                if(item.id=="slide")scale=1.65f/455;
                for(int i=0;i<item.regions.Length;i++)
                {
                    var region=item.regions[i];string id=item.id+"-"+i;
                    var frame=new PrototypeCourierArt.Frame{mesh=Geometry(texture,region,scale,id)};
                    if(item.id=="idle"||item.id=="walk"||item.id=="run")frame.legs=Geometry(texture,region,scale,id+"-legs",float.NegativeInfinity,HipJoin+.025f);
                    action.frames[i]=frame;
                }
                actions.Add(action);
            }
            var sheet=Texture(source+"/courier-body-arm-parts-v03.png");var mat=Material("parts",sheet);
            Add("torso",new Region{x=108,y=87,w=248,h=920,anchorX=229,anchorY=1000},1.65f/910,HipJoin,float.PositiveInfinity);
            Add("tail",new Region{x=451,y=259,w=158,h=565,anchorX=542,anchorY=272},.0012f);
            Add("upper-arm",new Region{x=647,y=236,w=152,h=288,anchorX=733,anchorY=251},.00105f);
            Add("forearm",new Region{x=624,y=578,w=135,h=307,anchorX=682,anchorY=599},.00105f);
            void Add(string id,Region region,float scale,float min=float.NegativeInfinity,float max=float.PositiveInfinity)
            {parts.Add(new PrototypeCourierArt.Part{id=id,material=mat,mesh=Geometry(sheet,region,scale,id,min,max,true)});}
            foreach(var item in manifest.items)
            {
                if(item.count!=0)continue;
                var texture=Texture(source+"/"+item.file);var r=item.regions[0];
                // The grip stays close to the existing gun pivot. Shots keep the original gameplay origin.
                float width=item.id=="field-pistol"?.56f:item.id=="field-shotgun"?1.00f:item.id=="field-smg"?.78f:1.13f;
                float scale=width/r.w;
                r.anchorX=r.x+r.w*(item.id=="field-pistol"?.27f:item.id=="field-smg"?.60f:.39f);
                r.anchorY=r.y+r.h*.66f;
                parts.Add(new PrototypeCourierArt.Part{id=item.id,material=Material(item.id,texture),mesh=Geometry(texture,r,scale,item.id)});
            }
            library.actions=actions.ToArray();library.parts=parts.ToArray();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
            // V03 and V06 have different hip positions even when both use the same foot pivot.
            // Fit each moving thigh to the torso at the seam; retain the feet and original UVs.
            var torso=parts.Find(p=>p.id=="torso").mesh;
            foreach(var action in actions)foreach(var frame in action.frames)if(frame.legs!=null)JoinThighs(frame.legs,torso,(Texture2D)action.material.mainTexture);
            AssetDatabase.SaveAssets();
            if(library.FrameCount!=66)throw new Exception("Expected 66 courier action frames");
            Debug.Log("Courier V06 ready: "+library.FrameCount+" frames, "+parts.Count+" parts; original PNG pixels retained.");
        }
        static int MaxHeight(Region[] regions){int max=0;foreach(var r in regions)max=Math.Max(max,r.h);return max;}
        static List<Vector2> CrossSection(Mesh mesh,float height)
        {
            var bands=new List<Vector2>();var v=mesh.vertices;
            // Import geometry consists of four-vertex horizontal strips.
            for(int i=0;i<v.Length;i+=4)
                if(v[i].y>=height-.0001f&&v[i+2].y<=height+.0001f)
                    bands.Add(new Vector2(Mathf.Min(v[i].x,v[i+3].x),Mathf.Max(v[i+1].x,v[i+2].x)));
            bands.Sort((a,b)=>a.x.CompareTo(b.x));var merged=new List<Vector2>();
            foreach(var b in bands)
            {
                if(merged.Count==0||b.x>merged[merged.Count-1].y+.006f)merged.Add(b);
                else{var prior=merged[merged.Count-1];prior.y=Mathf.Max(prior.y,b.y);merged[merged.Count-1]=prior;}
            }
            return merged;
        }
        static void JoinThighs(Mesh legs,Mesh torso,Texture2D sourceTexture)
        {
            var source=CrossSection(legs,HipJoin);var target=CrossSection(torso,HipJoin+.008f);
            var original=legs.vertices;var uv=legs.uv;
            bool TrouserAt(float x,float height)
            {
                for(int i=0;i<original.Length;i+=4)
                {
                    if(original[i].y<height||original[i+2].y>height||original[i].x>x||original[i+1].x<x)continue;
                    float t=Mathf.InverseLerp(original[i].x,original[i+1].x,x);
                    var coord=Vector2.Lerp(uv[i],uv[i+1],t);var c=sourceTexture.GetPixelBilinear(coord.x,coord.y);
                    return Mathf.Max(c.r,Mathf.Max(c.g,c.b))<.58f;
                }
                return false;
            }
            source.RemoveAll(b=>!TrouserAt((b.x+b.y)*.5f,HipJoin)); // Do not align the pale tail as a third leg.
            if(source.Count==0||target.Count==0)throw new Exception("Missing thigh seam: "+legs.name);
            bool pairs=source.Count==target.Count;var vertices=legs.vertices;
            var sourceSpan=new Vector2(source[0].x,source[source.Count-1].y);
            var targetSpan=new Vector2(target[0].x,target[target.Count-1].y);
            for(int i=0;i<vertices.Length;i++)
            {
                var v=vertices[i];if(v.y<=.28f)continue;
                Vector2 from=sourceSpan,to=targetSpan;
                if(pairs||source.Count>target.Count)
                {
                    int nearest=0;float distance=float.PositiveInfinity;
                    for(int j=0;j<source.Count;j++){float d=Mathf.Abs(v.x-Mathf.Clamp(v.x,source[j].x,source[j].y));if(d<distance){distance=d;nearest=j;}}
                    from=source[nearest];
                    if(pairs)to=target[nearest];
                    else
                    {
                        float width=(targetSpan.y-targetSpan.x)/source.Count;
                        to=new Vector2(targetSpan.x+nearest*width+.003f,targetSpan.x+(nearest+1)*width-.003f);
                    }
                }
                float clamped=Mathf.Clamp(v.x,from.x,from.y);
                float fraction=(clamped-from.x)/Mathf.Max(.001f,from.y-from.x);
                // Tail and wide-stride vertices outside a thigh move with its edge; they
                // must not inherit the scale of a narrow seam and shoot out into spikes.
                float aligned=Mathf.Lerp(to.x-.004f,to.y+.004f,fraction)+(v.x-clamped);
                v.x=Mathf.Lerp(v.x,aligned,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,HipJoin,v.y)));vertices[i]=v;
            }
            legs.vertices=vertices;legs.RecalculateBounds();EditorUtility.SetDirty(legs);
            // Check coverage across the complete join, including both thighs when separated.
            var joined=CrossSection(legs,HipJoin);
            foreach(var hip in target)
            {
                float coverage=0;
                foreach(var band in joined)coverage+=Mathf.Max(0,Mathf.Min(band.y,hip.y)-Mathf.Max(band.x,hip.x));
                if(coverage<(hip.y-hip.x)*.8f)throw new Exception("Detached thigh after import: "+legs.name+" hip="+hip.ToString("F4")+" coverage="+coverage);
            }
        }
        static Texture2D Texture(string path)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new Exception("Missing character sheet "+path);
            if(!importer.isReadable||importer.textureCompression!=TextureImporterCompression.Uncompressed||importer.maxTextureSize!=2048||importer.filterMode!=FilterMode.Point)
            {
                importer.textureType=TextureImporterType.Default;importer.isReadable=true;importer.mipmapEnabled=false;
                importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Material(string id,Texture2D texture)
        {
            string path=Root+"/Materials/"+id+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/ForestCharacter.shader");
            if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}else mat.shader=shader;
            mat.mainTexture=texture;mat.SetColor("_Tint",Color.white);EditorUtility.SetDirty(mat);return mat;
        }
        static Mesh Geometry(Texture2D texture,Region r,float scale,string id,float min=float.NegativeInfinity,float max=float.PositiveInfinity,bool grey=false)
        {
            var pixels=texture.GetPixels32();int w=r.w,h=r.h;
            Color32 Pixel(int x,int y)=>pixels[(texture.height-1-r.y-y)*texture.width+r.x+x];
            bool Background(Color32 p)
            {
                int low=Math.Min(p.r,Math.Min(p.g,p.b)),high=Math.Max(p.r,Math.Max(p.g,p.b));
                return p.a<40||(grey?low>120&&high-low<16:low>180&&high-low<28);
            }
            // Exterior flood protects the pale fur enclosed by the dark outline.
            var outside=new bool[w*h];var queue=new Queue<int>();
            void Seed(int x,int y){int n=y*w+x;if(!outside[n]&&Background(Pixel(x,y))){outside[n]=true;queue.Enqueue(n);}}
            for(int x=0;x<w;x++){Seed(x,0);Seed(x,h-1);}for(int y=0;y<h;y++){Seed(0,y);Seed(w-1,y);}
            while(queue.Count>0){int n=queue.Dequeue(),x=n%w,y=n/w;if(x>0)Seed(x-1,y);if(x+1<w)Seed(x+1,y);if(y>0)Seed(x,y-1);if(y+1<h)Seed(x,y+1);}
            // Closed negative space between legs/arms also uses the paper color, never ivory fur.
            var corner=Pixel(0,0);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                var p=Pixel(x,y);
                if(Math.Abs(p.r-corner.r)<5&&Math.Abs(p.g-corner.g)<5&&Math.Abs(p.b-corner.b)<5)Seed(x,y);
            }
            while(queue.Count>0){int n=queue.Dequeue(),x=n%w,y=n/w;if(x>0)Seed(x-1,y);if(x+1<w)Seed(x+1,y);if(y>0)Seed(x,y-1);if(y+1<h)Seed(x,y+1);}
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            for(int y=0;y<h;y+=2)
            {
                int start=-1;
                for(int x=0;x<=w;x++)
                {
                    float top=(r.anchorY-r.y-y)*scale,bottom=(r.anchorY-r.y-Math.Min(h,y+2))*scale;
                    bool solid=x<w&&!outside[y*w+x]&&top>min&&bottom<max;
                    if(solid&&start<0)start=x;
                    if(!solid&&start>=0){Quad(start,y,x,Math.Min(h,y+2));start=-1;}
                }
            }
            void Quad(int x0,float y0,int x1,float y1)
            {
                // Clip the strip itself, not just its first sample row, so differing source
                // pixel densities cannot leave an empty horizontal line at the join.
                y0=Mathf.Max(y0,r.anchorY-r.y-max/scale);y1=Mathf.Min(y1,r.anchorY-r.y-min/scale);
                int n=vertices.Count;
                foreach(var p in new[]{new Vector2(x0,y0),new Vector2(x1,y0),new Vector2(x1,y1),new Vector2(x0,y1)})
                {vertices.Add(new Vector3((r.x+p.x-r.anchorX)*scale,(r.anchorY-r.y-p.y)*scale,0));uv.Add(new Vector2((r.x+p.x)/texture.width,1-(r.y+p.y)/texture.height));}
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            if(vertices.Count==0)throw new Exception("Empty character geometry "+id);
            var path=Root+"/Meshes/"+id+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
            mesh.name="Courier "+id;mesh.indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);return mesh;
        }
    }
}
