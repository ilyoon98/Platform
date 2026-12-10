using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestGunPrototype.Editor
{
    public static class PrototypeSporeMistBuilder
    {
        const string Root="Assets/ForestCourierArt/SporeMistV01";
        [MenuItem("Forest Courier/Prepare pixel spore mist")]
        public static void Prepare()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline;
            if(pipeline==null||!pipeline.GetType().FullName.Contains("Universal"))throw new Exception("Pixel mist requires URP.");
            Directory.CreateDirectory(Root);File.Copy("Docs/Art/SporeMistV01/mist-08.png",Root+"/mist-08.png",true);AssetDatabase.Refresh();
            var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"/mist-08.png");
            importer.textureType=TextureImporterType.Default;importer.isReadable=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
            importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;
            importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/mist-08.png");var pixels=tex.GetPixels32();
            int cw=tex.width/4,ch=tex.height/2;
            // Analyze the source only. A common envelope keeps expansion and loop scale fixed.
            int minX=cw,maxX=0,maxHeight=0;var rowMin=new[]{ch,ch};var rowMax=new[]{0,0};
            for(int row=0;row<2;row++)for(int col=0;col<4;col++)
                for(int y=0;y<ch;y++)for(int x=0;x<cw;x++)
                    if(pixels[((1-row)*ch+y)*tex.width+col*cw+x].a>=240)
                    {minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);rowMin[row]=Math.Min(rowMin[row],y);rowMax[row]=Math.Max(rowMax[row],y);}
            for(int row=0;row<2;row++)maxHeight=Math.Max(maxHeight,rowMax[row]-rowMin[row]+1);
            if(maxHeight<=1||maxX<=minX)throw new Exception("Mist source has no opaque frames");
            string materialPath=Root+"/mist.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/ForestSporeMist.shader"));AssetDatabase.CreateAsset(material,materialPath);}
            material.mainTexture=tex;EditorUtility.SetDirty(material);
            string assetPath="Assets/Resources/ForestSporeMist.asset";var art=AssetDatabase.LoadAssetAtPath<PrototypeSporeArt>(assetPath);
            if(art==null){art=ScriptableObject.CreateInstance<PrototypeSporeArt>();AssetDatabase.CreateAsset(art,assetPath);}
            var clip=new PrototypeSporeArt.Clip{id="mist",fps=8,material=material,frames=new Mesh[8]};
            for(int f=0;f<8;f++)
            {
                int row=f/4,col=f%4;float cy=(rowMin[row]+rowMax[row]+1)*.5f;
                var origin=new Vector2((col*cw+minX)/(float)tex.width,((1-row)*ch+cy-maxHeight*.5f)/tex.height);
                var extent=new Vector2((maxX-minX+1)/(float)tex.width,maxHeight/(float)tex.height);
                string path=Root+"/mist-"+f+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
                // Preserve the existing 2 x 1.1 gameplay envelope in the central 36 rows.
                float halfHeight=PrototypeSporeMistVisual.Footprint.y*64/36*.5f;
                mesh.vertices=new[]{new Vector3(-1,-halfHeight),new Vector3(-1,halfHeight),new Vector3(1,halfHeight),new Vector3(1,-halfHeight)};
                mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
                mesh.uv2=new[]{origin,origin,origin,origin};mesh.uv3=new[]{extent,extent,extent,extent};
                mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);clip.frames[f]=mesh;
            }
            art.clips=new[]{clip};EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();
            Debug.Log("Pixel mist imported: 8 frames; fixed 64x64 sampling, 64x36 active band, original PNG preserved.");
        }
    }
}
