using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace ForestGunPrototype.Editor
{
    public static class PrototypeImportedArtBuilder
    {
        const string Output="Assets/ForestCourierArt";
        const string Kay="Assets/KayKit/Packs/KayKit - Platformer Pack (for Unity)/Prefabs/";
        const string Props="Assets/KayKit/Characters/KayKit - Adventurers (for Unity)/Prefabs/Accessories/";
        static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        static Shader modelShader,particleShader;
        public static void Prepare()
        {
            Directory.CreateDirectory(Output);Directory.CreateDirectory(Output+"/Materials");Directory.CreateDirectory(Output+"/Models");Directory.CreateDirectory(Output+"/Effects");
            AssetDatabase.Refresh();materials.Clear();
            modelShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/ForestPlatform.shader");
            particleShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/ForestParticles.shader");
            if(modelShader==null||particleShader==null)throw new Exception("Forest art shaders missing");
            const string path="Assets/Resources/ForestCourierImportedArt.asset";
            var assets=AssetDatabase.LoadAssetAtPath<PrototypeImportedAssets>(path);
            if(assets==null){assets=ScriptableObject.CreateInstance<PrototypeImportedAssets>();AssetDatabase.CreateAsset(assets,path);}
            var models=new List<PrototypeImportedAssets.Model>();
            models.Add(Model("shotgun",Props+"shotgun.prefab",new Vector3(0,90,0)));
            models.Add(Model("ammo",Props+"ammo_crate_withLid.prefab",new Vector3(-8,155,0)));
            models.Add(Model("potion",Props+"potion_medium_red.prefab",new Vector3(-8,15,0)));
            models.Add(Model("chest",Kay+"green/chest_green.prefab",new Vector3(-8,170,0)));
            models.Add(Model("support",Kay+"neutral/pillar_1x1x8.prefab",Vector3.zero));
            models.Add(Model("pillar",Kay+"neutral/pillar_2x2x4.prefab",new Vector3(-8,0,0)));
            models.Add(Model("arch",Kay+"green/arch_green.prefab",new Vector3(0,180,0)));
            models.Add(Model("chain",Kay+"neutral/chain_full.prefab",Vector3.zero));
            models.Add(Model("flag",Kay+"green/flag_A_green.prefab",new Vector3(-8,90,0)));
            models.Add(Model("spikes",Kay+"neutral/floor_spikes_4x4x1.prefab",new Vector3(-8,0,0)));
            models.Add(Model("rock","Assets/PixPlays/Components/Meshes/Objects/stylizedrock.prefab",new Vector3(0,25,0)));
            for(int i=1;i<=3;i++)models.Add(Model("cloud"+i,"Assets/SimpleSky/Prefabs/Cloud_0"+i+".prefab",new Vector3(0,90,0),true));
            assets.models=models.ToArray();
            string wind="Assets/PixPlays/ElementalProjectiles/Windbullet/Version_URP/";
            assets.effects=new[]{
                Effect("hit","Assets/ToonFX/Prefabs/Punches/PunchNormal.prefab"),
                Effect("critical","Assets/ToonFX/Prefabs/Punches/PunchSpikyCritical.prefab"),
                Effect("muzzle","Assets/ToonFX/Prefabs/Sparkles/Sparkle.prefab"),
                Effect("death","Assets/ToonFX/Prefabs/Explosions/PoofExplosionDark.prefab"),
                Effect("heal","Assets/ToonFX/Prefabs/Hearts/Hearts(Colorable).prefab"),
                Effect("checkpoint","Assets/ToonFX/Prefabs/Stars/StarsGreen.prefab"),
                Effect("fire","Assets/ToonFX/Prefabs/Fire/New/FireYellow.prefab",true),
                Effect("dust","Assets/Confetti FX 2/Prefabs/Misc/DustpoofSmall.prefab"),
                Effect("reward","Assets/Confetti FX 2/Prefabs/Misc/RewardGlow.prefab"),
                Effect("celebrate","Assets/Confetti FX 2/Prefabs/Confetti/Toon Exclusive/ToonConfettiBlastExclusive.prefab"),
                Effect("projectile",wind+"WindbulletProjectile/WindBulletProjectile.prefab",true),
                Effect("cast",wind+"WindbulletCast/WindbulletCast.prefab"),
                Effect("impact",wind+"WindbulletHit/WindbulletHit.prefab"),
                Effect("boss","Assets/PixPlays/ElementalBlastVFX/EarthBlast/Version_URP/EarthBlast.prefab"),
                Effect("escape","Assets/PixPlays/ElementalAuras/WindAura/Version_URP/WindAura.prefab",true)};
            EditorUtility.SetDirty(assets);AssetDatabase.SaveAssets();
            Debug.Log("Prepared imported art: "+assets.models.Length+" models, "+assets.effects.Length+" effects");
        }
        static PrototypeImportedAssets.Model Model(string id,string path,Vector3 rotation,bool plain=false)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(prefab==null)throw new Exception("Model missing: "+path);
            var root=Object.Instantiate(prefab);root.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                root.transform.position=Vector3.zero;root.transform.rotation=Quaternion.Euler(rotation);
                var combines=new List<CombineInstance>();var mats=new List<Material>();
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null||filter.sharedMesh==null)continue;
                    for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)
                    {
                        combines.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=filter.transform.localToWorldMatrix});
                        var original=renderer.sharedMaterials[Mathf.Min(sub,renderer.sharedMaterials.Length-1)];
                        mats.Add(ConvertMaterial(original,false,plain));
                    }
                }
                var mesh=new Mesh{name="Courier "+id,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(combines.ToArray(),false,true);
                var center=mesh.bounds.center;var vertices=mesh.vertices;
                for(int i=0;i<vertices.Length;i++)vertices[i]-=center;mesh.vertices=vertices;mesh.RecalculateBounds();
                string destination=Output+"/Models/"+id+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(destination);
                if(existing==null)AssetDatabase.CreateAsset(mesh,destination);
                else{EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh);}
                Debug.Log("Art model "+id+" "+mesh.bounds);
                return new PrototypeImportedAssets.Model{id=id,mesh=mesh,materials=mats.ToArray()};
            }
            finally{Object.DestroyImmediate(root);}
        }
        static Material ConvertMaterial(Material source,bool particle,bool plain=false)
        {
            if(source==null)throw new Exception("Missing source art material");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long local);
            string key=(particle?"fx_":"model_")+(plain?"plain":guid+"_"+local.ToString().Replace('-','n'));
            if(materials.TryGetValue(key,out var material))return material;
            bool keepShader=particle&&source.shader!=null&&AssetDatabase.GetAssetPath(source.shader).StartsWith("Assets/PixPlays/");
            var prepared=keepShader?new Material(source):new Material(particle?particleShader:modelShader);
            prepared.name="Courier "+source.name;
            if(!keepShader)
            {
                Texture texture=plain?null:source.mainTexture;
                if(texture!=null){prepared.SetTexture("_MainTex",texture);prepared.SetTextureScale("_MainTex",source.mainTextureScale);prepared.SetTextureOffset("_MainTex",source.mainTextureOffset);}
                if(particle){prepared.SetColor("_Color",source.HasProperty("_Color")?source.GetColor("_Color"):Color.white);prepared.SetFloat("_DstBlend",source.HasProperty("_DstBlend")&&source.GetFloat("_DstBlend")==1?1:10);}
                else{prepared.SetColor("_Tint",Color.white);prepared.SetFloat("_Saturation",.72f);}
            }
            prepared.renderQueue=3000;
            string path=Output+"/Materials/"+key+".mat";material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=prepared;AssetDatabase.CreateAsset(material,path);}
            else{EditorUtility.CopySerialized(prepared,material);Object.DestroyImmediate(prepared);EditorUtility.SetDirty(material);}
            materials[key]=material;return material;
        }
        static PrototypeImportedAssets.Effect Effect(string id,string path,bool loop=false)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(source==null)throw new Exception("Effect missing: "+path);
            var root=Object.Instantiate(source);root.name="Courier FX "+id;root.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                foreach(var script in root.GetComponentsInChildren<MonoBehaviour>(true))if(script!=null)Object.DestroyImmediate(script);
                foreach(var t in root.GetComponentsInChildren<Transform>(true)){GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);t.gameObject.layer=0;}
                foreach(var col in root.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(col);
                foreach(var body in root.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(body);
                foreach(var ps in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main=ps.main;main.playOnAwake=false;main.loop=loop;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
                    main.maxParticles=Mathf.Min(128,main.maxParticles);main.stopAction=ParticleSystemStopAction.None;main.cullingMode=ParticleSystemCullingMode.PauseAndCatchup;
                    var collision=ps.collision;collision.enabled=false;var trigger=ps.trigger;trigger.enabled=false;
                }
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    var converted=new List<Material>();
                    foreach(var mat in renderer.sharedMaterials)
                    {
                        if(mat!=null)converted.Add(ConvertMaterial(mat,true));
                        // Particle renderers commonly serialize an empty, unused trail slot.
                        else if(converted.Count>0)converted.Add(converted[0]);
                        else if(!renderer.enabled||renderer is ParticleSystemRenderer&& !renderer.GetComponent<ParticleSystem>().emission.enabled)renderer.enabled=false;
                        else throw new Exception("Missing primary material in "+path+" / "+renderer.name);
                    }
                    renderer.sharedMaterials=converted.ToArray();renderer.sortingOrder=27;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                }
                root.hideFlags=HideFlags.None;
                var saved=PrefabUtility.SaveAsPrefabAsset(root,Output+"/Effects/"+id+".prefab");
                return new PrototypeImportedAssets.Effect{id=id,prefab=saved};
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
