using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    // Decorative sprites never carry colliders; terrain and combat keep their original dimensions.
    public sealed class PrototypeScenery : MonoBehaviour
    {
        struct Layer { public Transform root; public float parallax; }
        struct LightMote { public Transform root; public SpriteRenderer renderer; public Vector3 origin; public float phase; }
        readonly List<Layer> layers = new List<Layer>();
        readonly List<LightMote> motes = new List<LightMote>();
        static Sprite tree, fern, rock, glow, sky, ridge;
        Camera sceneCamera;

        static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var c); return c; }
        static Sprite TextureSprite(string name, int w, int h, System.Func<float,float,Color> pixel)
        {
            var t = new Texture2D(w,h,TextureFormat.RGBA32,false) { name=name, filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp };
            var colors = new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)colors[y*w+x]=pixel(x/(float)(w-1),y/(float)(h-1));
            t.SetPixels(colors);t.Apply(false,true);
            return Sprite.Create(t,new Rect(0,0,w,h),Vector2.one*.5f,Mathf.Max(w,h));
        }
        static void Prepare()
        {
            if(tree!=null)return;
            sky=TextureSprite("Nightfall gradient",8,256,(x,y)=>Color.Lerp(Hex("#467579"),Hex("#0B1C32"),Mathf.SmoothStep(0,1,y)));
            glow=TextureSprite("Soft lantern light",128,128,(x,y)=>new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),Vector2.one*.5f)*2),2.5f)));
            tree=TextureSprite("Layered spruce silhouette",192,384,(x,y)=>
            {
                float dx=Mathf.Abs(x-.5f), taper=(1-y)*.49f;
                float branch=.66f+.34f*Mathf.Pow(Mathf.Repeat(y*8,1),.7f);
                bool crown=y>.2f && dx<taper*branch+.017f*(1-y)*Mathf.Sin(y*120+x*21);
                bool trunk=y<.72f&&dx<.019f+(1-y)*.017f;
                return crown||trunk?Color.white:new Color(1,1,1,0);
            });
            fern=TextureSprite("Fern silhouette",128,64,(x,y)=>
            {
                float dx=Mathf.Abs(x-.5f), blade=.8f-dx*1.5f;
                float leaf=Mathf.Abs(Mathf.Sin(dx*48+y*9));
                return y<blade && y>blade-.14f && leaf>.25f || dx<.013f&&y<.83f?Color.white:new Color(1,1,1,0);
            });
            rock=TextureSprite("Faceted river stone",96,64,(x,y)=>
            {
                float dx=Mathf.Abs(x-.49f);
                bool inside=y>.08f&&y<.78f-dx*.65f&&dx<.48f-y*.14f;
                return inside?Color.white:new Color(1,1,1,0);
            });
            ridge=TextureSprite("Distant rolling hills",512,128,(x,y)=>y<.4f+.13f*Mathf.Sin(x*13)+.1f*Mathf.Sin(x*27+1)?Color.white:Color.clear);
        }
        public static GameObject SpriteObject(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size,Color color,int order)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=color;sr.sortingOrder=order;
            go.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
            return go;
        }
        public static GameObject Halo(Transform parent,Vector2 position,Vector2 size,Color color,int order)
        {Prepare();return SpriteObject("Lantern aura",parent,glow,position,size,color,order);}
        public static void Build()
        {
            Prepare();var go=new GameObject("Moonlit forest scenery");var scenery=go.AddComponent<PrototypeScenery>();scenery.sceneCamera=Camera.main;scenery.Populate();
        }
        Transform NewLayer(string name,float parallax)
        {
            var root=new GameObject(name).transform;root.SetParent(transform,false);layers.Add(new Layer{root=root,parallax=parallax});return root;
        }
        void Populate()
        {
            var random=new System.Random(417);
            var horizon=NewLayer("Moon and distant hills",.88f);
            SpriteObject("Twilight",horizon,sky,new Vector2(0,7),new Vector2(110,30),Color.white,-90);
            Halo(horizon,new Vector2(5.8f,7.35f),Vector2.one*6,new Color(.57f,.82f,.88f,.26f),-87);
            PrototypeArt.Dot("Moon",horizon,new Vector2(5.8f,7.35f),Vector2.one*1.65f,Hex("#D5E6DF"),-86).GetComponent<SpriteRenderer>().sprite=PrototypeArt.Circle(128);
            for(int i=0;i<4;i++)PrototypeArt.Dot("Moon detail",horizon,new Vector2(5.4f+i*.2f,7.35f+Mathf.Sin(i*3)*.4f),Vector2.one*(.12f+i*.02f),new Color(.5f,.68f,.71f,.22f),-85);
            for(int i=0;i<24;i++)PrototypeArt.Dot("Quiet star",horizon,new Vector2(-25+i*2.3f,6+(float)random.NextDouble()*6),Vector2.one*.025f,new Color(.7f,.87f,.87f,.5f),-84);
            SpriteObject("Far hillside",horizon,ridge,new Vector2(8,2.4f),new Vector2(100,10),Hex("#294957"),-83);
            var clouds=NewLayer("SimpleSky drifting clouds",.8f);
            for(int i=0;i<9;i++)PrototypeImportedArt.Model("cloud"+(i%3+1),clouds,new Vector2(-24+i*12,8.5f+Mathf.Sin(i*2)*1.4f),new Vector2(10+i%3*2,2.7f),new Color(.39f,.56f,.58f,.15f),-82);
            for(int layer=0;layer<3;layer++)
            {
                var root=NewLayer("Forest depth "+layer,layer==0?.65f:layer==1?.38f:.12f);
                Color c=Hex(layer==0?"#254753":layer==1?"#18383F":"#102C30");
                float step=layer==0?3.1f:layer==1?4.6f:7.5f;
                for(float x=-45;x<195;x+=step)
                {
                    // Small clearings expose the sky and interrupt the repeated silhouette wall.
                    if((x>36&&x<49)||(x>90&&x<103))continue;
                    float h=layer==0?4+(float)random.NextDouble()*5:6+(float)random.NextDouble()*8;
                    float width=h*(.35f+(float)random.NextDouble()*.12f);
                    SpriteObject("Spruce",root,tree,new Vector2(x+(float)random.NextDouble()*2,h*.5f-.5f),new Vector2(width,h),c,-75+layer*10);
                }
                // Long, transparent pools of light separate the tree silhouettes.
                for(int i=0;i<9;i++)Halo(root,new Vector2(-15+i*24,1.5f+layer*.65f),new Vector2(30,2.8f),new Color(.39f,.67f,.66f,layer==2?.08f:.18f),-74+layer*10);
            }
            var edge=NewLayer("Forest floor plants",0);
            for(float x=-9;x<163;x+=1.6f)
            {
                if(InGap(x))continue;
                float h=.25f+(float)random.NextDouble()*.6f;
                SpriteObject("Fern",edge,fern,new Vector2(x,h*.45f),new Vector2(h*2,h),Hex("#367069"),-3);
                if(random.NextDouble()>.55)SpriteObject("Moss stone",edge,rock,new Vector2(x+.6f,.15f),new Vector2(.7f,.43f),Hex("#345454"),-4);
            }
            for(int i=0;i<65;i++)
            {
                var origin=new Vector2(-8+i*2.7f,.5f+(float)random.NextDouble()*5);
                var mote=Halo(edge,origin,Vector2.one*.16f,new Color(.83f,.92f,.6f,.8f),-2);
                motes.Add(new LightMote{root=mote.transform,renderer=mote.GetComponent<SpriteRenderer>(),origin=origin,phase=i*2.17f});
            }
        }
        static bool InGap(float x)=>(x>38&&x<42)||(x>91&&x<95);
        public static void DressGround(Transform parent,float a,float b,bool modeled=false)
        {
            Prepare();
            if(!modeled){PrototypeArt.Block("Moss lit edge",parent,new Vector2((a+b)/2,.02f),new Vector2(b-a,.10f),Hex("#89A879"),3);
            PrototypeArt.Block("Root soil seam",parent,new Vector2((a+b)/2,-.18f),new Vector2(b-a,.28f),Hex("#3B5042"),1);}
            for(float x=a+.25f;x<b-.2f;x+=.43f)
            {
                float h=.06f+Mathf.Abs(Mathf.Sin(x*5.2f))*.17f;
                var blade=PrototypeArt.Block("Grass tip",parent,new Vector2(x,h*.5f+.055f),new Vector2(.035f,h),Hex("#6E9974"),4);
                blade.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(x*8)*22);
            }
            if(modeled)return;
            for(float x=a+.7f;x<b-.7f;x+=1.9f)
            {
                float y=-.5f-Mathf.Abs(Mathf.Sin(x*2))*.7f;
                SpriteObject("Soil stone",parent,rock,new Vector2(x,y),new Vector2(.65f,.35f),Hex("#283F40"),1);
                var root=PrototypeArt.Block("Hanging root",parent,new Vector2(x,-.38f),new Vector2(.055f,.5f),Hex("#4C5D45"),2);
                root.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(x)*28);
            }
        }
        public static void DressLedge(GameObject ledge)
        {
            // Parent is scaled to its collider's dimensions; normalized detail stays inside the ledge.
            PrototypeArt.Block("Ledge moss",ledge.transform,new Vector2(0,.42f),new Vector2(1,.18f),Hex("#8AA376"),4);
            for(int i=0;i<6;i++)PrototypeArt.Block("Ledge bark",ledge.transform,new Vector2(-.4f+i*.15f,-.12f),new Vector2(.065f,.2f),Hex("#31453D"),3);
        }
        void LateUpdate()
        {
            if(sceneCamera==null)return;
            foreach(var layer in layers)layer.root.localPosition=new Vector3(sceneCamera.transform.position.x*layer.parallax+(layer.root.name=="SimpleSky drifting clouds"?Mathf.Sin(Time.time*.035f)*2:0),0,0);
            float time=Time.time;
            foreach(var mote in motes)
            {
                mote.root.localPosition=mote.origin+new Vector3(Mathf.Sin(time*.35f+mote.phase)*.35f,Mathf.Sin(time*.6f+mote.phase)*.2f,0);
                var c=mote.renderer.color;c.a=.42f+.3f*Mathf.Sin(time*1.1f+mote.phase);mote.renderer.color=c;
            }
        }
    }
}
