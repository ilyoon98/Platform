using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator CharacterChecks()
        {
            Keys();Pointer(new Vector2(950,390));PrototypeSave.Data=new ProgressData();PrototypeSave.Settings=new PrototypeSettings();
            G.StartGame(true);yield return new WaitForSeconds(.4f);StillEnemies();Place(-5);yield return new WaitForSeconds(.1f);
            var p=G.Player;var v=p.GetComponent<PrototypeCourierVisual>();var collider=p.GetComponent<CapsuleCollider2D>();
            Check(v!=null&&v.Ready&&PrototypeCourierArt.Current.FrameCount==66,"ART-01","Courier has 66 imported action frames");
            if(v==null)yield break;
            Check(collider.size==new Vector2(.65f,1.45f)&&p.GetComponentsInChildren<Collider2D>().Length==1&&p.GetComponentsInChildren<Collider>().Length==0,"ART-02","Character art preserves the sole player physics capsule");
            yield return Capture("character-01-field");
            G.Follow.enabled=false;var camera=Camera.main;camera.orthographicSize=2.3f;G.Follow.SetPreviewPosition(new Vector3(-5,1.6f,-10));G.GetComponent<PrototypeUI>().enabled=false;
            yield return Capture("character-02-idle");
            Keys(Key.D);yield return new WaitForSeconds(.22f);Check(v.ActionId=="walk","ART-03","Actual movement selects walk animation");
            int f=v.FrameIndex;yield return new WaitForSeconds(.12f);Check(v.FrameIndex!=f,"ART-04","Walk advances individual imported frames");yield return Capture("character-03-walk");Keys();Place(-5);yield return new WaitForSeconds(.1f);
            Keys(Key.D,Key.LeftShift);yield return new WaitForSeconds(.22f);Check(v.ActionId=="run","ART-05","Run input selects run animation");yield return Capture("character-04-run");Keys();Place(-5);yield return new WaitForSeconds(.15f);
            Keys(Key.S);
            float crouchDeadline=Time.realtimeSinceStartup+.65f;
            while((v.ActionId!="crouch"||v.FrameIndex!=3)&&Time.realtimeSinceStartup<crouchDeadline)yield return null;
            Check(v.ActionId=="crouch"&&v.FrameIndex==3&&collider.size.y==.85f,"ART-06","Crouch reaches low pose without double scaling");yield return Capture("character-05-crouch");
            Keys(Key.S,Key.D);
            float crouchWalkDeadline=Time.realtimeSinceStartup+.65f;
            while(v.ActionId!="crouch-walk"&&Time.realtimeSinceStartup<crouchWalkDeadline)yield return null;
            Check(v.ActionId=="crouch-walk","ART-07","Crouched movement selects dedicated cycle");yield return Capture("character-06-crouch-walk");Keys();Place(-5);yield return new WaitForSeconds(.12f);
            Keys(Key.Space);yield return new WaitForSeconds(.12f);Keys();Check(v.ActionId=="jump"&&v.FrameIndex==2,"ART-08","Ascending jump holds rise frame");yield return Capture("character-07-jump");Place(-5);yield return new WaitForSeconds(.15f);
            Keys(Key.D,Key.LeftShift);yield return new WaitForSeconds(.3f);Keys(Key.D,Key.LeftShift,Key.S);yield return new WaitForSeconds(.1f);Check(v.ActionId=="slide","ART-09","Slide selects low forward pose");yield return Capture("character-08-slide");Keys();Place(-5);yield return new WaitForSeconds(.15f);
            // Move the pointer into the real viewport so both aim rotation and facing execute normally.
            for(int i=0;i<4;i++)p.UnlockWeapon(i,1);p.Equip(0);Pointer(new Vector2(970,230));yield return new WaitForSeconds(.15f);
            Check(v.ArmedTorsoVisible&&v.WeaponVisible,"ART-10","Armed standing uses separate torso, aiming arm and weapon");yield return Capture("character-09-pistol");
            Pointer(new Vector2(300,480));yield return new WaitForSeconds(.1f);Check(v.Facing==-1&&p.AimDirection.y>0,"ART-11","Left upward aiming flips character and retains free aim");yield return Capture("character-10-left-aim");
            Pointer(new Vector2(970,250));yield return new WaitForSeconds(.1f);p.Magazines[0]=2;p.Ammunition[0]=24;p.StartReload();yield return new WaitForSeconds(.5f);
            Check(v.ActionId=="pistol-reload"&&!v.WeaponVisible,"ART-12","Reload uses sheet weapon without duplicate held gun");yield return Capture("character-11-reload");
            int pausedFrame=v.FrameIndex;G.Pause();yield return new WaitForSecondsRealtime(.25f);Check(v.FrameIndex==pausedFrame,"ART-13","Pause freezes character animation");G.Resume();
            p.Equip(1);yield return new WaitForSeconds(.12f);yield return Capture("character-12-shotgun");p.TryShoot();yield return new WaitForSeconds(.12f);Check(v.Rig!=null?v.Rig.Visible:v.ActionId=="pump","ART-14","Shotgun preserves rig weapon or plays legacy pump");yield return Capture("character-13-pump");
            p.Equip(2);yield return new WaitForSeconds(.1f);yield return Capture("character-14-smg");p.Equip(3);yield return new WaitForSeconds(.1f);yield return Capture("character-15-sniper");p.TryShoot();yield return new WaitForSeconds(.12f);Check(v.Rig!=null?v.Rig.Visible:v.ActionId=="bolt","ART-15","Sniper preserves rig weapon or plays legacy bolt");
            p.Equip(4);yield return new WaitForSeconds(.1f);p.TryShoot();yield return new WaitForSeconds(.12f);Check(v.ActionId=="melee"&&!v.WeaponVisible,"ART-16","Melee has action art and no firearm overlay");yield return Capture("character-16-melee");
            camera.orthographicSize=PrototypeCameraFollow.GameplaySize;G.Follow.enabled=true;G.Follow.SetTarget(p.transform);G.GetComponent<PrototypeUI>().enabled=true;
            p.Equip(0);yield return new WaitForSeconds(.2f);yield return Capture("character-17-final");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--character-seams")>=0)yield return CharacterSeamSheet();
        }
    }
}
