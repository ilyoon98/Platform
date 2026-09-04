using UnityEngine;
namespace ForestGunPrototype
{
    // Deliberately simple placeholders. Final character/defeat art is outside this implementation pass.
    public sealed class PrototypeSequenceArt:MonoBehaviour
    {
        float fieldTime;bool fieldAnimated;Vector3 captorScale=Vector3.one;Transform animatedCaptor;
        PrototypeGame G=>PrototypeGame.Instance;
        public bool Ready=>true;public bool Representative=>false;
        void Update()
        {
            if(G.Player==null)return;var v=G.Player.transform.Find("Courier Visual");if(v==null)return;
            if(G.Mode==GameMode.Struggle)
            {
                fieldTime+=Time.unscaledDeltaTime;float strength=Mathf.Lerp(2,8,G.Gauge.Value/100f);v.localRotation=Quaternion.Euler(0,0,Mathf.Sin(fieldTime*11)*strength);fieldAnimated=true;
                if(G.Captor!=null){var t=G.Captor.transform.Find("Body");if(t!=null){if(animatedCaptor!=t){animatedCaptor=t;captorScale=t.localScale;}float speed=G.Captor.Kind==EnemyKind.LanternMoth?9:4;animatedCaptor.localScale=captorScale*(1+Mathf.Sin(fieldTime*speed)*.04f);}}
            }
            else if(G.Mode!=GameMode.Paused&&G.Mode!=GameMode.Settings&&fieldAnimated){v.localRotation=Quaternion.identity;if(animatedCaptor!=null)animatedCaptor.localScale=captorScale;animatedCaptor=null;fieldAnimated=false;fieldTime=0;}
        }
        static void Box(Rect r,Color c){var prev=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=prev;}
        public void Draw(Rect bounds)
        {
            float sx=bounds.width/1280f,sy=bounds.height/720f;
            void Paint(Rect r,Color c)=>Box(new Rect(r.x*sx,r.y*sy,r.width*sx,r.height*sy),c);
            bool trap=G.DefeatId.Contains("trap"),illustration=G.DefeatPage>=0;float t=G.SequenceTime;
            GUI.BeginGroup(bounds);Paint(new Rect(0,0,1280,720),trap?new Color(.13f,.105f,.11f):new Color(.075f,.13f,.14f));
            Paint(new Rect(0,535,1280,185),new Color(.035f,.065f,.07f));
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
