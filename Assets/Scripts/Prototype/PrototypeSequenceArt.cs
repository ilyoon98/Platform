using UnityEngine;
namespace ForestGunPrototype
{
    // Field choreography and defeat composition reuse the approved character/mushroom art.
    public sealed class PrototypeSequenceArt:MonoBehaviour
    {
        float fieldTime;bool fieldAnimated;Vector3 captorScale=Vector3.one;Transform animatedCaptor;
        PrototypeSporeMistVisual captureMist;PrototypeEnemy sporeCaptor;float sporeTime;
        readonly RaycastHit2D[] approachHits=new RaycastHit2D[16];
        bool previewRendering;
        Texture2D sporeDefeatIllustration;
        public Texture2D SporeDefeatIllustration
        {
            get
            {
                if(sporeDefeatIllustration==null)sporeDefeatIllustration=Resources.Load<Texture2D>("ForestDefeat/SporeOvergrowth");
                return sporeDefeatIllustration;
            }
        }
        public bool ShowsSporeDefeatIllustration=>SporeFinishActive&&SporeDefeatIllustration!=null&&
            !(G.GalleryReplay&&G.ReplaySection==0)&&(G.DefeatPage>=0||G.SequenceTime>=3f);
        public bool SporeCaptureActive=>captureMist!=null;
        public bool SporeFinishActive=>Representative&&G.DefeatId=="gallery.enemy.SporeShooter"&&G.Mode==GameMode.Defeat;
        PrototypeGame G=>PrototypeGame.Instance;
        public bool Ready=>true;public bool Representative=>PrototypeCourierRigVisual.UsesSD;
        void Update()
        {
            if(G.Player==null)return;var v=G.Player.transform.Find("Courier Visual");if(v==null)return;
            if(G.Mode==GameMode.Struggle)
            {
                if(G.Captor!=null&&G.Captor.Kind==EnemyKind.SporeShooter){UpdateSporeField();return;}
                fieldTime+=Time.unscaledDeltaTime;float strength=Mathf.Lerp(2,8,G.Gauge.Value/100f);v.localRotation=Quaternion.Euler(0,0,Mathf.Sin(fieldTime*11)*strength);fieldAnimated=true;
                if(G.Captor!=null){var t=G.Captor.transform.Find("Visual/Body");if(t!=null){if(animatedCaptor!=t){animatedCaptor=t;captorScale=t.localScale;}float speed=G.Captor.Kind==EnemyKind.LanternMoth?9:4;animatedCaptor.localScale=captorScale*(1+Mathf.Sin(fieldTime*speed)*.04f);}}
            }
            else if(G.Mode!=GameMode.Paused&&G.Mode!=GameMode.Settings&&fieldAnimated){v.localRotation=Quaternion.identity;if(animatedCaptor!=null)animatedCaptor.localScale=captorScale;animatedCaptor=null;fieldAnimated=false;fieldTime=0;}
            if(G.Mode!=GameMode.Struggle&&G.Mode!=GameMode.Paused&&G.Mode!=GameMode.Settings)ClearSporeField();
        }
        void UpdateSporeField()
        {
            if(sporeCaptor!=G.Captor){ClearSporeField();sporeCaptor=G.Captor;captureMist=PrototypeSporeMistVisual.Attach(G.Player.transform);}
            float dt=Time.unscaledDeltaTime;sporeTime+=dt;
            Vector2 current=sporeCaptor.transform.position,target=G.Player.transform.position;float side=Mathf.Sign(target.x-current.x),move=0;
            if(sporeTime<1.2f&&Mathf.Abs(target.y-current.y)<.7f&&Mathf.Abs(target.x-current.x)>1.05f)
            {
                float step=Mathf.Min(dt*6,Mathf.Abs(target.x-current.x)-1.05f);var body=sporeCaptor.GetComponent<CapsuleCollider2D>();
                bool blocked=false;int count=Physics2D.BoxCast(current,body.size-new Vector2(.08f,.12f),0,Vector2.right*side,new ContactFilter2D{useTriggers=false},approachHits,step+.04f);
                for(int i=0;i<count;i++)if(PrototypeStrugglePlacement.Solid(approachHits[i].collider)){blocked=true;break;}
                Vector2 next=current+Vector2.right*side*step;bool supported=false;
                count=Physics2D.Raycast(next+new Vector2(side*body.size.x*.5f,-body.size.y*.5f+.08f),Vector2.down,new ContactFilter2D{useTriggers=false},approachHits,.3f);
                for(int i=0;i<count;i++)if(PrototypeStrugglePlacement.Solid(approachHits[i].collider)){supported=true;break;}
                if(!blocked&&supported){move=side*6;sporeCaptor.transform.position=next;sporeCaptor.GetComponent<Rigidbody2D>().position=next;}
            }
            var art=sporeCaptor.GetComponentInChildren<PrototypeSporeVisual>();
            if(art!=null){art.Face(side);float charge=move==0?.5f-Mathf.Repeat(sporeTime,.5f):-1;art.Tick(dt,new Vector2(move,0),true,charge,.5f);}
            if(captureMist!=null)
            {
                float threat=1-G.Gauge.Value/100f;captureMist.transform.localPosition=new Vector3(0,-.15f,0);
                captureMist.transform.localScale=Vector3.one*Mathf.Lerp(.8f,1.2f,threat);captureMist.Tick(sporeTime);
            }
        }
        void ClearSporeField(){if(captureMist!=null)Destroy(captureMist.gameObject);captureMist=null;sporeCaptor=null;sporeTime=0;}
        void OnDestroy(){ClearSporeField();}
        void DrawImage(Rect rect,Texture texture,Rect uv,Color color)
        {
            if(previewRendering)Graphics.DrawTexture(rect,texture,uv,0,0,0,0,color*.5f); // Built-in DrawTexture doubles vertex tint.
            else {var previous=GUI.color;GUI.color=color;GUI.DrawTextureWithTexCoords(rect,texture,uv,true);GUI.color=previous;}
        }
        public Texture2D CaptureSporeComposition()
        {
            var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(1280,720,0);var picture=new Texture2D(1280,720,TextureFormat.RGB24,false);
            RenderTexture.active=rt;GL.Clear(true,true,new Color(.075f,.13f,.14f));GL.PushMatrix();GL.LoadPixelMatrix(0,1280,720,0);previewRendering=true;
            try {DrawImage(new Rect(0,535,1280,185),Texture2D.whiteTexture,new Rect(0,0,1,1),new Color(.035f,.065f,.07f));DrawSporeFinish(1,1);picture.ReadPixels(new Rect(0,0,1280,720),0,0);picture.Apply();return picture;}
            finally {previewRendering=false;GL.PopMatrix();RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        }
        Texture2D faceCatch, pull, collapse, breathing, brambleEncounter;
        public bool HasBrambleScene => brambleEncounter && G.DefeatId == "gallery.enemy.BrambleRunner";

        // Rows from top: pin, resist, defeat. Each row contains four 128 x 80 poses.
        public void DrawBrambleScene(float time, float sx, float sy, bool struggle, int illustration = -1)
        {
            int row, frame;
            if (struggle && time < .64f)
            {
                row = 0;
                frame = Mathf.Min(3, Mathf.FloorToInt(time / .11f));
            }
            else if (struggle)
            {
                row = 1;
                float phase = Mathf.Repeat(time - .64f, .53f);
                frame = phase < .11f ? 0 : phase < .23f ? 1 : phase < .41f ? 2 : 3;
            }
            else
            {
                row = 2;
                float phase = Mathf.Repeat(time, .595f);
                frame = illustration >= 0 ? (illustration == 0 ? 0 : 3) :
                    phase < .14f ? 0 : phase < .315f ? 1 : phase < .41f ? 2 : 3;
            }
            var uv = new Rect(frame * .25f, (2 - row) / 3f, .25f, 1f / 3f);
            DrawImage(new Rect(256 * sx, 142 * sy, 768 * sx, 480 * sy), brambleEncounter, uv, Color.white);
        }
        void Awake()
        {
            brambleEncounter = Resources.Load<Texture2D>("ForestDefeat/BrambleEncounter");
            faceCatch = Resources.Load<Texture2D>("ForestDefeat/FaceCatch");
            pull = Resources.Load<Texture2D>("ForestDefeat/ElasticPull");
            breathing = Resources.Load<Texture2D>("ForestDefeat/Breathing");
            collapse = Resources.Load<Texture2D>("ForestDefeat/Collapse");
        }

        public void DrawSporeStruggle(float time, float sx, float sy)
        {
            // Hold the feet on a common baseline as the courier recoils and pulls.
            int beat = Mathf.FloorToInt(time * 12);
            bool catching = beat < 6;
            Texture2D pose = catching ? faceCatch : pull;
            if (!pose) return;
            float effort = catching ? 1f - beat / 6f : 0;
            float height = 490 - Mathf.Round(effort * 12);
            float width = height * pose.width / pose.height + Mathf.Round(effort * 15);
            float left = 640 - width * .5f - Mathf.Round(effort * 10);
            DrawImage(new Rect(left*sx,(605-height)*sy,width*sx,height*sy),pose,catching ? new Rect(0,0,1,1) : FrameUV(beat - 6),Color.white);
        }

        // Both loops are 4 by 4 sheets ordered left to right from the top.
        static Rect FrameUV(int beat)
        {
            int index = beat % 16;
            return new Rect((index % 4) * .25f, (3 - index / 4) * .25f, .25f, .25f);
        }

        void DrawSporeFinish(float sx,float sy)
        {
            float time = G.SequenceTime;
            if (G.GalleryReplay && G.ReplaySection == 0)
            {
                DrawSporeStruggle(time, sx, sy);
                return;
            }
            if (ShowsSporeDefeatIllustration)
            {
                float elapsed = G.DefeatPage >= 0 ? time : Mathf.Max(0,time-3);
                int beat = Mathf.FloorToInt(elapsed * 6.25f);
                DrawImage(new Rect(0,0,1280*sx,720*sy),breathing ? breathing : SporeDefeatIllustration,
                    breathing ? FrameUV(beat) : new Rect(0,0,1,1),Color.white);
                return;
            }
            if (!collapse) return;
            int frame = time < .55f ? 0 : time < 1.15f ? 1 : time < 1.48f ? 2 : 3;
            // Crop inside the four printed panel borders.
            float cell = collapse.width / 4f;
            Rect uv = new Rect((frame*cell+10)/collapse.width,12f/collapse.height,
                (cell-20)/collapse.width,1-24f/collapse.height);
            float width = 720 * (cell-20)/(collapse.height-24);
            DrawImage(new Rect((1280-width)*.5f*sx,0,width*sx,720*sy),collapse,uv,Color.white);
        }
        static void Box(Rect r,Color c){var prev=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prev;}
        public void Draw(Rect bounds)
        {
            float sx=bounds.width/1280f,sy=bounds.height/720f;
            void Paint(Rect r,Color c)=>Box(new Rect(r.x*sx,r.y*sy,r.width*sx,r.height*sy),c);
            bool trap=G.DefeatId.Contains("trap"),illustration=G.DefeatPage>=0;float t=G.SequenceTime;
            GUI.BeginGroup(bounds);Paint(new Rect(0,0,1280,720),trap?new Color(.13f,.105f,.11f):new Color(.075f,.13f,.14f));
            Paint(new Rect(0,535,1280,185),new Color(.035f,.065f,.07f));
            if (HasBrambleScene)
            {
                DrawBrambleScene(t, sx, sy, G.GalleryReplay && G.ReplaySection == 0, G.DefeatPage);
                GUI.EndGroup();
                return;
            }
            if (G.DefeatId == "gallery.enemy.LanternMoth")
            {
                LanternMothVisual.DrawScene(new Rect(Vector2.zero,bounds.size), t, G.GalleryReplay && G.ReplaySection == 0);
                GUI.EndGroup();
                return;
            }
            if(SporeFinishActive&&PrototypeSporeArt.Current!=null){DrawSporeFinish(sx,sy);GUI.EndGroup();return;}
            if(Representative)
            {
                var art=PrototypeCourierRigArt.SD;var clip=art.FindClip("death");
                if(clip!=null)
                {
                    int frame=illustration?clip.frames.Length-1:Mathf.Min(clip.frames.Length-1,Mathf.FloorToInt(t*clip.fps));
                    var sprite=art.Find(clip.frames[frame]).sprite;
                    GUI.DrawTexture(new Rect(340*sx,5*sy,576*sx,576*sy),sprite.texture,ScaleMode.StretchToFill,true);
                    GUI.EndGroup();return;
                }
            }
            float intro=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/1.2f)),motion=illustration?0:Mathf.Sin(Mathf.Max(0,t-1.2f)*3)*3;
            float y=illustration?450:Mathf.Lerp(395,450,intro)+motion;float x=G.DefeatPage==1?535:450;
            if(G.GalleryReplay&&G.ReplaySection==0){y=400+Mathf.Sin(t*8)*4;}
            Paint(new Rect(x,y,140,55),new Color(.29f,.46f,.43f));Paint(new Rect(x-30,y-15,55,55),new Color(.77f,.53f,.3f));Paint(new Rect(x+30,y-5,70,8),new Color(.75f,.35f,.22f));
            Color threat=trap?new Color(.55f,.34f,.29f):new Color(.35f,.28f,.31f);
            if(trap){for(int i=0;i<6;i++)Paint(new Rect(580+i*40,480-i%2*28,15,60+i%2*28),threat);}
            else{Paint(new Rect(720,340,100,195),threat);Paint(new Rect(700,310,140,70),threat);}
            Paint(new Rect(355,495,24,40),new Color(.91f,.68f,.29f));GUI.EndGroup();
        }
    }
}
