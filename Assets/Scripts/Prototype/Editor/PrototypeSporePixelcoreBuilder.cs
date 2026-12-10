using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForestGunPrototype.Editor
{
    // Input is pixelcore's procedural figure display list, not raster art.
    public static class PrototypeSporePixelcoreBuilder
    {
        const string Root="Assets/ForestCourierArt/SporeMushroomV02";
        [Serializable] sealed class RectData{public int x,y,w,h,color;}
        [Serializable] sealed class FrameData{public RectData[] rects;}
        [Serializable] sealed class ClipData{public string id;public float fps;public FrameData[] frames;}
        [Serializable] sealed class Geometry{public float pixelSize;public ClipData[] clips;}
        [MenuItem("Forest Courier/Prepare pixelcore mushroom")]
        public static void Prepare()
        {
            var data=JsonUtility.FromJson<Geometry>(File.ReadAllText("Docs/Art/SporeMushroomV02/geometry.json"));
            if(data.clips.Length!=6||data.pixelSize<=0)throw new Exception("Invalid pixelcore geometry");
            Directory.CreateDirectory(Root);AssetDatabase.Refresh();
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/ForestSporePixelcore.shader");
            string materialPath=Root+"/figure.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}
            const string artPath="Assets/Resources/ForestSporeMushroomPixelcore.asset";
            var art=AssetDatabase.LoadAssetAtPath<PrototypeSporeArt>(artPath);
            if(art==null){art=ScriptableObject.CreateInstance<PrototypeSporeArt>();AssetDatabase.CreateAsset(art,artPath);}
            var clips=new List<PrototypeSporeArt.Clip>();
            foreach(var source in data.clips)
            {
                var clip=new PrototypeSporeArt.Clip{id=source.id,fps=source.fps,material=material,frames=new Mesh[source.frames.Length]};
                for(int f=0;f<source.frames.Length;f++)
                {
                    var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
                    foreach(var r in source.frames[f].rects)
                    {
                        if(r.x< -16||r.x+r.w>16||r.y< -31||r.y+r.h>1)throw new Exception("Pixelcore pose exceeds 32px canvas");
                        int n=vertices.Count;float x=r.x*data.pixelSize,y=(1-r.y)*data.pixelSize,w=r.w*data.pixelSize,h=r.h*data.pixelSize;
                        vertices.Add(new Vector3(x,y));vertices.Add(new Vector3(x+w,y));vertices.Add(new Vector3(x+w,y-h));vertices.Add(new Vector3(x,y-h));
                        var color=new Color(((r.color>>16)&255)/255f,((r.color>>8)&255)/255f,(r.color&255)/255f,1);
                        if(QualitySettings.activeColorSpace==ColorSpace.Linear)color=color.linear;
                        for(int k=0;k<4;k++)colors.Add(color);
                        triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                    }
                    string path=Root+"/"+source.id+"-"+f+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
                    mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);clip.frames[f]=mesh;
                }
                clips.Add(clip);
            }
            art.clips=clips.ToArray();art.proceduralPixelSize=data.pixelSize;EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            Debug.Log("Pixelcore mushroom imported: 28 geometry poses, 32x32 canvas, no sprite textures.");
            PrototypeSporeIdleBuilder.Prepare();
        }
    }
}
