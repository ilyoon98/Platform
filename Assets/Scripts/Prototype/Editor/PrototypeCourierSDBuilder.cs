using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ForestGunPrototype.Editor
{
    // Deterministic atlas extraction/registration; source artwork stays unchanged.
    public static class PrototypeCourierSDBuilder
    {
        const string Root="Assets/ForestCourierArt/CourierSDV01/";
        const string Source="Docs/Art/CourierSDV01/Source/";
        const string Log="Logs/CourierSD/";
        [Serializable] sealed class Manifest { public PrototypeCourierRigArt.Item[] items; public PrototypeCourierRigArt.Clip[] clips; }
        sealed class Sheet
        {
            public Texture2D texture; public Color32[] pixels; public int width,height;
            public Sheet(string path){texture=new Texture2D(2,2,TextureFormat.RGBA32,false);if(!texture.LoadImage(File.ReadAllBytes(path)))throw new Exception(path);width=texture.width;height=texture.height;pixels=texture.GetPixels32();}
            public Color32 At(int x,int y)=>pixels[(height-1-y)*width+x];
            public RectInt Bounds(RectInt cell)
            {
                int l=cell.xMax,t=cell.yMax,r=-1,b=-1;
                for(int y=cell.y;y<cell.yMax;y++)for(int x=cell.x;x<cell.xMax;x++)if(At(x,y).a>=240){l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);}
                if(r<l)throw new Exception("Empty sprite cell");return new RectInt(l,t,r-l+1,b-t+1);
            }
            public Vector2 Scarf(RectInt cell)
            {
                double xSum=0,ySum=0;int count=0;
                for(int y=cell.y;y<cell.yMax;y++)for(int x=cell.x;x<cell.xMax;x++)
                {var c=At(x,y);if(c.a>=240&&c.r>100&&c.r>c.g*1.85f&&c.g>30&&c.b<90){xSum+=x;ySum+=y;count++;}}
                if(count<20)throw new Exception("Cannot locate scarf registration");return new Vector2((float)(xSum/count),(float)(ySum/count));
            }
        }
        static PrototypeCourierRigArt.Anchor A(string id,Vector2 point)=>new PrototypeCourierRigArt.Anchor{id=id,point=point};
        static RectInt Cell(Sheet s,int cols,int rows,int index)
        {int x=index%cols,y=index/cols;return new RectInt(x*s.width/cols,y*s.height/rows,(x+1)*s.width/cols-x*s.width/cols,(y+1)*s.height/rows-y*s.height/rows);}
        static void Export(Sheet s,RectInt source,float scale,Vector2 offset,int width,int height,string path)
        {
            var pixels=new Color32[width*height];int solid=0;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int sx=Mathf.FloorToInt((x-offset.x)/scale),sy=Mathf.FloorToInt((y-offset.y)/scale);
                if(!source.Contains(new Vector2Int(sx,sy)))continue;var c=s.At(sx,sy);if(c.a<240)continue;
                c.a=255;pixels[(height-1-y)*width+x]=c;solid++;
            }
            if(solid<50)throw new Exception("Empty export: "+path);
            // No opaque pixels may be clipped by the export canvas.
            for(int x=0;x<width;x++)if(pixels[x].a!=0||pixels[(height-1)*width+x].a!=0)throw new Exception("Vertical clipping: "+path);
            for(int y=0;y<height;y++)if(pixels[y*width].a!=0||pixels[y*width+width-1].a!=0)throw new Exception("Horizontal clipping: "+path);
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);tex.SetPixels32(pixels);tex.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
        }
        static void Bodies(string name,int cols,int rows,float fps,List<PrototypeCourierRigArt.Item> items,List<PrototypeCourierRigArt.Clip> clips,bool fullBody=false)
        {
            int count=cols*rows;var s=new Sheet(Source+name+"-"+count.ToString("00")+".png");var boxes=new RectInt[count];var scarves=new Vector2[count];var cells=new RectInt[count];
            for(int i=0;i<count;i++)
            {
                cells[i]=Cell(s,cols,rows,i);
                if(name=="death"){int top=i<3?0:600,bottom=i<3?600:s.height;cells[i]=new RectInt(i%3*s.width/3,top,s.width/3,bottom-top);}
                if(name=="slide"){int[] edges={0,500,1110,1720,2172};cells[i]=new RectInt(edges[i]*s.width/2172,0,(edges[i+1]-edges[i])*s.width/2172,s.height);}
                boxes[i]=s.Bounds(cells[i]);scarves[i]=s.Scarf(cells[i]);
            }
            // One uniform scale for the whole clip. Never stretch or normalize individual crouched/airborne poses.
            float scale=190f/(scarves[0].y-boxes[0].y);var baselines=new int[rows];
            for(int i=0;i<count;i++)baselines[i/cols]=Math.Max(baselines[i/cols],boxes[i].yMax);
            float left=float.PositiveInfinity,right=float.NegativeInfinity;
            for(int i=0;i<count;i++)
            {
                float center=name=="death"?cells[i].x+cells[i].width*.5f:scarves[i].x;
                left=Mathf.Min(left,(boxes[i].x-center)*scale);right=Mathf.Max(right,(boxes[i].xMax-center)*scale);
            }
            if(right-left>560)throw new Exception("Clip is wider than export canvas: "+name);
            float registrationX=Mathf.Clamp(name=="death"?288:296,8-left,568-right);
            var ids=new string[count];
            for(int i=0;i<count;i++)
            {
                string id="sd_"+name+"_"+(i+1).ToString("00"),file="Bodies/"+name+"/"+id+".png";ids[i]=id;
                var offset=new Vector2(registrationX-(name=="death"?cells[i].x+cells[i].width*.5f:scarves[i].x)*scale,530-baselines[i/cols]*scale);
                Export(s,cells[i],scale,offset,576,576,Root+file);
                Vector2 scarf=scarves[i]*scale+offset;
                var anchors=fullBody?new[]{A("root",new Vector2(288,530))}:new[]{A("root",new Vector2(288,scarf.y+85)),A("shoulderNear",new Vector2(scarf.x-47,scarf.y+8)),A("shoulderFar",new Vector2(scarf.x+24,scarf.y+8))};
                items.Add(new PrototypeCourierRigArt.Item{id=id,file=file,anchors=anchors});
            }
            clips.Add(new PrototypeCourierRigArt.Clip{id=name,fps=fps,loop=name=="idle"||name=="run"||name=="walk"||name=="crouch-walk",origin=new Vector2(288,530),frames=ids});UnityEngine.Object.DestroyImmediate(s.texture);
        }
        static void Weapons(List<PrototypeCourierRigArt.Item> items)
        {
            var s=new Sheet(Source+"weapons-04.png");string[] ids={"pistol","smg","shotgun","sniper"};int[] edges={0,476,822,1110,1536};float[] widths={110,155,205,235};
            // Anchors measured on the new side-view source drawings, normalized to each opaque crop.
            Vector2[] grips={new Vector2(.24f,.56f),new Vector2(.38f,.65f),new Vector2(.25f,.65f),new Vector2(.30f,.73f)};
            Vector2[] supports={new Vector2(.28f,.58f),new Vector2(.64f,.47f),new Vector2(.67f,.47f),new Vector2(.57f,.59f)};
            Vector2[] muzzles={new Vector2(.98f,.22f),new Vector2(.99f,.32f),new Vector2(.99f,.18f),new Vector2(.99f,.39f)};
            for(int i=0;i<4;i++)
            {
                var box=s.Bounds(new RectInt(0,edges[i]*s.height/1536,s.width,(edges[i+1]-edges[i])*s.height/1536));float scale=widths[i]/box.width;
                int w=Mathf.CeilToInt(box.width*scale)+16,h=Mathf.CeilToInt(box.height*scale)+16;string file="Weapons/"+ids[i]+".png";
                Export(s,box,scale,new Vector2(8-box.x*scale,8-box.y*scale),w,h,Root+file);
                Vector2 Point(Vector2 normalized)=>new Vector2(8+normalized.x*box.width*scale,8+normalized.y*box.height*scale);
                items.Add(new PrototypeCourierRigArt.Item{id=ids[i],file=file,anchors=new[]{A("grip",Point(grips[i])),A("supportGrip",Point(supports[i])),A("muzzle",Point(muzzles[i])),A("eject",Point(new Vector2(i==0?.54f:.49f,i==3?.4f:.26f)))}});
            }
            UnityEngine.Object.DestroyImmediate(s.texture);
            s=new Sheet(Source+"combat-fx-08.png");string[] fx={"flash_pistol","flash_smg","flash_shotgun","flash_sniper","case","mag_pistol","mag_smg","mag_sniper"};float[] sizes={62,60,92,100,16,22,32,24};
            for(int i=0;i<8;i++)
            {
                var box=s.Bounds(Cell(s,4,2,i));float scale=sizes[i]/(i<5?box.width:box.height);int w=Mathf.CeilToInt(box.width*scale)+16,h=Mathf.CeilToInt(box.height*scale)+16;string file="FX/"+fx[i]+".png";
                Export(s,box,scale,new Vector2(8-box.x*scale,8-box.y*scale),w,h,Root+file);
                items.Add(new PrototypeCourierRigArt.Item{id=fx[i],file=file,anchors=new[]{A("origin",new Vector2(i<4?8:w*.5f,h*.5f))}});
            }
            UnityEngine.Object.DestroyImmediate(s.texture);
        }
        static void Parts(List<PrototypeCourierRigArt.Item> items)
        {
            var s=new Sheet(Source+"parts-07.png");string[] ids={"upper_near","upper_far","fore_near","fore_far","hand_pistol","hand_support","hand_melee"};
            for(int i=0;i<ids.Length;i++)
            {
                var box=s.Bounds(Cell(s,4,2,i));float scale=(i<4?76f:38f)/box.width;
                int w=Mathf.CeilToInt(box.width*scale)+16,h=Mathf.CeilToInt(box.height*scale)+16;
                string file="Parts/"+ids[i]+".png";Export(s,box,scale,new Vector2(8-box.x*scale,8-box.y*scale),w,h,Root+file);
                Vector2 left=new Vector2(i<4?22:13,h*.5f),right=new Vector2(i<4?68:32,h*.5f);
                items.Add(new PrototypeCourierRigArt.Item{id=ids[i],file=file,anchors=new[]{A(i<2?"shoulder":i<4?"elbow":"wrist",left),A(i<2?"elbow":i<4?"wrist":"grip",right)}});
            }
            UnityEngine.Object.DestroyImmediate(s.texture);
        }
        [MenuItem("Forest Courier/Prepare SD courier")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Log);var items=new List<PrototypeCourierRigArt.Item>();var clips=new List<PrototypeCourierRigArt.Clip>();
            Bodies("idle",4,1,6,items,clips);Bodies("run",4,2,12,items,clips);Bodies("jump",3,2,10,items,clips);Parts(items);
            Bodies("walk",3,2,8,items,clips);Bodies("hit",4,1,12,items,clips);Bodies("crouch-walk",3,2,8,items,clips);Bodies("slide",4,1,9,items,clips);
            Bodies("melee",4,1,12,items,clips,true);Bodies("death",3,2,8,items,clips,true);
            clips.Add(new PrototypeCourierRigArt.Clip{id="crouch",fps=1,loop=true,origin=new Vector2(288,530),frames=new[]{"sd_crouch-walk_03"}});Weapons(items);
            var manifest=new Manifest{items=items.ToArray(),clips=clips.ToArray()};File.WriteAllText(Root+"manifest.json",JsonUtility.ToJson(manifest,true));AssetDatabase.Refresh();
            const string path="Assets/Resources/ForestCourierRigSD.asset";var art=AssetDatabase.LoadAssetAtPath<PrototypeCourierRigArt>(path);
            if(art==null){art=ScriptableObject.CreateInstance<PrototypeCourierRigArt>();AssetDatabase.CreateAsset(art,path);}art.items=manifest.items;art.clips=manifest.clips;
            foreach(var item in art.items)
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(Root+item.file);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(0,1);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.spritePixelsPerUnit=PrototypeCourierRigArt.PixelsPerUnit;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Point;importer.maxTextureSize=1024;importer.SaveAndReimport();
                item.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+item.file);if(item.sprite==null)throw new Exception(item.file);
            }
            var previous=AssetDatabase.LoadAssetAtPath<PrototypeCourierRigArt>("Assets/Resources/ForestCourierRigV09.asset");art.partMaterial=previous.partMaterial;art.compositeMaterial=previous.compositeMaterial;
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();Validate(art);
        }
        static void Validate(PrototypeCourierRigArt art)
        {
            int count=0;float maxError=0;
            foreach(var clip in art.clips)foreach(var id in clip.frames)foreach(string gun in new[]{"pistol","shotgun","smg","sniper"})for(int degrees=-90;degrees<=90;degrees++)
            {
                var body=art.Find(id);if(!Array.Exists(body.anchors,a=>a.id=="shoulderNear"))continue;
                if(!PrototypeCourierRigSolver.Solve(art,body,art.Find(gun),degrees*Mathf.Deg2Rad,out var pose,1,clip.origin))throw new Exception("SD unreachable: "+id+" "+gun+" "+degrees);
                void Bone(string part,Vector2 start,Vector2 end,string a,string b){var item=art.Find(part);maxError=Mathf.Max(maxError,Mathf.Abs(Vector2.Distance(start,end)-Vector2.Distance(item.At(a),item.At(b))));}
                Bone("upper_near",body.At("shoulderNear"),pose.nearElbow,"shoulder","elbow");Bone("fore_near",pose.nearElbow,pose.nearWrist,"elbow","wrist");Bone("upper_far",body.At("shoulderFar"),pose.farElbow,"shoulder","elbow");Bone("fore_far",pose.farElbow,pose.farWrist,"elbow","wrist");count++;
            }
            if(maxError>.001f)throw new Exception("SD limb length error: "+maxError);File.WriteAllText(Log+"rig-validation.txt","PASS: "+count+" body/weapon/angle combinations.\nMaximum bone length error: "+maxError+" source pixels.\n"+art.items.Length+" imported sprites; all body exports 576x576, alpha 0/255, clipping checks passed.\n");
        }
        [MenuItem("Forest Courier/Build SD courier preview")]
        public static void Build()
        {
            Prepare();Directory.CreateDirectory("Builds/ForestCourier/SD");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/SampleScene.unity"},locationPathName="Builds/ForestCourier/SD/ForestCourier.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            File.WriteAllText(Log+"build-result.txt",report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("SD build failed");
        }
    }
}
