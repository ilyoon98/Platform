using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForestGunPrototype.Editor
{
    public static class PrototypeCourierRigBuilder
    {
        [Serializable] sealed class Manifest { public PrototypeCourierRigArt.Item[] items;public PrototypeCourierRigArt.Clip[] clips; }
        [MenuItem("Forest Courier/Prepare V08 pilot")]
        public static void Prepare()
        {
            PrepareVersion("V08");
            if(File.Exists("Assets/ForestCourierArt/CourierV09/manifest.json"))PrepareVersion("V09");
        }
        static void PrepareVersion(string version)
        {
            string root="Assets/ForestCourierArt/Courier"+version+"/";
            AssetDatabase.Refresh();var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(root+"manifest.json"));
            string path="Assets/Resources/ForestCourierRig"+version+".asset";
            var art=AssetDatabase.LoadAssetAtPath<PrototypeCourierRigArt>(path);
            if(art==null){art=ScriptableObject.CreateInstance<PrototypeCourierRigArt>();AssetDatabase.CreateAsset(art,path);}
            art.items=manifest.items;art.clips=manifest.clips;
            foreach(var item in art.items)
            {
                string file=root+item.file;var importer=(TextureImporter)AssetImporter.GetAtPath(file);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(0,1);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
                importer.spritePixelsPerUnit=PrototypeCourierRigArt.PixelsPerUnit;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Point;importer.maxTextureSize=1024;importer.SaveAndReimport();
                item.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(file);if(item.sprite==null)throw new Exception("V08 sprite missing: "+file);
            }
            art.partMaterial=Material(root,version+"Parts","ForestCharacter");art.compositeMaterial=Material(root,version+"Composite","ForestCharacterComposite");
            EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();Validate(art,version);
        }
        static Material Material(string root,string name,string shaderName)
        {
            string path=root+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/"+shaderName+".shader");
            if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}else m.shader=shader;
            EditorUtility.SetDirty(m);return m;
        }
        static void Validate(PrototypeCourierRigArt art,string version)
        {
            int count=0;float maxError=0;
            var bodies=Array.FindAll(art.items,i=>Array.Exists(i.anchors,a=>a.id=="shoulderNear"));
            if(bodies.Length!=(version=="V09"?18:3))throw new Exception("Unexpected body count: "+version);
            foreach(var b in bodies)foreach(string gun in new[]{"pistol","shotgun","smg","sniper"})
                for(int degree=-90;degree<=90;degree++)
                {
                    float gunScale=version=="V09"?PrototypeCourierRigSolver.WeaponScale(gun):1;
                    var clip=art.clips==null?null:Array.Find(art.clips,c=>Array.IndexOf(c.frames,b.id)>=0);Vector2 origin=clip==null?b.At("root"):clip.origin;
                    if(!PrototypeCourierRigSolver.Solve(art,b,art.Find(gun),degree*Mathf.Deg2Rad,out var p,gunScale,origin))throw new Exception(version+" unreachable pose: "+b.id+"/"+gun+"/"+degree);
                    void Bone(string id,Vector2 a,Vector2 z,string pivot,string end)
                    {float expected=Vector2.Distance(art.Find(id).At(pivot),art.Find(id).At(end));maxError=Mathf.Max(maxError,Mathf.Abs(Vector2.Distance(a,z)-expected));}
                    Bone("upper_near",PrototypeCourierRigArt.BodyAnchor(b,"shoulderNear",origin),p.nearElbow,"shoulder","elbow");Bone("fore_near",p.nearElbow,p.nearWrist,"elbow","wrist");
                    Bone("upper_far",PrototypeCourierRigArt.BodyAnchor(b,"shoulderFar",origin),p.farElbow,"shoulder","elbow");Bone("fore_far",p.farElbow,p.farWrist,"elbow","wrist");count++;
                }
            if(maxError>.001f)throw new Exception("V08 limb stretching: "+maxError);
            Directory.CreateDirectory("Logs/PrototypeValidation");File.WriteAllText("Logs/PrototypeValidation/"+version.ToLowerInvariant()+"-rig-tests.txt","PASS: "+count+" poses, -90 to +90 degrees, both arms retain source lengths.\nMax error (source pixels): "+maxError+"\n");
        }
    }
}
