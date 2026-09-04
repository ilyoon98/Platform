using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        Text WheelText(string name)
        {
            foreach(var label in G.GetComponent<PrototypeRadialMenu>().GetComponentsInChildren<Text>())
                if(label.name==name)return label;
            return null;
        }

        IEnumerator UIDesignChecks()
        {
            Keys();Pointer(new Vector2(640,360));
            PrototypeSave.Data=new ProgressData();G.StartGame(true);yield return new WaitForSeconds(.4f);StillEnemies();Place(-5);
            var p=G.Player;
            for(int i=0;i<PrototypeCatalog.Count;i++)Check(PrototypeTheme.WeaponIcon(i)!=null,"UI-V01-ICON","Build includes readable UI icon for slot "+i);
            p.UnlockWeapon(0,1);p.UnlockWeapon(1,1);p.UnlockWeapon(3,1);p.Magazines[0]=12;p.Ammunition[0]=84;p.Equip(0);p.DebugSetHealth(72);
            foreach(string tutorial in new[]{"move","run","jump","shoot","pickup","wheel","crouch","slide","reload"})G.Learn(tutorial);
            G.MessageUntil=0;
            PrototypeSave.Settings.uiScale=.8f;yield return Capture("ui-01-hud-80");
            PrototypeSave.Settings.uiScale=1;yield return Capture("ui-02-hud-100");
            PrototypeSave.Settings.uiScale=1.4f;p.DebugSetHealth(18);yield return Capture("ui-03-hud-140-low");
            PrototypeSave.Settings.uiScale=1;p.Magazines[0]=4;p.StartReload();yield return Capture("ui-04-reload");p.Equip(4);
            p.Magazines[1]=0;p.Ammunition[1]=18;p.Magazines[3]=0;p.Ammunition[3]=0;
            Pointer(new Vector2(640,570));Keys(Key.Q);yield return null;yield return null;
            Check(WheelText("Weapon name 0").text.Contains("Mk.1")&&WheelText("Ammunition 4").text=="","UI-V01-WHEEL","Wheel shows model names and no melee ammunition");
            Check(WheelText("Ammunition 2").text=="미획득"&&WheelText("Ammunition 3").text=="0 / 0","UI-V01-STATES","Unowned and fully empty states remain distinct");
            yield return Capture("ui-05-wheel-states");
            Screen.SetResolution(1024,768,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            Pointer(new Vector2(512,560));yield return null;yield return null;
            Check(p.WheelHoverIndex==0&&Mathf.Abs(G.GetComponent<PrototypeRadialMenu>().GetComponentInChildren<Canvas>().scaleFactor-.8f)<.01f,"UI-V01-LETTERBOX","4:3 wheel uses the same 16:9 scale and pointer sectors as the field");
            yield return Capture("ui-06-wheel-letterbox");
            Keys(Key.Q,Key.Escape);yield return null;yield return null;Keys();yield return null;
            Check(p.Melee&&G.Mode==GameMode.Playing,"UI-V01-CANCEL","Escape cancels highlighted wheel selection without equipping");
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            PrototypeInput.Bind((int)GameAction.Struggle,Key.F);p.DebugSetHealth(0);G.BeginStruggle(null);yield return null;
            yield return Capture("ui-07-struggle-rebound");
            Check(PrototypeInput.Label(GameAction.Struggle)=="F","UI-V01-KEY","Struggle keycap reads the rebound key");
            for(int i=0;i<10&&!G.Gauge.Escaped;i++)G.Gauge.Press();yield return null;PrototypeInput.Bind((int)GameAction.Struggle,Key.Space);
            PrototypeSave.UnlockGallery("gallery.enemy.LanternMoth");PrototypeSave.UnlockGallery("gallery.trap.thorns");
            G.Open(GameMode.Gallery);yield return Capture("ui-08-gallery-list");
            float hp=p.Health;int ammo=p.ActiveAmmo;G.ReplayGallery("gallery.enemy.LanternMoth");yield return Capture("ui-09-gallery-enemy");
            G.ReplayGallery("gallery.trap.thorns");G.SelectIllustration(1);yield return Capture("ui-10-gallery-trap");
            yield return Press(Key.Escape);
            Check(G.Mode==GameMode.Gallery&&p.Health==hp&&p.ActiveAmmo==ammo,"UI-V01-ARCHIVE","Gallery returns to list without changing player HP or ammunition");
        }
    }
}
