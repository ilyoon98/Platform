using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeUI : MonoBehaviour
    {
        PrototypeGame G=>PrototypeGame.Instance;
        static readonly Color Ink=PrototypeTheme.Ink,Paper=PrototypeTheme.Paper,Gold=PrototypeTheme.Gold,Muted=PrototypeTheme.Muted;
        GUIStyle text,big,small,button,display,title,number;Font font;float scale;string confirm="";int rebind=-1;bool resetFocus;Vector2 settingsScroll,galleryScroll;
        PrototypeTheme theme;Texture2D menuFade;readonly System.Collections.Generic.List<Texture2D> ownedTextures=new System.Collections.Generic.List<Texture2D>();
        static readonly string[] GalleryIds={"gallery.enemy.BrambleRunner","gallery.enemy.SporeShooter","gallery.enemy.LanternMoth","gallery.enemy.ForestGuardian","gallery.trap.thorns","gallery.trap.fall","gallery.trap.log","gallery.trap.mist","gallery.trap.periodic","gallery.trap.arrow","gallery.trap.crusher"};
        static readonly string[] GalleryNames={"가시 발톱","포자 사수","등불 나방","숲의 수호자","가시 덤불","깊은 틈","낙하 통나무","독안개","왕복 톱","화살 함정","압사 장치"};
        public static string GalleryName(string id){int i=Array.IndexOf(GalleryIds,id);return i<0?"숲의 위협":GalleryNames[i];}
        public bool HandleEscape(){if(confirm!=""){confirm="";return true;}if(rebind>=0){rebind=-1;return true;}return false;}
        void Styles()
        {
            if(text!=null)return;
            font=PrototypeTheme.BodyFont();
            headingFont=PrototypeTheme.HeadingFont();numericFont=PrototypeTheme.NumberFont();
            text=new GUIStyle{font=font,fontSize=20,normal={textColor=Paper},wordWrap=true};
            big=new GUIStyle(text){font=headingFont,fontSize=36,fontStyle=FontStyle.Normal};small=new GUIStyle(text){fontSize=14,normal={textColor=Muted}};
            theme=PrototypeTheme.Current;
            display=new GUIStyle(small){font=theme!=null&&theme.displayFont!=null?theme.displayFont:font,fontSize=20,normal={textColor=Gold}};
            title=new GUIStyle(big){fontSize=70};number=new GUIStyle(text){font=numericFont,fontSize=44,wordWrap=false};
            hudText=new GUIStyle(text){fontSize=16};rightSmall=new GUIStyle(small){alignment=TextAnchor.UpperRight};rightNumber=new GUIStyle(number){alignment=TextAnchor.UpperRight};
            button=new GUIStyle(GUI.skin.button){font=font,fontSize=20,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(22,15,8,8)};
            button.normal.textColor=Paper;button.hover.textColor=Gold;button.focused.textColor=Gold;
            button.normal.background=Solid(new Color(.075f,.16f,.18f,.85f));
            button.hover.background=Solid(new Color(.16f,.29f,.29f));
            button.focused.background=button.hover.background;
            button.active.background=Solid(new Color(.25f,.4f,.37f));
            button.border=new RectOffset(0,0,0,0);
            menuFade=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<128;i++)menuFade.SetPixel(i,0,new Color(.025f,.07f,.10f,Mathf.Lerp(.99f,0,Mathf.Pow(i/127f,2.8f))));menuFade.Apply();ownedTextures.Add(menuFade);
            hudFade=new Texture2D(64,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<64;i++){var c=Ink;c.a=Mathf.SmoothStep(.96f,0,i/63f);hudFade.SetPixel(i,0,c);}hudFade.Apply();ownedTextures.Add(hudFade);
        }
        Texture2D Solid(Color color){var t=new Texture2D(1,1);t.SetPixel(0,0,color);t.Apply();ownedTextures.Add(t);return t;}
        void OnDestroy(){foreach(var t in ownedTextures)if(t!=null)Destroy(t);if(font!=null)Destroy(font);if(headingFont!=null)Destroy(headingFont);if(numericFont!=null)Destroy(numericFont);}
        void OnGUI()
        {
            if(G.Mode==GameMode.WeaponWheel)return;
            Styles();scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);float bx=(Screen.width-1280*scale)/2,by=(Screen.height-720*scale)/2;Box(new Rect(0,0,bx,Screen.height),Color.black);Box(new Rect(Screen.width-bx,0,bx,Screen.height),Color.black);Box(new Rect(0,0,Screen.width,by),Color.black);Box(new Rect(0,Screen.height-by,Screen.width,by),Color.black);
            GUI.enabled=string.IsNullOrEmpty(confirm);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            if(G.Mode==GameMode.Playing||G.Mode==GameMode.Paused||G.Mode==GameMode.Struggle||G.Mode==GameMode.BossIntro||G.Mode==GameMode.Exit)Hud();
            if(G.Mode==GameMode.MainMenu)MainMenu();
            else if(G.Mode==GameMode.WorldMap)WorldMap();
            else if(G.Mode==GameMode.Paused)Pause();
            else if(G.Mode==GameMode.Struggle)Struggle();
            else if(G.Mode==GameMode.BossIntro){Shade(.45f);Label(100,270,1080,60,"숲의 수호자",big,true);Label(100,338,1080,40,"잠든 뿌리가 길을 막는다",text,true);Label(100,405,1080,30,"Esc · 건너뛰기",small,true);}
            else if(G.Mode==GameMode.Defeat)Defeat();
            else if(G.Mode==GameMode.Result)Result();
            else if(G.Mode==GameMode.Gallery)Gallery();
            else if(G.Mode==GameMode.Settings)Settings();
            else if(G.Mode==GameMode.Arsenal)Arsenal();
            if(G.Mode!=GameMode.Defeat&&G.Mode!=GameMode.Gallery&&Time.unscaledTime<G.MessageUntil){float toastY=G.BossArena&&G.Mode==GameMode.Playing?104:24;Panel(new Rect(360,toastY,560,44));Label(375,toastY+9,530,30,G.Message,small,true);}
            if(PrototypeSave.Pending){Label(400,660,470,28,PrototypeSave.Notice,small,true);if(G.Mode==GameMode.Settings&&Button(670,621,180,"저장 재시도"))PrototypeSave.Save();}
            if(!PrototypeSave.Pending&&G.Mode!=GameMode.Defeat&&Time.unscaledTime-PrototypeSave.SavedAt<2.5f)Label(575,692,145,24,"◇ 저장 완료",small,true);
            if(G.Mode==GameMode.Playing&&G.Player!=null)DrawReticle(G.Player);
            if(G.Fade>0)Box(new Rect(0,0,1280,720),new Color(0,0,0,G.Fade));
            GUI.enabled=true;
            if(!string.IsNullOrEmpty(confirm))Confirmation();
            GUI.matrix=Matrix4x4.identity;
        }
        void Box(Rect r,Color c){Color old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        void Art(Rect r,Texture2D texture,Color tint,bool fit=true){if(texture==null)return;var old=GUI.color;GUI.color=tint;GUI.DrawTexture(r,texture,fit?ScaleMode.ScaleToFit:ScaleMode.StretchToFill,true);GUI.color=old;}
        void Frame(Rect r,Color color){Box(new Rect(r.x,r.y,r.width,1),color);Box(new Rect(r.x,r.yMax-1,r.width,1),color);Box(new Rect(r.x,r.y,1,r.height),color);Box(new Rect(r.xMax-1,r.y,1,r.height),color);}
        void Panel(Rect r){Box(new Rect(r.x+3,r.y+5,r.width,r.height),new Color(0,0,0,.18f));Box(r,Ink);Frame(r,new Color(.35f,.47f,.46f,.6f));Box(new Rect(r.x,r.y,24,2),Gold);Box(new Rect(r.xMax-24,r.yMax-2,24,2),Gold);}
        void Shade(float a=.7f){Box(new Rect(0,0,1280,720),new Color(.025f,.075f,.09f,a));}
        void Label(float x,float y,float w,float h,string s,GUIStyle style,bool center=false){TextAnchor old=style.alignment;style.alignment=center?TextAnchor.MiddleCenter:TextAnchor.UpperLeft;GUI.Label(new Rect(x,y,w,h),s,style);style.alignment=old;}
        bool Button(float x,float y,float w,string s){Rect r=new Rect(x,y,w,45);bool hover=GUI.enabled&&r.Contains(Event.current.mousePosition);bool pressed=GUI.Button(r,s,button);Box(new Rect(x,y,hover?3:1,45),hover?Gold:new Color(.3f,.46f,.45f,.75f));Box(new Rect(x,y+44,w,1),new Color(.3f,.46f,.45f,.3f));if(pressed)G.Audio.Play("tap",.5f);return pressed;}
        void Heading(string title,string sub,float dim=.88f){Shade(dim);Label(68,39,1040,60,title,big);Label(71,108,1040,32,sub,small);Box(new Rect(70,155,1140,1),new Color(.4f,.52f,.5f,.4f));Box(new Rect(70,155,64,2),Gold);if(theme!=null)Art(new Rect(1090,45,120,60),theme.crest,new Color(1,1,1,.8f));}
        void MainMenu()
        {
            Art(new Rect(0,0,890,720),menuFade,Color.white,false);
            Box(new Rect(45,64,1,581),new Color(.57f,.66f,.59f,.28f));
            if(theme!=null)Art(new Rect(83,66,173,61),theme.crest,Color.white);
            Label(87,143,440,32,"F O R E S T   C O U R I E R",display);
            Label(80,180,540,105,"숲의 전령",title);
            Box(new Rect(88,294,45,2),Gold);
            Label(88,316,470,61,"다섯 장비, 두 개의 등불, 다시 열린 길.\n전령의 새로운 여정을 시험하세요.",text);
            bool started=PrototypeSave.Data.started;
            if(Button(88,411,354,started?"여정 이어가기     →":"숲으로 출발하기     →")){if(started)G.ContinueGame();else G.StartGame();}
            if(started){if(Button(88,468,171,"여정 지도"))G.SetMode(GameMode.WorldMap);if(Button(271,468,171,"숲의 기록"))G.Open(GameMode.Gallery);}
            float y=started?525:468;
            if(Button(88,y,171,"설정"))G.Open(GameMode.Settings);
            if(Button(271,y,171,"종료"))Application.Quit();
            Label(88,632,510,24,"A / D  이동     SPACE  점프     마우스  조준 / 사격",small);
            Label(88,666,500,22,"0스테이지  ·  전 시스템 검증 여정",small);
            Panel(new Rect(876,560,329,111));
            if(theme!=null)Art(new Rect(895,580,64,64),theme.medallion,Color.white);
            Label(905,590,44,42,"00",display,true);
            Label(976,581,212,27,"THE PROVING WOODS",display);
            Label(976,617,212,32,"전령의 훈련 숲",text);
        }
        Vector2 ScreenPoint(Vector2 p)=>new Vector2((p.x-(Screen.width-1280*scale)/2)/scale,(Screen.height-p.y-(Screen.height-720*scale)/2)/scale);
        Vector2 WorldPoint(Vector3 p)=>ScreenPoint(Camera.main.WorldToScreenPoint(p));
        void Tutorial()
        {
            string hint = G.StageTutorial() switch
            {
                "move" => PrototypeInput.Label(GameAction.Left) + " / " + PrototypeInput.Label(GameAction.Right) + "  ·  이동",
                "run" => PrototypeInput.Label(GameAction.Run) + "  ·  달리기",
                "shoot" => "마우스 조준  /  좌클릭 유지 · 사격",
                "crouch" => PrototypeInput.Label(GameAction.Crouch) + " 유지  ·  낮은 길 통과",
                "wheel" => PrototypeInput.Label(GameAction.Wheel) + " 유지  ·  마우스로 총기 선택",
                "jump" => PrototypeInput.Label(GameAction.Jump) + "  ·  발판으로 점프",
                "slide" => "달리면서 " + PrototypeInput.Label(GameAction.Crouch) + "  ·  슬라이딩",
                "gap" => PrototypeInput.Label(GameAction.Run) + "로 달리며 " + PrototypeInput.Label(GameAction.Jump) + "  ·  틈 건너기",
                "thorns" => PrototypeInput.Label(GameAction.Jump) + "  ·  앞쪽 가시 넘기",
                "reload" => PrototypeInput.Label(GameAction.Reload) + "  ·  재장전",
                _ => null
            };
            if(hint==null)return;
            Panel(new Rect(28,24,320,48));
            Label(44,37,288,28,hint,small);
        }
        void Pause()
        {
            Shade();Panel(new Rect(432,110,416,520));Label(458,137,365,64,"잠시 쉬어가기",big,true);string[] labels={"계속하기","설정","체크포인트에서 다시 시작","스테이지 처음부터","월드맵","메인 메뉴"};
            for(int i=0;i<labels.Length;i++)if(Button(465,225+i*56,350,labels[i])){if(i==0)G.Resume();if(i==1)G.Open(GameMode.Settings);if(i==2)confirm="checkpoint";if(i==3)confirm="stage";if(i==4)G.SetMode(GameMode.WorldMap);if(i==5)G.SetMode(GameMode.MainMenu);}
        }
        void Result()
        {
            Heading("시험 여정을 마쳤습니다","STAGE 00  /  MISSION COMPLETE",.68f);string[] names={"클리어 시간","처치한 적","새로 획득한 총기","새 갤러리","놓친 총기"};string[] vals={TimeSpan.FromSeconds(G.StageTime).ToString(@"mm\:ss"),G.Kills.ToString(),G.NewWeapons.Count==0?"없음":string.Join(", ",G.NewWeapons),G.NewGallery.Count+"개",MissingModels()};
            int rows=Mathf.Min(5,1+(int)(G.ModeTime/.45f));for(int i=0;i<rows;i++){Label(235,203+i*68,330,40,names[i],text);Label(650,203+i*68,425,40,vals[i],text);Box(new Rect(235,252+i*68,840,1),new Color(.25f,.37f,.36f));}if(Button(465,610,350,"월드맵으로"))G.SetMode(GameMode.WorldMap);
        }
        string MissingModels()
        {
            int count=0;foreach(var pair in new[]{new Vector2Int(0,1),new Vector2Int(0,2),new Vector2Int(0,3),new Vector2Int(1,1),new Vector2Int(1,2),new Vector2Int(1,4),new Vector2Int(2,1),new Vector2Int(2,2),new Vector2Int(3,1),new Vector2Int(3,2),new Vector2Int(3,3)})if(!PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(pair.x,pair.y)))count++;
            return count==0?"없음":count+"개 모델";
        }
        void WorldMap()
        {
            Heading("전령의 여정","0스테이지 · 전 시스템 검증 경로");
            string[] names={"훈련 숲","첫 번째 등불","승강기 구역","두 번째 등불","숲의 수호자"};
            for(int i=0;i<names.Length;i++){float x=85+i*238;Panel(new Rect(x,245,210,190));if(theme!=null)Art(new Rect(x+70,267,70,70),theme.medallion,Gold);Label(x+15,348,180,33,names[i],text,true);Label(x+15,395,180,22,i==1||i==3?"안전방 / E 상호작용":"전투 / 탐험",small,true);}
            var cp=PrototypeSave.Data.checkpoint;Label(90,480,1050,45,cp.valid?"저장된 등불: "+cp.ordinal+"  ·  계속하기는 이 지점에서 시작합니다.":"저장된 등불 없음 · 스테이지 시작 상태에서 계속합니다.",text);
            if(Button(90,565,300,"현재 스테이지 계속하기"))G.StartGame();if(Button(417,565,370,"다른 스테이지 이동 검증")){confirm="otherStage";resetFocus=true;}
            if(Button(815,565,180,"무기고"))G.Open(GameMode.Arsenal);if(Button(1015,565,180,"갤러리"))G.Open(GameMode.Gallery);
            if(Button(90,629,250,"메인 메뉴"))G.SetMode(GameMode.MainMenu);
        }
        void Arsenal()
        {
            Heading("무기고","실제로 수집한 Mk만 기록됩니다.");
            for(int i=0;i<PrototypeCatalog.Count;i++){float y=180+i*78;Panel(new Rect(80,y,1120,68));if(theme!=null)Art(new Rect(98,y+10,48,48),theme.slot,Gold);Label(166,y+18,310,42,PrototypeCatalog.Names[i],text);
                string record=i==PrototypeCatalog.Melee?"기본 장비":"";if(i!=PrototypeCatalog.Melee)for(int mk=1;mk<=4;mk++)record+=(PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(i,mk))?"Mk."+mk:"◇")+"    ";Label(520,y+20,620,35,record,text);}
            if(Button(80,615,250,"돌아가기"))G.SetMode(G.ReturnMode);
        }        void Settings()
        {
            Heading("설정","변경 사항은 즉시 저장됩니다. 진행 데이터와 별도로 관리됩니다.");var s=PrototypeSave.Settings;
            settingsScroll=GUI.BeginScrollView(new Rect(65,175,1150,425),settingsScroll,new Rect(0,0,1100,710));
            float y=10;Slider("전체 음량",ref s.master,0,1,ref y);Slider("배경 음악",ref s.music,0,1,ref y);Slider("효과음",ref s.effects,0,1,ref y);Slider("화면 흔들림",ref s.shake,0,1,ref y);Slider("피격 섬광",ref s.flash,0,1,ref y);Slider("HUD 크기",ref s.uiScale,.8f,1.4f,ref y);
            if(Button(5,y,520,"달리기: "+(s.toggleRun?"한 번 눌러 전환":"누르고 있기"))){s.toggleRun=!s.toggleRun;PrototypeSave.SaveSettings();}if(Button(560,y,520,"잔해 표시: "+new[]{"적게","기본","많게"}[s.debris])){s.debris=(s.debris+1)%3;PrototypeSave.SaveSettings();}y+=65;
            string[] labels={"왼쪽","오른쪽","달리기","점프","앉기","탈출 연타","상호작용","재장전","무기 휠"};
            for(int i=0;i<9;i++){float x=i%3*363,yy=y+i/3*54;if(Button(x,yy,347,labels[i]+"  ["+(rebind==i?"키 입력…":PrototypeInput.Label((GameAction)i))+"]"))rebind=i;}
            if(rebind>=0&&Event.current.type==EventType.KeyDown&&Keyboard.current!=null)
            {
                foreach(var key in Keyboard.current.allKeys)if(key.wasPressedThisFrame&&key.keyCode!=Key.Escape){if(PrototypeInput.Bind(rebind,key.keyCode)){rebind=-1;PrototypeSave.SaveSettings();}else G.ShowMessage("중복된 조작키입니다. 기존 설정을 유지합니다.",3);Event.current.Use();break;}
            }
            GUI.EndScrollView();
            if(Button(75,621,250,"돌아가기")){rebind=-1;G.SetMode(G.ReturnMode);}
            if(Button(350,621,310,"조작 안내 다시 보기")){PrototypeSave.Data.tutorials.Clear();PrototypeSave.Save();G.ShowMessage("조작 안내를 다시 표시합니다.",2);}
            if(Button(865,621,340,"데이터 관리 · 완전 초기화")){confirm="reset";resetFocus=true;}
        }
        void Slider(string name,ref float value,float min,float max,ref float y){Label(5,y,260,32,name,text);float next=GUI.HorizontalSlider(new Rect(290,y+10,620,22),value,min,max);Label(948,y,135,30,Mathf.RoundToInt(next*100)+"%",small);if(Mathf.Abs(next-value)>.001f){value=next;PrototypeSave.SaveSettings();}y+=45;}
        void Confirmation()
        {
            Shade(.83f);Panel(new Rect(340,230,600,255));bool reset=confirm=="reset";Label(370,256,540,48,reset?"진행 데이터를 초기화할까요?":confirm=="otherStage"?"다른 스테이지로 이동할까요?":"이 위치에서 다시 시작할까요?",text,true);Label(380,315,520,64,reset?"스테이지 진행, 총기, 갤러리가 삭제됩니다.\n화면·소리·조작 설정은 유지됩니다.":confirm=="otherStage"?"현재 체력과 탄약으로 이동합니다. 기존 등불은 교체됩니다.\n획득 모델과 갤러리는 유지됩니다.":"체크포인트 이후의 장면 상태가 초기화됩니다.",small,true);
            GUI.SetNextControlName("cancel");if(Button(385,405,220,"취소"))confirm="";if(resetFocus){GUI.FocusControl("cancel");resetFocus=false;}
            if(Button(635,405,220,reset?"초기화":"다시 시작")){string action=confirm;confirm="";if(action=="reset"){PrototypeSave.ResetProgress();G.SetMode(GameMode.MainMenu);}else if(action=="otherStage")G.EnterOtherStage();else G.StartGame(action=="stage");}
        }
    }
}
