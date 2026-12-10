using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForestGunPrototype.Editor
{
    // Import the approved preview without regenerating or deforming its artwork.
    public static class PrototypeSporeIdleBuilder
    {
        const string Root="Assets/ForestCourierArt/SporeMushroomV03";
        [MenuItem("Forest Courier/Apply approved mushroom animations")]
        public static void Prepare()
        {
            ImportClip("idle","IdleOutlineReview",new[]{.22f,.10f,.16f,.08f,.15f,.09f,.10f,.16f});
            ImportClip("walk","WalkReview",new[]{.09f,.09f,.09f,.09f,.09f,.09f});
            ImportClip("attack","AttackReview",new[]{.22f,.16f,.20f,.07f,.10f,.12f,.30f});
            ImportClip("jump","JumpReview",new[]{.08f,.18f,.18f,.14f});
            ImportClip("hit","HitBounceReview",new[]{.05f,.07f,.09f,.07f,.06f,.08f});
            ImportClip("death","DeathClatterReview",new[]{.07f,.10f,.12f,.09f,.06f,.06f,.07f,.25f});
        }
        static void ImportClip(string id,string review,float[] durations)
        {
            string source="Docs/Art/SporeMushroomV03/"+review;
            var art=AssetDatabase.LoadAssetAtPath<PrototypeSporeArt>("Assets/Resources/ForestSporeMushroomPixelcore.asset");
            if(art==null)throw new Exception("Prepare pixelcore mushroom before importing approved idle.");
            var idle=art.Find(id);
            if(idle==null)throw new Exception("Mushroom clip missing: "+id);
            Directory.CreateDirectory(Root+"/Source");
            for(int i=0;i<durations.Length;i++)File.Copy(source+"/fullframe/"+id+"_"+i.ToString("00")+".png",Root+"/Source/"+id+"_"+i.ToString("00")+".png",true);
            AssetDatabase.Refresh();
            // Use the exact shared palette from the approved GIF, including its padding.
            var gif=File.ReadAllBytes(source+"/preview.gif");
            if((gif[10]&128)==0)throw new Exception("Approved GIF has no global palette.");
            int count=1<<((gif[10]&7)+1);var palette=new Color32[count];
            for(int i=0;i<count;i++)palette[i]=new Color32(gif[13+i*3],gif[14+i*3],gif[15+i*3],255);
            var frames=new Mesh[durations.Length];float pixel=art.proceduralPixelSize;
            if(pixel<=0)throw new Exception("Mushroom pixel scale missing.");
            for(int f=0;f<frames.Length;f++)
            {
                string sourcePath=Root+"/Source/"+id+"_"+f.ToString("00")+".png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(sourcePath);
                importer.textureType=TextureImporterType.Default;importer.mipmapEnabled=false;
                importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;importer.SaveAndReimport();
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                try
                {
                    if(!texture.LoadImage(File.ReadAllBytes(sourcePath))||texture.width!=32||texture.height!=32)throw new Exception("Frame must be 32x32: "+sourcePath);
                    var pixels=texture.GetPixels32();var vertices=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();
                    for(int y=0;y<32;y++)for(int x=0;x<32;x++)
                    {
                        var c=pixels[y*32+x];if(c.a<128)continue;
                        int best=0,distance=int.MaxValue;
                        for(int i=0;i<palette.Length;i++)
                        {
                            int r=c.r-palette[i].r,g=c.g-palette[i].g,b=c.b-palette[i].b,d=r*r+g*g+b*b;
                            if(d<distance){distance=d;best=i;}
                        }
                        Color color=palette[best];if(QualitySettings.activeColorSpace==ColorSpace.Linear)color=color.linear;
                        // Fixed canvas anchor: x16, bottom edge of logical row30. Never fit each pose.
                        float left=(x-16)*pixel,bottom=(y-1)*pixel;int n=vertices.Count;
                        vertices.Add(new Vector3(left,bottom));vertices.Add(new Vector3(left+pixel,bottom));
                        vertices.Add(new Vector3(left+pixel,bottom+pixel));vertices.Add(new Vector3(left,bottom+pixel));
                        for(int k=0;k<4;k++)colors.Add(color);
                        indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                    }
                    string path=Root+"/"+id+"-"+f+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
                    mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);frames[f]=mesh;
                }
                finally {UnityEngine.Object.DestroyImmediate(texture);}
            }
            float total=0;foreach(float duration in durations)total+=duration;
            idle.frames=frames;idle.frameDurations=(float[])durations.Clone();idle.fps=frames.Length/total;
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            // Validate timing boundaries at midpoints and wrap, plus unchanged baseline.
            float time=0;
            for(int i=0;i<frames.Length;i++)
            {
                if(idle.FrameAt(time+durations[i]*.5f)!=i)throw new Exception(id+" timing mismatch at "+i);
                bool airborne=(id=="hit"||id=="death")&&i>=1&&i<=3;
                if(airborne?frames[i].bounds.min.y<=0:Mathf.Abs(frames[i].bounds.min.y)>.0001f)
                    throw new Exception(id+" ground/air registration mismatch at "+i);
                time+=durations[i];
            }
            if(idle.FrameAt(time+.001f)!=0)throw new Exception(id+" loop does not return to first frame.");
            if(idle.FrameAt(time+1,false)!=frames.Length-1)throw new Exception(id+" one-shot does not hold its last frame.");
            Debug.Log("Approved mushroom "+id+" applied: "+frames.Length+" frames, 32x32; palette matched; fixed ground anchor.");
        }
    }
}
