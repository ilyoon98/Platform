using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForestGunPrototype.Editor
{
    public static class PrototypeSporeProjectileBuilder
    {
        const string Root="Assets/ForestCourierArt/SporeProjectileV01";
        [MenuItem("Forest Courier/Prepare spore projectile")]
        public static void Prepare()
        {
            var mushroom=AssetDatabase.LoadAssetAtPath<PrototypeSporeArt>("Assets/Resources/ForestSporeMushroomPixelcore.asset");
            if(mushroom==null)throw new Exception("Prepare mushroom art first.");
            Directory.CreateDirectory(Root+"/Source");AssetDatabase.Refresh();
            const string artPath="Assets/Resources/ForestSporeProjectile.asset";
            var art=AssetDatabase.LoadAssetAtPath<PrototypeSporeArt>(artPath);
            if(art==null){art=ScriptableObject.CreateInstance<PrototypeSporeArt>();AssetDatabase.CreateAsset(art,artPath);}
            var clips=new List<PrototypeSporeArt.Clip>();float pixel=mushroom.proceduralPixelSize;
            foreach(string id in new[]{"flight","impact"})
            {
                int size=id=="flight"?8:16;
                var clip=new PrototypeSporeArt.Clip{id=id,fps=id=="flight"?100f/9:100f/7.75f,material=mushroom.Find("idle").material,frames=new Mesh[4],
                    frameDurations=id=="flight"?new[]{.09f,.09f,.09f,.09f}:new[]{.05f,.07f,.09f,.10f}};
                for(int f=0;f<4;f++)
                {
                    string filename=id+"_"+f.ToString("00")+".png",source=Root+"/Source/"+filename;
                    File.Copy("Docs/Art/SporeMushroomV03/ProjectileReview/"+id+"/frames/"+filename,source,true);
                    AssetDatabase.ImportAsset(source);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(source);importer.textureType=TextureImporterType.Default;
                    importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
                    importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
                    var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    try
                    {
                        if(!texture.LoadImage(File.ReadAllBytes(source))||texture.width!=size||texture.height!=size)throw new Exception("Invalid spore FX dimensions: "+source);
                        var pixels=texture.GetPixels32();var vertices=new List<Vector3>();var colors=new List<Color>();var indices=new List<int>();
                        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                        {
                            var c=pixels[y*size+x];if(c.a<128)continue;Color color=c;if(QualitySettings.activeColorSpace==ColorSpace.Linear)color=color.linear;
                            // Flight pivot is the gold core, not the changing tail. Hit origin is the fixed canvas center.
                            float left=(x-(id=="flight"?5:8))*pixel,bottom=(y-size*.5f)*pixel;int n=vertices.Count;
                            vertices.Add(new Vector3(left,bottom));vertices.Add(new Vector3(left+pixel,bottom));vertices.Add(new Vector3(left+pixel,bottom+pixel));vertices.Add(new Vector3(left,bottom+pixel));
                            for(int k=0;k<4;k++)colors.Add(color);indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                        }
                        string path=Root+"/"+id+"-"+f+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                        if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
                        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);clip.frames[f]=mesh;
                    }
                    finally {UnityEngine.Object.DestroyImmediate(texture);}
                }
                clips.Add(clip);
            }
            art.clips=clips.ToArray();art.proceduralPixelSize=pixel;EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            Debug.Log("Spore projectile imported: 8x8 flight 360ms loop, 16x16 impact 310ms one-shot; transparent original PNGs preserved.");
        }
    }
}
