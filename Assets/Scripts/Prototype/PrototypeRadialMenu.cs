using MPUIKIT;
using UnityEngine;
using UnityEngine.UI;

namespace ForestGunPrototype
{
    // Presentation only. PrototypePlayer owns real-pointer selection, Q release and Esc cancel.
    public sealed class PrototypeRadialMenu : MonoBehaviour
    {
        Canvas canvas;
        CanvasScaler scaler;
        Font bodyFont, headingFont, numberFont;
        Text center, hint, centerHint;
        MPImageBasic cursor;
        readonly MPImageBasic[] cards = new MPImageBasic[PrototypeCatalog.Count];
        readonly MPImageBasic[] markers = new MPImageBasic[PrototypeCatalog.Count];
        readonly MPImageBasic[] bars = new MPImageBasic[4];
        readonly Text[] names = new Text[PrototypeCatalog.Count], counts = new Text[PrototypeCatalog.Count];
        readonly RawImage[] icons = new RawImage[PrototypeCatalog.Count];
        readonly GameObject[] emptyBorders = new GameObject[PrototypeCatalog.Count];
        PrototypeGame G => PrototypeGame.Instance;

        void Awake()
        {
            bodyFont=PrototypeTheme.BodyFont(); headingFont=PrototypeTheme.HeadingFont(); numberFont=PrototypeTheme.NumberFont();
            var root=new GameObject("Courier weapon wheel",typeof(RectTransform));root.transform.SetParent(transform,false);
            canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            var ink=PrototypeTheme.Ink;ink.a=.88f;
            Shape("Scrim",new Vector2(640,360),new Vector2(6000,6000),DrawShape.Rectangle,ink);
            Shape("Slot guide",new Vector2(640,384),new Vector2(440,356),DrawShape.Circle,PrototypeTheme.Line,1);
            Label("Title",new Vector2(640,55),new Vector2(800,56),"장비 선택",36,PrototypeTheme.Paper,headingFont);
            hint=Label("Input hint",new Vector2(640,103),new Vector2(1000,30),"",16,PrototypeTheme.Muted,bodyFont);
            var seal=Shape("Center marker",new Vector2(640,338),Vector2.one*8,DrawShape.Rectangle,PrototypeTheme.Gold);
            seal.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            center=Label("Selection",new Vector2(640,370),new Vector2(225,42),"",20,PrototypeTheme.Paper,bodyFont);
            centerHint=Label("Center hint",new Vector2(640,407),new Vector2(220,28),"",14,PrototypeTheme.Muted,bodyFont);
            int count=cards.Length;
            float cardWidth=Mathf.Min(220,1020f/Mathf.Max(4,count-1)),cardHeight=Mathf.Min(136,670f/count);
            for(int i=0;i<count;i++)
            {
                float angle=i*2*Mathf.PI/count;
                Vector2 pos=new Vector2(640+Mathf.Sin(angle)*310,390-Mathf.Cos(angle)*195);
                cards[i]=Shape("Weapon card "+i,pos,new Vector2(cardWidth,cardHeight),DrawShape.Rectangle,PrototypeTheme.Surface);
                cards[i].RectangleCornerRadius=Vector4.one*3;cards[i].OutlineWidth=1;cards[i].OutlineColor=PrototypeTheme.Line;
                Texture2D texture=PrototypeTheme.WeaponIcon(i);
                var iconRect=Rect("Weapon icon "+i,pos+new Vector2(0,-28),new Vector2(cardWidth-44,48));
                icons[i]=iconRect.gameObject.AddComponent<RawImage>();icons[i].texture=texture;icons[i].raycastTarget=false;
                if(texture!=null)
                {
                    float fit=Mathf.Min((cardWidth-44)/texture.width,48f/texture.height);
                    iconRect.sizeDelta=new Vector2(texture.width,texture.height)*fit;
                }
                else icons[i].enabled=false;
                names[i]=Label("Weapon name "+i,pos+new Vector2(0,15),new Vector2(cardWidth-12,30),"",17,PrototypeTheme.Paper,bodyFont);
                counts[i]=Label("Ammunition "+i,pos+new Vector2(0,44),new Vector2(cardWidth-12,26),"",18,PrototypeTheme.Muted,numberFont);
                markers[i]=Shape("Selection marker "+i,pos+new Vector2(0,cardHeight/2),Vector2.one*9,DrawShape.Rectangle,PrototypeTheme.Gold);
                markers[i].rectTransform.localRotation=Quaternion.Euler(0,0,45);markers[i].enabled=false;
                var dashed=Rect("Empty ammo border "+i,pos,new Vector2(cardWidth,cardHeight));emptyBorders[i]=dashed.gameObject;
                for(float x=-cardWidth/2+6;x<cardWidth/2-6;x+=13)
                    foreach(float y in new[]{-cardHeight/2,cardHeight/2})
                    {
                        var dash=Shape("Dash",pos+new Vector2(x,y),new Vector2(6,1),DrawShape.Rectangle,PrototypeTheme.Muted);
                        dash.transform.SetParent(dashed,true);
                    }
                dashed.gameObject.SetActive(false);
            }
            Label("Cancel",new Vector2(640,680),new Vector2(1000,28),"Esc · 취소 / 현재 무기 유지",14,PrototypeTheme.Muted,bodyFont);
            cursor=Shape("Pointer",new Vector2(640,360),Vector2.one*7,DrawShape.Circle,PrototypeTheme.Gold);
            for(int i=0;i<4;i++)bars[i]=Shape("Letterbox "+i,Vector2.zero,Vector2.zero,DrawShape.Rectangle,Color.black);
            canvas.enabled=false;
        }

