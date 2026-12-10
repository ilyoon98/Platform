using UnityEngine;
namespace ForestGunPrototype
{
    // Field choreography and defeat composition reuse the approved character/mushroom art.
    public sealed class PrototypeSequenceArt:MonoBehaviour
    {
        float fieldTime;bool fieldAnimated;Vector3 captorScale=Vector3.one;Transform animatedCaptor;
        PrototypeSporeMistVisual captureMist;PrototypeEnemy sporeCaptor;float sporeTime;
        readonly RaycastHit2D[] approachHits=new RaycastHit2D[16];
        bool previewRendering;PrototypeSporeArt defeatMist;
        sealed class PixelGeometry{public Rect[] rectangles;public Color[] colors;}
        readonly System.Collections.Generic.Dictionary<Mesh,PixelGeometry> pixelGeometry=new System.Collections.Generic.Dictionary<Mesh,PixelGeometry>();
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
        void DrawClip(PrototypeSporeArt.Clip clip,int frame,float x,float floor,float scale,float sx,float sy,bool flip=false,float alpha=1)
        {
            if(clip==null)return;var mesh=clip.frames[Mathf.Clamp(frame,0,clip.frames.Length-1)];
            if(!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)){DrawPixelGeometry(mesh,x,floor,scale,sx,sy,flip,alpha);return;}
            var uv=mesh.uv;var b=mesh.bounds;
            var region=new Rect(uv[0].x,uv[0].y,uv[2].x-uv[0].x,uv[2].y-uv[0].y);
            float height=b.size.y;
            // Mist stores the atlas crop in UV2/UV3; UV0 is its shader's local sampling grid.
            if(clip.id=="mist"){var origin=mesh.uv2[0];var extent=mesh.uv3[0];region=new Rect(origin,extent);height*=36f/64;}
            if(flip){region.x+=region.width;region.width=-region.width;}
            DrawImage(new Rect((x-b.size.x*scale*.5f)*sx,(floor-height*scale)*sy,b.size.x*scale*sx,height*scale*sy),clip.material.mainTexture,region,new Color(1,1,1,alpha));
        }
        void DrawPixelGeometry(Mesh mesh,float x,float floor,float scale,float sx,float sy,bool flip,float alpha)
        {
            if(!pixelGeometry.TryGetValue(mesh,out var data))
            {
                var vertices=mesh.vertices;var colors=mesh.colors;int count=vertices.Length/4;
                data=new PixelGeometry{rectangles=new Rect[count],colors=new Color[count]};
                for(int i=0;i<count;i++)
                {
                    var a=vertices[i*4];var c=vertices[i*4+2];
                    data.rectangles[i]=new Rect(a.x,-a.y,c.x-a.x,a.y-c.y);
                    data.colors[i]=QualitySettings.activeColorSpace==ColorSpace.Linear?colors[i*4].gamma:colors[i*4];
                }
                pixelGeometry.Add(mesh,data);
            }
            for(int i=0;i<data.rectangles.Length;i++)
            {
                var r=data.rectangles[i];var color=data.colors[i];color.a=alpha;
                DrawImage(new Rect((x+(flip?-r.xMax:r.x)*scale)*sx,(floor+r.y*scale)*sy,r.width*scale*sx,r.height*scale*sy),Texture2D.whiteTexture,new Rect(0,0,1,1),color);
            }
        }
        void DrawSporeFinish(float sx,float sy)
        {
            bool struggle=G.GalleryReplay&&G.ReplaySection==0,still=G.DefeatPage>=0;float t=still?3:G.SequenceTime;
            float approach=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.9f)),settled=Mathf.Max(0,t-.9f);
            var courier=PrototypeCourierRigArt.SD;var clip=courier.FindClip(struggle?"crouch":"death");
            int frame=struggle?0:Mathf.Min(clip.frames.Length-1,Mathf.FloorToInt(settled*clip.fps));
            float zoom=G.DefeatPage==1?1.12f:1,shake=struggle?Mathf.Sin(t*11)*3:0;
            DrawImage(new Rect((250+shake)*sx,(535-530*zoom)*sy,576*zoom*sx,576*zoom*sy),courier.Find(clip.frames[frame]).sprite.texture,new Rect(0,0,1,1),Color.white);
            var mushroom=PrototypeSporeArt.Current;
            string action=!still&&t<.9f?"walk":"attack";var enemyClip=mushroom.Find(action);
            DrawClip(enemyClip,action=="walk"?(int)(t*9)%6:2+(int)(t*6)%4,Mathf.Lerp(1000,760,approach),535,160,sx,sy,true);
            if(defeatMist==null)defeatMist=Resources.Load<PrototypeSporeArt>("ForestSporeMist");var mist=defeatMist;
            if(mist!=null&&t>.4f)
            {
                DrawClip(mist.Find("mist"),3+(int)(t*8)%3,550,548,(still?195:190+Mathf.Sin(t*3)*5),sx,sy,false,Mathf.Lerp(.35f,.8f,Mathf.Clamp01(settled)));
            }
        }
        static void Box(Rect r,Color c){var prev=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prev;}
        public void Draw(Rect bounds)
        {
            float sx=bounds.width/1280f,sy=bounds.height/720f;
            void Paint(Rect r,Color c)=>Box(new Rect(r.x*sx,r.y*sy,r.width*sx,r.height*sy),c);
            bool trap=G.DefeatId.Contains("trap"),illustration=G.DefeatPage>=0;float t=G.SequenceTime;
            GUI.BeginGroup(bounds);Paint(new Rect(0,0,1280,720),trap?new Color(.13f,.105f,.11f):new Color(.075f,.13f,.14f));
            Paint(new Rect(0,535,1280,185),new Color(.035f,.065f,.07f));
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
