using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestGunPrototype.Editor
{
    public static class PrototypeSporeArtBuilder
    {
        const string Root="Assets/ForestCourierArt/SporeMushroomV01";
        [MenuItem("Forest Courier/Prepare spore mushroom")]
        public static void Prepare()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline;
            if(pipeline==null||!pipeline.GetType().FullName.Contains("Universal"))throw new Exception("Spore material requires this project's URP pipeline.");
            Directory.CreateDirectory(Root+"/Source");Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory("Assets/Resources");
            var ids=new[]{"idle","walk","attack","jump","hit","death"};
            var files=new[]{"idle-04.png","walk-06.png","attack-06-v02.png","jump-04.png","hit-02.png","death-06.png"};
            var counts=new[]{4,6,6,4,2,6};var fps=new[]{5f,9f,10f,8f,10f,8f};
            for(int i=0;i<ids.Length;i++)File.Copy("Docs/Art/SporeMushroomV01/"+files[i],Root+"/Source/"+files[i],true);
            AssetDatabase.Refresh();
            const string path="Assets/Resources/ForestSporeMushroom.asset";
            var art=AssetDatabase.LoadAssetAtPath<PrototypeSporeArt>(path);
            if(art==null){art=ScriptableObject.CreateInstance<PrototypeSporeArt>();AssetDatabase.CreateAsset(art,path);}
            var clips=new List<PrototypeSporeArt.Clip>();var report=new List<string>();
            for(int i=0;i<ids.Length;i++)
            {
                string texturePath=Root+"/Source/"+files[i];var imp=(TextureImporter)AssetImporter.GetAtPath(texturePath);
                imp.textureType=TextureImporterType.Default;imp.isReadable=true;imp.mipmapEnabled=false;imp.npotScale=TextureImporterNPOTScale.None;
                imp.alphaIsTransparency=true;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=4096;imp.filterMode=FilterMode.Point;imp.wrapMode=TextureWrapMode.Clamp;imp.SaveAndReimport();
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);var regions=Regions(tex);
                if(regions.Count!=counts[i])throw new Exception(ids[i]+": expected "+counts[i]+" connected character silhouettes, got "+regions.Count);
                regions.Sort((a,b)=>{int rowA=counts[i]==6&&a.y>550?1:0,rowB=counts[i]==6&&b.y>550?1:0;return rowA==rowB?a.x.CompareTo(b.x):rowA.CompareTo(rowB);});
                // Each sheet is an enlarged sketch at a different scale. One scale per action
                // preserves its intentional squash/stretch; never resize each pose to equal height.
                float referenceHeight=ids[i]=="jump"?488:ids[i]=="attack"?regions[5].height:ids[i]=="hit"?regions[1].height:regions[0].height;
                float scale=1.2f/referenceHeight;
                string matPath=Root+"/Materials/"+ids[i]+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if(mat==null){mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/ForestSpore.shader"));AssetDatabase.CreateAsset(mat,matPath);}
                mat.mainTexture=tex;EditorUtility.SetDirty(mat);
                var clip=new PrototypeSporeArt.Clip{id=ids[i],fps=fps[i],material=mat,frames=new Mesh[counts[i]]};
                for(int f=0;f<regions.Count;f++)
                {
                    var r=regions[f];string meshPath=Root+"/Meshes/"+ids[i]+"-"+f+".asset";var m=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if(m==null){m=new Mesh();AssetDatabase.CreateAsset(m,meshPath);}else m.Clear();
                    // Anchor the body, not the asymmetric cap. Ground motion belongs to physics.
                    float anchorX=r.x+r.width*.62f,anchorY=r.yMax;
                    float left=(r.x-anchorX)*scale,right=(r.xMax-anchorX)*scale,top=(anchorY-r.y)*scale;
                    m.vertices=new[]{new Vector3(left,0),new Vector3(left,top),new Vector3(right,top),new Vector3(right,0)};
                    float u0=(float)r.x/tex.width,u1=(float)r.xMax/tex.width,v0=1f-(float)r.yMax/tex.height,v1=1f-(float)r.y/tex.height;
                    m.uv=new[]{new Vector2(u0,v0),new Vector2(u0,v1),new Vector2(u1,v1),new Vector2(u1,v0)};
                    m.triangles=new[]{0,1,2,0,2,3};m.RecalculateBounds();EditorUtility.SetDirty(m);clip.frames[f]=m;
                    report.Add(ids[i]+" "+f+" source="+r+" height="+top.ToString("F3"));
                }
                clips.Add(clip);
            }
            art.clips=clips.ToArray();EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs/SporeMushroom");File.WriteAllLines("Logs/SporeMushroom/import.txt",report);
            Debug.Log("Spore mushroom imported: 28 frames, original PNGs preserved, Point filtered, alpha cutoff 0.94.");
        }
        // Analyze alpha only. Original PNG bytes and colors are never repainted or resampled.
        static List<RectInt> Regions(Texture2D tex)
        {
            int w=tex.width,h=tex.height;var p=tex.GetPixels32();var seen=new bool[p.Length];var queue=new Queue<int>();var result=new List<RectInt>();
            for(int first=0;first<p.Length;first++)
            {
                if(seen[first]||p[first].a<240)continue;
                int minX=w,minY=h,maxX=0,maxY=0,count=0;queue.Enqueue(first);seen[first]=true;
                while(queue.Count>0)
                {
                    int n=queue.Dequeue(),x=n%w,y=n/w;count++;minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
                    void Add(int next){if(!seen[next]&&p[next].a>=240){seen[next]=true;queue.Enqueue(next);}}
                    if(x>0)Add(n-1);if(x<w-1)Add(n+1);if(y>0)Add(n-w);if(y<h-1)Add(n+w);
                }
                if(count>10000)result.Add(new RectInt(minX,h-1-maxY,maxX-minX+1,maxY-minY+1));
            }
            return result;
        }
        [MenuItem("Forest Courier/Build spore mushroom preview")]
        public static void Build()
        {
            PrototypeSporePixelcoreBuilder.Prepare();PrototypeSporeMistBuilder.Prepare();PrototypeSporeProjectileBuilder.Prepare();Directory.CreateDirectory("Builds/SporeMushroom");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/SampleScene.unity"},locationPathName="Builds/SporeMushroom/ForestCourier.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            File.WriteAllText("Logs/SporeMushroom/build-result.txt",report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Spore preview build failed");
        }
    }
}
