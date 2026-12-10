using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ForestGunPrototype.Editor
{
    public static class PrototypeBuild
    {
        static readonly List<string> results=new List<string>();
        const string ThemePath="Assets/Resources/ForestCourierTheme.asset";
        [MenuItem("Forest Courier/Prepare selected art")]
        public static void PrepareSelectedArt()
        {
            Directory.CreateDirectory("Assets/Resources");
            foreach (string id in new[] { "pistol", "shotgun", "smg", "sniper" })
            {
                string iconPath = "Assets/Resources/ForestCourierUI/" + id + ".png";
                var importer = AssetImporter.GetAtPath(iconPath) as TextureImporter;
                if (importer == null) throw new Exception("UI weapon icon missing: " + iconPath);
                if (!importer.isReadable || importer.maxTextureSize != 512 || importer.textureCompression != TextureImporterCompression.Uncompressed || !importer.alphaIsTransparency)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.isReadable = true; importer.alphaIsTransparency = true;
                    importer.maxTextureSize = 512; importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }
            const string weaponPath="Assets/Resources/Stage00Weapons.asset";
            var weaponLibrary=AssetDatabase.LoadAssetAtPath<PrototypeWeaponLibrary>(weaponPath);
            if(weaponLibrary==null){weaponLibrary=ScriptableObject.CreateInstance<PrototypeWeaponLibrary>();weaponLibrary.weapons=PrototypeCatalog.Defaults();AssetDatabase.CreateAsset(weaponLibrary,weaponPath);}
            if(!PrototypeCatalog.ValidLibrary(weaponLibrary.weapons))throw new Exception("Invalid weapon catalog: preserve stable base slots and append unique ids.");
            var theme=AssetDatabase.LoadAssetAtPath<PrototypeTheme>(ThemePath);
            if(theme==null){theme=ScriptableObject.CreateInstance<PrototypeTheme>();AssetDatabase.CreateAsset(theme,ThemePath);}
            theme.crest=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Freeui/ZOSMA/Main/Decoration.png");
            theme.medallion=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Freeui/ZOSMA/Main/Outcircle.png");
            theme.slot=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Simple Fantasy GUI/PNG/Inventory/Inventory_Slot.png");
            theme.parchment=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Freeui/ZOSMA/Stage/Back/Background.png");
            theme.displayFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Simple Fantasy GUI/Font/MedievalSharp.ttf");
            EditorUtility.SetDirty(theme);AssetDatabase.SaveAssets();
            PreparePlatforms();
            PrototypeImportedArtBuilder.Prepare();
            PrototypeCourierArtBuilder.Prepare();
            PrototypeCourierRigBuilder.Prepare();
        }
        static void PreparePlatforms()
        {
            const string root="Assets/KayKit/Packs/KayKit - Platformer Pack (for Unity)/";
            const string path="Assets/Resources/ForestCourierPlatforms.asset";
            var assets=AssetDatabase.LoadAssetAtPath<PrototypePlatformAssets>(path);
            if(assets==null){assets=ScriptableObject.CreateInstance<PrototypePlatformAssets>();AssetDatabase.CreateAsset(assets,path);}
            assets.ground=ModelMesh(root+"Prefabs/green/platform_4x2x4_green.prefab");
            assets.woodFloor=ModelMesh(root+"Prefabs/neutral/floor_wood_4x4.prefab");
            assets.sign=ModelMesh(root+"Prefabs/green/signage_arrow_stand_green.prefab");
            const string materialPath="Assets/Resources/ForestCourierPlatform.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Scripts/Prototype/ForestPlatform.shader");
            if(shader==null)throw new Exception("Forest platform shader missing");
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}else material.shader=shader;
            material.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Textures/platformer_texture.png"));
            material.SetFloat("_Saturation",.45f);assets.material=material;
            EditorUtility.SetDirty(material);EditorUtility.SetDirty(assets);AssetDatabase.SaveAssets();
        }
        static Mesh ModelMesh(string path)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var filter=prefab!=null?prefab.GetComponentInChildren<MeshFilter>():null;
            if(filter==null||filter.sharedMesh==null)throw new Exception("KayKit platform mesh missing: "+path);
            Debug.Log("Selected KayKit mesh: "+path+" / bounds "+filter.sharedMesh.bounds);
            return filter.sharedMesh;
        }
        static void Check(bool condition,string name){if(!condition)throw new Exception("FAILED: "+name);results.Add("PASS: "+name);}
        [MenuItem("Forest Courier/Validate rules and save")]
        public static void Validate()
        {
            PrepareSelectedArt();
            results.Clear();var gauge=new StruggleGauge();gauge.Begin();Check(gauge.Value==50,"Struggle always starts at 50");
            gauge.Advance(.99f);Check(gauge.Value==50,"No gauge decay before one second");gauge.Advance(.02f);Check(gauge.Value==40,"One second deducts ten");
            gauge.Begin();gauge.Advance(2);Check(gauge.Value==30,"Two ticks reach 30");for(int i=0;i<6;i++)gauge.Press();Check(gauge.Value==90&&!gauge.Escaped,"30 needs more than six presses");gauge.Press();Check(gauge.Escaped,"30 escapes on seventh press");
            gauge.Begin();gauge.Press();gauge.Press();Check(gauge.Value==70,"Two presses reach 70");gauge.Press();gauge.Press();Check(!gauge.Escaped,"70 needs more than two presses");gauge.Press();Check(gauge.Escaped,"70 escapes on third press");
            gauge.Begin();for(int i=0;i<60;i++){gauge.Advance(1);gauge.Press();}Check(gauge.Value==50&&!gauge.Failed,"Struggle can last sixty seconds without deadline");
            gauge.Advance(5);Check(gauge.Failed&&gauge.Value==0,"Failure occurs exactly at zero");gauge.Press();Check(gauge.Failed,"A failed gauge cannot revive");gauge.Begin();Check(gauge.Value==50&&gauge.TickElapsed==0,"Recapture resets gauge and tick");
            var previous=PrototypeSave.Data;var settings=PrototypeSave.Settings;string prior=PrototypeSave.StorageDirectory;
            string testDir=Path.GetFullPath("Logs/PrototypeValidation/SaveTest-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss"));
            try
            {
                PrototypeSave.StorageDirectory=testDir;PrototypeSave.Data=new ProgressData();PrototypeSave.Settings=new PrototypeSettings();
                Check(PrototypeSave.Save(),"First save writes valid progress and backup");PrototypeSave.Data.started=true;PrototypeSave.Data.models[1]=1;PrototypeSave.Data.safeReserve[1]=24;PrototypeSave.Save();
                PrototypeSave.Data=new ProgressData();PrototypeSave.Load();Check(PrototypeSave.Data.models[1]==1,"Permanent weapon survives disk reload");
                PrototypeSave.UnlockGallery("gallery.enemy.BrambleRunner");PrototypeSave.Load();Check(PrototypeSave.Data.gallery.Contains("gallery.enemy.BrambleRunner"),"Gallery unlock survives disk reload");
                File.WriteAllText(Path.Combine(testDir,"progress.json"),"{ broken");PrototypeSave.Load();Check(PrototypeSave.Data.models[1]==1&&PrototypeSave.Notice.Contains("복구"),"Corrupt primary restores previous valid backup");
                string goodBackup=File.ReadAllText(Path.Combine(testDir,"progress.json.bak"));PrototypeSave.Save();Check(File.ReadAllText(Path.Combine(testDir,"progress.json.bak"))==goodBackup,"Saving after recovery preserves the previous valid backup");
                PrototypeSave.Settings.master=.31f;PrototypeSave.SaveSettings();PrototypeSave.ResetProgress();PrototypeSave.Load();Check(!PrototypeSave.Data.started&&PrototypeSave.Data.models[1]==0,"Reset clears progress");Check(Mathf.Approximately(PrototypeSave.Settings.master,.31f),"Reset preserves settings");
                Check(!PrototypeSave.Valid(new ProgressData{models=new[]{1}}),"Malformed model array rejected");
                Check(new ProgressData().models[0]==0,"New progress does not grant a pistol");
                var expanded=new List<WeaponDefinition>(PrototypeCatalog.Defaults());var extra=JsonUtility.FromJson<WeaponDefinition>(JsonUtility.ToJson(expanded[0]));extra.id="future.test";expanded.Add(extra);Check(PrototypeCatalog.ValidLibrary(expanded.ToArray()),"Weapon library permits an appended sixth slot");extra.id="pistol";Check(!PrototypeCatalog.ValidLibrary(expanded.ToArray()),"Weapon library rejects duplicate save ids");
                Check(PrototypeInput.Bind(5,UnityEngine.InputSystem.Key.F)&&PrototypeSave.Settings.keys[3]==(int)UnityEngine.InputSystem.Key.Space,"Struggle binding is independent of jump");
                Check(!PrototypeInput.Bind(0,UnityEngine.InputSystem.Key.D),"Simultaneous action duplicates are rejected");
                Check(PrototypeInput.Bind(5,UnityEngine.InputSystem.Key.Space),"Jump and struggle may share Space");
                bool[] owned={true,true,true,true,true};int[] mags={4,0,8,0,0},reserves={0,0,0,0,0};
                Check(PrototypeCatalog.Fallback(0,owned,mags,reserves)==2,"Auto swap prefers next available higher family");
                Check(PrototypeCatalog.Fallback(3,owned,mags,reserves)==2,"Exhausted sniper prefers SMG over pistol");
                Check(PrototypeCatalog.Fallback(3,owned,new int[5],new int[5])==4,"Exhausted inventory selects melee");
                var legacy=new ProgressData{schemaVersion=1,started=true,models=new[]{2,1,0,0},safeReserve=new[]{31,9,0,0},checkpoint=new CheckpointData{valid=true,activeWeapon=1,magazines=new[]{3,2,0,0},reserves=new[]{20,8,0,0}}};
                var migrated=PrototypeSave.Migrate(legacy);Check(PrototypeSave.Valid(migrated)&&migrated.models[0]==2&&migrated.stageStart.magazines[0]==3&&migrated.stageStart.reserves[1]==8,"Schema-1 migration retains permanent models and exact entry ammo");
                Check(migrated.acquiredModels.Contains("weapon.pistol.mk2")&&!migrated.acquiredModels.Contains("weapon.pistol.mk1"),"Migration does not invent missing model collections");
                string normal=File.ReadAllText(Path.Combine(testDir,"progress.json"));string block=Path.Combine(testDir,"blocked");File.WriteAllText(block,"not a directory");PrototypeSave.StorageDirectory=block;PrototypeSave.Data.gallery.Add("gallery.retry.test");float priorSavedAt=PrototypeSave.SavedAt;
                Check(!PrototypeSave.Save()&&PrototypeSave.Pending&&PrototypeSave.SavedAt==priorSavedAt,"Write failure stays pending without reporting save success");
                Check(File.ReadAllText(Path.Combine(testDir,"progress.json"))==normal,"Failed write preserves the previous good save");
                PrototypeSave.StorageDirectory=testDir;Check(PrototypeSave.Save()&&!PrototypeSave.Pending,"Retry commits latest in-memory data");PrototypeSave.Load();Check(PrototypeSave.Data.gallery.Contains("gallery.retry.test"),"Retry retains latest unlock");
                File.WriteAllText(Path.Combine(testDir,"progress.json"),"bad primary");File.WriteAllText(Path.Combine(testDir,"progress.json.bak"),"bad backup");PrototypeSave.Load();Check(File.ReadAllText(Path.Combine(testDir,"progress.json"))=="bad primary"&&File.ReadAllText(Path.Combine(testDir,"progress.json.bak"))=="bad backup","Both corrupt originals survive load failure");
            }
            finally {PrototypeSave.StorageDirectory=prior;PrototypeSave.Data=previous;PrototypeSave.Settings=settings;}
            Directory.CreateDirectory("Logs/PrototypeValidation");File.WriteAllLines("Logs/PrototypeValidation/stage00-rule-tests.txt",results);Debug.Log(string.Join("\n",results));
        }
        [MenuItem("Forest Courier/Build Windows prototype")]
        public static void ValidateAndBuild()
        {BuildTo("Builds/Stage00/ForestCourierStage00.exe");}
        [MenuItem("Forest Courier/Build character preview")]
        public static void ValidateAndBuildCharacter()
        {BuildTo("Builds/ForestCourier/ForestCourier.exe");}
        [MenuItem("Forest Courier/Build motion preview")]
        public static void ValidateAndBuildMotion()
        {BuildTo("Builds/ForestCourier/MotionPass/ForestCourier.exe");}
        static void BuildTo(string outputPath)
        {
            Validate();Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            PlayerSettings.productName="Forest Courier";PlayerSettings.companyName="Forest Prototype";
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=new[]{"Assets/Scenes/SampleScene.unity"},locationPathName=outputPath,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            File.WriteAllText("Logs/PrototypeValidation/stage00-build-result.txt",report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nWarnings: "+report.summary.totalWarnings+"\nBytes: "+report.summary.totalSize);
            var messages=new List<string>();foreach(var step in report.steps)foreach(var message in step.messages)if(message.type==LogType.Warning||message.type==LogType.Error)messages.Add(step.name+" | "+message.type+" | "+message.content);File.WriteAllLines("Logs/PrototypeValidation/stage00-build-messages.txt",messages);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Prototype build failed");
        }
    }
}