        RectTransform Rect(string name,Vector2 position,Vector2 size)
        {
            var node=new GameObject(name,typeof(RectTransform));node.transform.SetParent(canvas.transform,false);
            var rect=(RectTransform)node.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
            rect.anchoredPosition=new Vector2(position.x-640,360-position.y);rect.sizeDelta=size;return rect;
        }
        MPImageBasic Shape(string name,Vector2 pos,Vector2 size,DrawShape shape,Color color,float stroke=0)
        {
            var image=Rect(name,pos,size).gameObject.AddComponent<MPImageBasic>();image.Shape=shape;image.color=color;
            image.StrokeWidth=stroke;image.raycastTarget=false;return image;
        }
        Text Label(string name,Vector2 pos,Vector2 size,string value,int fontSize,Color color,Font font)
        {
            var label=Rect(name,pos,size).gameObject.AddComponent<Text>();label.font=font;label.text=value;label.fontSize=fontSize;
            label.color=color;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return label;
        }
        void LateUpdate()
        {
            bool visible=G!=null&&G.Player!=null&&G.Mode==GameMode.WeaponWheel;canvas.enabled=visible;if(!visible)return;
            scaler.scaleFactor=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float extraX=Mathf.Max(0,(Screen.width/scaler.scaleFactor-1280)/2),extraY=Mathf.Max(0,(Screen.height/scaler.scaleFactor-720)/2);
            SetBar(0,new Vector2(-640-extraX/2,0),new Vector2(extraX,720+2*extraY));
            SetBar(1,new Vector2(640+extraX/2,0),new Vector2(extraX,720+2*extraY));
            SetBar(2,new Vector2(0,360+extraY/2),new Vector2(1280,extraY));
            SetBar(3,new Vector2(0,-360-extraY/2),new Vector2(1280,extraY));
            var p=G.Player;int selected=p.WheelHoverIndex,active=selected<0?p.ActiveWeapon:selected;
            hint.text=PrototypeInput.Label(GameAction.Wheel)+" 유지 · 마우스로 선택 · 놓아서 장착";
            for(int i=0;i<cards.Length;i++)
            {
                bool unlocked=p.UnlockedWeapons[i],hover=i==selected,melee=i==PrototypeCatalog.Melee;
                bool empty=unlocked&&!melee&&p.Magazines[i]+p.Ammunition[i]==0;
                cards[i].color=hover?PrototypeTheme.Selected:PrototypeTheme.Surface;
                cards[i].OutlineWidth=hover?2:1;cards[i].OutlineColor=hover?PrototypeTheme.Gold:PrototypeTheme.Line;
                markers[i].enabled=hover;emptyBorders[i].SetActive(empty&&!hover);
                names[i].text=p.Definitions[i].shortName+(unlocked&&!melee?" Mk."+PrototypeSave.Data.models[i]:"");
                names[i].color=unlocked?PrototypeTheme.Paper:PrototypeTheme.Muted;
                counts[i].text=melee?"":unlocked?p.Magazines[i]+" / "+p.Ammunition[i]:"미획득";
                counts[i].font=unlocked?numberFont:bodyFont;counts[i].fontSize=unlocked?18:15;
                counts[i].color=empty?PrototypeTheme.Danger:PrototypeTheme.Muted;
                icons[i].color=unlocked?Color.white:new Color(.32f,.42f,.44f,.65f);
            }
            center.text=selected<0?"현재 장비 유지":p.CanSelect(active)?p.Definitions[active].shortName:p.UnlockedWeapons[active]?"탄약 없음":"미획득";
            centerHint.text=selected<0?"중앙에서 놓으면 유지":p.CanSelect(active)?PrototypeInput.Label(GameAction.Wheel)+"를 놓아 장착":"현재 무기 유지";
            cursor.enabled=p.WheelCursor.magnitude>=65;cursor.rectTransform.anchoredPosition=p.WheelCursor;
        }
        void SetBar(int index,Vector2 position,Vector2 size)
        {
            bars[index].rectTransform.anchoredPosition=position;bars[index].rectTransform.sizeDelta=size;
            bars[index].enabled=size.x>.1f&&size.y>.1f;
        }
        void OnDestroy(){Destroy(bodyFont);Destroy(headingFont);Destroy(numberFont);}
    }
}
