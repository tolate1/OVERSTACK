using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Overstack {
    public sealed partial class ExpeditionScene {
        // U1.3: retained-mode native uGUI. The domain remains the single owner
        // of items, reveal state, equipped gear, quotes and wallet settlement.
        Canvas uiCanvas;
        RectTransform uiRoot,uiPage,uiGhost,uiDrop,uiMarker,uiMerchantMarker,uiDragSource;
        Text uiMerchantMarkerText;
        RectTransform uiStickBase,uiStickKnob;
        Sprite stickRing,stickDot;
        Texture2D ringTexture,dotTexture;
        string uiGhostShape;
        Color uiSourceColor;
        Font uiFont;
        string uiScreen="";
        bool uiDirty=true;
        float uiScale=1,receiptStarted;
        Rect uiSafe;
        readonly Dictionary<string,Texture2D> uiTextures=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,RectTransform> uiGrids=new Dictionary<string,RectTransform>();
        readonly HashSet<string> uiRevealAnimation=new HashSet<string>();
        Item uiDragItem;
        string uiDragFrom;
        int uiDragPointer=int.MinValue;
        Vector2 uiGrab,uiPointer;
        bool uiDragRotate;
        Text uiHp,uiStatus,uiCargo,uiDashText,uiMarkerText,uiNotice,uiReceiptTotal;
        RectTransform uiHpFill,uiTransferFill;
        GameObject uiCrateButton,uiTraderButton,uiNextButton,uiBonusButton,uiSupplyButton,uiDashButton,uiTransferBar;
        Button uiDashControl;
        float uiHpDisplayed=1;
        static readonly Color Ink=new Color32(231,235,222,255),Muted=new Color32(155,174,164,255),
            PanelColor=new Color32(24,33,30,250),Card=new Color32(37,49,43,255),
            Seam=new Color32(75,95,84,255),Accent=new Color32(193,215,164,255),
            Gold=new Color32(231,197,129,255),Danger=new Color32(242,140,111,255);
        static readonly Color[] RarityColors={new Color32(155,172,165,255),new Color32(140,193,142,255),new Color32(176,155,220,255),new Color32(231,190,103,255)};
        static readonly string[] RarityNames={"Обычный","Необычный","Редкий","Легендарный"};
        static Color Fade(Color c,float alpha){c.a=alpha;return c;}
        void InitNativeUI(){
            var obj=new GameObject("OVERSTACK Native UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            obj.transform.SetParent(transform,false);
            uiCanvas=obj.GetComponent<Canvas>();uiCanvas.renderMode=RenderMode.ScreenSpaceOverlay;uiCanvas.sortingOrder=20;
            var scaler=obj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=1;
            uiFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiRoot=new GameObject("Portrait safe area",typeof(RectTransform)).GetComponent<RectTransform>();
            uiRoot.SetParent(obj.transform,false);uiRoot.anchorMin=uiRoot.anchorMax=new Vector2(.5f,.5f);uiRoot.pivot=new Vector2(.5f,.5f);uiRoot.sizeDelta=new Vector2(360,640);
            if(EventSystem.current==null){var ev=new GameObject("Native Input",typeof(EventSystem),typeof(StandaloneInputModule));ev.transform.SetParent(transform,false);}
            LayoutNativeUI();
        }
        void LayoutNativeUI(){
            var safe=Screen.safeArea;if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,Math.Max(1,Screen.width),Math.Max(1,Screen.height));
            uiSafe=safe;uiScale=Mathf.Max(.01f,Mathf.Min(safe.width/360f,safe.height/640f));
            uiRoot.localScale=Vector3.one*uiScale;uiRoot.anchoredPosition=safe.center-new Vector2(Screen.width/2f,Screen.height/2f);
        }
        RectTransform Place(Transform parent,string name,float x,float y,float w,float h){
            var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();t.SetParent(parent,false);
            t.anchorMin=t.anchorMax=new Vector2(0,1);t.pivot=new Vector2(0,1);t.anchoredPosition=new Vector2(x,-y);t.sizeDelta=new Vector2(w,h);return t;
        }
        Image Fill(RectTransform t,Color c,bool raycast=false){
            var img=t.gameObject.AddComponent<Image>();img.color=c;img.raycastTarget=raycast;return img;
        }
        RectTransform Block(Transform parent,string name,float x,float y,float w,float h,Color c,bool raycast=false){
            var t=Place(parent,name,x,y,w,h);Fill(t,c,raycast);return t;
        }
        Text Label(Transform parent,string value,float x,float y,float w,float h,int size=14,Color? color=null,TextAnchor anchor=TextAnchor.MiddleLeft,bool bold=false){
            var t=Place(parent,"Text",x,y,w,h);var label=t.gameObject.AddComponent<Text>();
            label.font=uiFont;label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;label.text=value;
            label.color=color??Ink;label.alignment=anchor;label.raycastTarget=false;label.supportRichText=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;return label;
        }
        Button ButtonAt(Transform parent,string caption,float x,float y,float w,float h,Action action,bool primary=false,bool enabled=true,int fontSize=14){
            var t=Place(parent,"Button "+caption,x,y,w,h);var image=Fill(t,primary?Accent:Card,true);
            var button=t.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.94f,.99f,.94f);
            colors.pressedColor=new Color(.75f,.84f,.72f);colors.disabledColor=new Color(.50f,.56f,.51f,.72f);colors.fadeDuration=.10f;button.colors=colors;
            var nav=button.navigation;nav.mode=Navigation.Mode.None;button.navigation=nav;
            Label(t,caption,5,0,w-10,h,fontSize,primary?new Color32(28,43,31,255):Ink,TextAnchor.MiddleCenter,true);
            button.interactable=enabled;button.onClick.AddListener(()=>{action();uiDirty=true;});return button;
        }
        RectTransform Bar(Transform parent,float x,float y,float w,float h,Color color,float fraction){
            var t=Block(parent,"Track",x,y,w,h,new Color32(54,69,61,255));
            var fill=Block(t,"Fill",0,0,w*Mathf.Clamp01(fraction),h,color);return fill;
        }
        void BarValue(RectTransform t,float w,float f){if(t)t.sizeDelta=new Vector2(w*Mathf.Clamp01(f),t.sizeDelta.y);}
        void Rule(Transform p,float y,float x=16,float w=328){Block(p,"Rule",x,y,w,1,Seam);}
        void Panel(){Block(uiPage,"Screen panel",0,0,360,640,PanelColor,true);}
        void Header(string title,string subtitle,Action back=null){
            if(back!=null)ButtonAt(uiPage,"‹",12,10,44,44,back,false,true,24);
            float x=back==null?16:66;
            Label(uiPage,title,x,9,344-x,29,21,Ink,TextAnchor.MiddleLeft,true);
            Label(uiPage,subtitle,x,38,344-x,18,11,Muted);
            Rule(uiPage,64);
        }
        void Notice(float y=608){uiNotice=Label(uiPage,message,16,y,328,28,12,Danger,TextAnchor.MiddleCenter);}
        Texture2D Icon(string key){
            if(!uiTextures.TryGetValue(key,out var tex)){tex=Resources.Load<Texture2D>("Icons/"+key);uiTextures[key]=tex;}return tex;
        }
        void Picture(Transform parent,string key,float x,float y,float w,float h,bool rotate=false){
            var tex=Icon(key);if(!tex)return;
            float aw=rotate?tex.height:tex.width,ah=rotate?tex.width:tex.height;
            float s=Mathf.Min(w/aw,h/ah);
            // Rotate the rendered image, not its inventory footprint.
            var outer=Place(parent,"Icon fit",x+(w-aw*s)/2,y+(h-ah*s)/2,aw*s,ah*s);
            var t=Place(outer,"Mesh-derived icon",0,0,tex.width*s,tex.height*s);
            if(rotate){t.pivot=new Vector2(.5f,.5f);t.anchorMin=t.anchorMax=new Vector2(.5f,.5f);t.anchoredPosition=Vector2.zero;t.localRotation=Quaternion.Euler(0,0,90);}
            var image=t.gameObject.AddComponent<RawImage>();image.texture=tex;image.raycastTarget=false;
        }
        static bool IconTurn(Item p){
            // Authored long objects use their natural portrait orientation;
            // other non-square pieces use landscape.
            return p.kind=="rod"||p.kind=="cable507"?p.w>p.h:p.kind=="drive"&&p.h>p.w;
        }
        RectTransform ScrollBody(float x,float y,float w,float h,float contentHeight){
            var root=Place(uiPage,"Scroll",x,y,w,h);
            var viewport=Block(root,"Viewport",0,0,w,h,new Color(0,0,0,0),true);viewport.gameObject.AddComponent<RectMask2D>();
            var content=Place(viewport,"Content",0,0,w,Mathf.Max(h,contentHeight));
            var scrollRect=root.gameObject.AddComponent<ScrollRect>();scrollRect.viewport=viewport;scrollRect.content=content;scrollRect.horizontal=false;
            scrollRect.vertical=true;scrollRect.movementType=ScrollRect.MovementType.Clamped;scrollRect.scrollSensitivity=26;scrollRect.verticalNormalizedPosition=1;
            return content;
        }
        void LateUpdate(){
            if(cam==null)return;if(!uiRoot)InitNativeUI();
            if(uiSafe!=Screen.safeArea&&uiDragItem!=null){NativeCancelDrag();uiDirty=true;}
            LayoutNativeUI();
            if(uiScreen!=screen){NativeCancelDrag();uiDirty=true;uiScreen=screen;if(screen=="receipt")receiptStarted=Time.unscaledTime;}
            if(uiDirty&&uiDragItem==null){uiDirty=false;BuildNativePage();}
            if(uiNotice)uiNotice.text=message??"";
            if(screen=="world")UpdateWorldUI();
            if(screen=="receipt"&&uiReceiptTotal&&R?.trade!=null){
                float p=Mathf.Clamp01((Time.unscaledTime-receiptStarted)/.7f);
                int total=R.trade.amount+R.trade.bonus;
                uiReceiptTotal.text="+"+(p>=1?total:Mathf.RoundToInt(total*Mathf.SmoothStep(0,1,p)))+" кр.";
            }
            if(uiDragItem!=null&&Input.GetKeyDown(KeyCode.R)){uiDragRotate=!uiDragRotate;UpdateNativeDrag(uiPointer);}
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(uiDragItem!=null){NativeCancelDrag();uiDirty=true;}
                else if(screen=="cargo"||screen=="cargoOnly"||screen=="trade"){screen=screen=="cargoOnly"?"pause":"world";uiDirty=true;}
            }
        }
        void BuildNativePage(){
            if(uiPage){uiPage.gameObject.SetActive(false);Destroy(uiPage.gameObject);}
            uiGrids.Clear();uiPage=Place(uiRoot,screen,0,0,360,640);
            uiNotice=null;uiReceiptTotal=null;
            switch(screen){
                case "world":BuildWorldUI();break;
                case "opening":Label(uiPage,"ВСКРЫТИЕ КОНТЕЙНЕРА",20,558,320,36,13,Ink,TextAnchor.MiddleCenter,true);break;
                case "home":BuildHome();break;
                case "hangar":BuildHangarUI();break;
                case "cargo":BuildCargo(true);break;
                case "cargoOnly":BuildCargo(false);break;
                case "reward":BuildReward();break;
                case "supply":BuildSupply();break;
                case "trade":BuildTrade();break;
                case "receipt":BuildReceipt();break;
                case "pause":BuildPause();break;
                case "debrief":BuildDebrief();break;
                case "settleError":
                    Panel();Header("Расчёт приостановлен","Груз и баланс не изменены");
                    Label(uiPage,message,16,96,328,95,15,Danger);
                    ButtonAt(uiPage,"Повторить расчёт",16,536,328,48,()=>screen="world",true);break;
                case "error":Panel();Header("Ошибка сохранения","Исходные файлы оставлены без изменений");Label(uiPage,message,16,84,328,190,15,Danger);break;
            }
        }
        void BuildHome(){
            Panel();Label(uiPage,"O V E R S T A C K",18,36,324,52,29,Ink,TextAnchor.MiddleLeft,true);
            Label(uiPage,"ЭКСПЕДИЦИОННЫЙ КОМПЛЕКС",20,91,320,24,12,Muted);
            Rule(uiPage,126,20,320);
            Label(uiPage,"БАНКОВСКИЙ БАЛАНС",20,144,320,22,11,Muted);
            Label(uiPage,profile.credits+" кр.",20,165,320,52,34,Gold,TextAnchor.MiddleLeft,true);
            if(R==null){
                Label(uiPage,"Контракт экспедиции",20,235,320,26,17,Ink,TextAnchor.MiddleLeft,true);
                for(int i=0;i<contracts.Length;i++){int index=i;ButtonAt(uiPage,contractNames[i],20+(i%2)*164,272+(i/2)*50,156,44,()=>contractIndex=index,i==contractIndex);}
                string[] info={"Обычная экспедиция без дополнительных условий.","Премия за подходящую сделку: 180 кр.","Премия 350 кр. за достаточный объём продажи.","Премия 700 кр. за крупную дальнюю сделку."};
                Label(uiPage,info[contractIndex],20,379,320,56,14,Muted);
                ButtonAt(uiPage,"Начать экспедицию",20,482,320,50,StartRun,true);
            }else{
                Label(uiPage,"Сохранённая экспедиция",20,246,320,30,17,Ink,TextAnchor.MiddleLeft,true);
                Label(uiPage,"Сектор "+R.room+" · Груз "+R.cargo.Value+" кр.",20,278,320,32,14,Muted);
                ButtonAt(uiPage,R.phase=="dead"||R.phase=="complete"?"Открыть отчёт":"Продолжить экспедицию",20,482,320,50,ResumeRun,true);
            }
            ButtonAt(uiPage,"Ангар",20,542,320,48,Hangar);Notice();
        }
        Sprite StickSprite(bool ring){
            var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
            var pixels=new Color32[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));
                float a=ring?Mathf.Clamp01(30-d)*Mathf.Clamp01(d-26):Mathf.Clamp01(29-d);
                pixels[y*64+x]=new Color32(220,239,210,(byte)Mathf.RoundToInt(a*255));
            }
            tex.SetPixels32(pixels);tex.Apply();tex.wrapMode=TextureWrapMode.Clamp;
            if(ring)ringTexture=tex;else dotTexture=tex;
            return Sprite.Create(tex,new Rect(0,0,64,64),new Vector2(.5f,.5f));
        }
        void BuildWorldUI(){
            var top=Block(uiPage,"HUD",8,8,344,72,Fade(PanelColor,.94f));
            Label(top,"СЕКТОР "+R.room.ToString("00")+" / 16",10,4,126,18,11,Muted);
            Label(top,BiomeNames[Mathf.Clamp((R.room-1)/4,0,4)],138,4,143,18,12,Ink);
            uiHp=Label(top,"",10,23,200,20,14,Ink,TextAnchor.MiddleLeft,true);
            uiHpFill=Bar(top,10,46,263,7,Accent,1);
            uiCargo=Label(top,"",10,53,275,17,11,Muted);
            ButtonAt(top,"Ⅱ",288,8,46,44,()=>{screen="pause";ProfileStore.Write(profile);},false,true,18);
            uiStatus=Label(uiPage,"",12,84,336,38,12,Ink,TextAnchor.UpperCenter,true);
            uiMarker=Block(uiPage,"World marker",0,0,116,24,Fade(PanelColor,.87f));uiMarkerText=Label(uiMarker,"",4,0,108,24,11,Ink,TextAnchor.MiddleCenter,true);
            uiMerchantMarker=Block(uiPage,"Merchant marker",0,0,116,24,Fade(PanelColor,.87f));uiMerchantMarkerText=Label(uiMerchantMarker,"",4,0,108,24,11,Gold,TextAnchor.MiddleCenter,true);
            uiTransferBar=Block(uiPage,"Transfer panel",8,560,344,62,Fade(PanelColor,.94f)).gameObject;
            uiTransferFill=Bar(uiTransferBar.transform,10,42,324,8,Accent,0);
            Label(uiTransferBar.transform,"ПЕРЕДАЧА ГРУЗА",10,7,324,24,12,Ink,TextAnchor.MiddleCenter,true);
            uiCrateButton=ButtonAt(uiPage,"Контейнер",8,526,168,44,OpenCrate,true).gameObject;
            uiTraderButton=ButtonAt(uiPage,"Торговля",184,526,168,44,OpenTrade,true).gameObject;
            uiNextButton=ButtonAt(uiPage,R.room==16?"Завершить экспедицию":"Следующий сектор",8,580,344,44,Next).gameObject;
            uiBonusButton=ButtonAt(uiPage,"Доп. волна",8,476,168,44,Bonus).gameObject;
            uiSupplyButton=ButtonAt(uiPage,"Снабжение",184,476,168,44,OpenSupply).gameObject;
            uiDashControl=ButtonAt(uiPage,"Рывок",260,498,92,52,Dash,true);
            uiDashButton=uiDashControl.gameObject;uiDashText=uiDashControl.GetComponentInChildren<Text>();
            if(!stickRing)stickRing=StickSprite(true);if(!stickDot)stickDot=StickSprite(false);
            uiStickBase=Place(uiPage,"Floating movement ring",0,0,76,76);var ring=Fill(uiStickBase,new Color(1,1,1,.28f));ring.sprite=stickRing;
            uiStickKnob=Place(uiStickBase,"Movement thumb",24,24,28,28);var dot=Fill(uiStickKnob,new Color(1,1,1,.55f));dot.sprite=stickDot;
            UpdateWorldUI();
        }
        void Marker(Vector3 point,string title,bool merchantMarker=false){
            var marker=merchantMarker?uiMerchantMarker:uiMarker;var label=merchantMarker?uiMerchantMarkerText:uiMarkerText;
            Vector3 pixel=cam.WorldToScreenPoint(point);
            if(pixel.z<0){marker.gameObject.SetActive(false);return;}
            Vector2 local;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(uiPage,pixel,null,out local)){marker.gameObject.SetActive(false);return;}
            marker.gameObject.SetActive(true);
            marker.anchoredPosition=new Vector2(Mathf.Clamp(local.x-58,8,236),Mathf.Clamp(local.y+34,-450,-130));label.text=title;
        }
        void UpdateWorldUI(){
            if(R==null||!uiHp)return;
            bool stick=touchId>=0&&Input.touchCount>0;
            uiStickBase.gameObject.SetActive(stick);
            if(stick){
                RectTransformUtility.ScreenPointToLocalPointInRectangle(uiPage,moveTouch,null,out var origin);
                var delta=Vector2.ClampMagnitude((touchPosition-moveTouch)/Mathf.Max(28,Screen.height*.07f),1)*24;
                uiStickBase.anchoredPosition=origin-new Vector2(38,-38);uiStickKnob.anchoredPosition=new Vector2(24,-24)+delta;
            }
            uiHp.text=Mathf.CeilToInt(R.hp)+" / "+CombatRules.MaxHp(R)+" HP";
            uiHpDisplayed=Mathf.MoveTowards(uiHpDisplayed,R.hp/CombatRules.MaxHp(R),Time.unscaledDeltaTime*2.7f);BarValue(uiHpFill,263,uiHpDisplayed);
            uiCargo.text="Груз "+R.cargo.Value+" кр.  ·  Осколки "+R.shards;
            bool pending=tradePending,exit=R.phase=="exit"&&!pending,combat=R.phase=="combat"||pending;
            bool crate=exit&&Near(CratePosition(),1.18f),trader=exit&&Rules.Buyer(R.room)!=null&&R.trade==null;
            uiCrateButton.SetActive(crate);uiTraderButton.SetActive(trader&&Near(TraderPosition(),1.5f));
            uiNextButton.SetActive(exit);uiBonusButton.SetActive(exit&&!R.bonusUsed&&R.room!=16);
            uiSupplyButton.SetActive(exit&&R.room%4==2);uiDashButton.SetActive(combat);
            uiDashControl.interactable=R.dashClock<=0;uiDashText.text=R.dashClock<=0?"Рывок":R.dashClock.ToString("0.0")+" с";
            uiTransferBar.SetActive(pending);uiMarker.gameObject.SetActive(false);uiMerchantMarker.gameObject.SetActive(false);
            if(pending){
                var t=R.trade;uiStatus.text=t.Blocked?"Связь потеряна · реле "+(t.relayDone+1)+"/"+t.relays:"Погрузка "+Mathf.RoundToInt(t.held/t.required*100)+"%";
                BarValue(uiTransferFill,324,t.Blocked?t.relayHeld/1.2f:t.held/t.required);
                Marker(t.Blocked?RelayPosition(t.relayDone):DockPosition(),t.Blocked?"РЕЛЕ СВЯЗИ":"ПОГРУЗКА");
            }else if(exit){
                uiStatus.text=trader?"Торговец в секторе · проверь предложения":"Сектор зачищен · исследуй контейнер";
                if(trader)Marker(TraderPosition(),"ТОРГОВЕЦ",true);
                if(R.crate.hold.items.Count>0)Marker(CratePosition(),R.crate.opened?"КОНТЕЙНЕР":"СИГНАЛ ГРУЗА");
            }else{
                uiStatus.text="Враги "+R.enemies.Count+(R.reserve.Count>0?" · подкрепление "+R.reserve.Count:"");
            }
        }
        string CrateName()=>R.crate.family=="boss"?"Трофейный контейнер":R.crate.family=="sealed"?"Герметичный контейнер":R.crate.family=="industrial"?"Промышленный контейнер":"Контейнер снабжения";
        Hold HoldAt(string location)=>location=="crate"?R.crate.hold:R.cargo;
        void BuildCargo(bool both){
            Panel();Header(both?CrateName():"Грузовой отсек","Сектор "+R.room.ToString("00")+" · "+R.cargo.Value+" кр.",()=>{NativeCancelDrag();screen=both?"world":"pause";});
            if(both){
                int unknown=R.crate.hold.items.Count(p=>!R.crate.revealed.Contains(p.id));
                Label(uiPage,unknown>0?"СКАНИРОВАНИЕ · "+unknown+" НЕИЗВЕСТНЫХ":"КОНТЕЙНЕР · "+R.crate.hold.items.Count+" ПРЕДМЕТОВ",16,70,222,24,11,Muted,TextAnchor.MiddleLeft,true);
                ButtonAt(uiPage,"Раскрыть всё",244,70,100,34,()=>Reveal(true),false,unknown>0,11);
                InventoryGrid(R.crate.hold,"crate",102,38,true,false);
                Rule(uiPage,267);
            }
            Label(uiPage,"ТРЮМ · "+R.cargo.Cells+" / "+(R.cargo.width*R.cargo.height)+" ЯЧЕЕК",16,both?272:80,328,24,12,Muted,TextAnchor.MiddleLeft,true);
            InventoryGrid(R.cargo,"cargo",both?300:112,40,false,false);
            float y=both?506:332;
            var selected=selectedId==null||selectedHold==null?null:HoldAt(selectedHold).items.Find(p=>p.id==selectedId);
            if(selected!=null){
                Label(uiPage,selected.name+" · "+selected.w+"×"+selected.h,16,y,328,22,15,Ink,TextAnchor.MiddleLeft,true);
                Label(uiPage,RarityNames[selected.rarity]+" · "+selected.value+" кр.",16,y+22,328,20,12,RarityColors[selected.rarity]);
            }else Label(uiPage,"Перетащи предмет или выбери его нажатием.",16,y,328,40,13,Muted);
            ButtonAt(uiPage,"Повернуть",16,y+48,104,42,()=>{
                if(uiDragItem!=null){uiDragRotate=!uiDragRotate;UpdateNativeDrag(uiPointer);}
                else if(selected!=null)Move(selectedHold,selected.x,selected.y,true);
            },false,selected!=null,12);
            if(both){
                ButtonAt(uiPage,"Перенести",126,y+48,102,42,()=>Move(selectedHold=="crate"?"cargo":"crate"),false,selected!=null,12);
                ButtonAt(uiPage,"Взять всё",234,y+48,110,42,TakeAllNative,true,R.crate.hold.items.Any(p=>R.crate.revealed.Contains(p.id)),12);
            }else ButtonAt(uiPage,"Готово",126,y+48,218,42,()=>screen="pause",true);
            Notice(605);
        }
        void TakeAllNative(){
            if(screen!="cargo"||tradePending)return;
            bool changed=false;int count=0;
            if(Commit(()=>{foreach(var p in R.crate.hold.items.Where(i=>R.crate.revealed.Contains(i.id)).OrderByDescending(i=>i.value/(float)(i.w*i.h)).ToArray())if(Hold.Transfer(R.crate.hold,R.cargo,p.id)){changed=true;count++;}})){
                selectedId=null;selectedHold=null;message=changed?"Перенесено: "+count:"Нет свободного места.";if(changed)Cue("loot-place",.55f);
            }
        }
        void EventAt(GameObject obj,EventTriggerType type,Action<PointerEventData> callback){
            var trigger=obj.GetComponent<EventTrigger>();if(!trigger)trigger=obj.AddComponent<EventTrigger>();
            var entry=new EventTrigger.Entry{eventID=type};entry.callback.AddListener(e=>{if(e is PointerEventData pointer)callback(pointer);});trigger.triggers.Add(entry);
        }
        void InventoryGrid(Hold hold,string location,float y,float cell,bool concealed,bool trade){
            var grid=Block(uiPage,"Grid "+location,(360-hold.width*cell)/2,y,hold.width*cell,hold.height*cell,new Color32(14,24,20,255),true);
            uiGrids[location]=grid;
            for(int gy=0;gy<hold.height;gy++)for(int gx=0;gx<hold.width;gx++){
                int x=gx,yy=gy;
                var tile=Block(grid,"Cell",gx*cell+.5f,gy*cell+.5f,cell-1,cell-1,new Color32(28,40,34,255),true);
                if(!trade)EventAt(tile.gameObject,EventTriggerType.PointerClick,e=>{
                    if(e.button==PointerEventData.InputButton.Left&&uiDragItem==null&&selectedId!=null&&selectedHold!=null){Move(location,x,yy);uiDirty=true;}
                });
            }
            foreach(var p in hold.items){
                bool known=!concealed||R.crate.revealed.Contains(p.id);bool chosen=trade?saleSelection.Contains(p.id):selectedId==p.id;
                var t=Block(grid,"Item "+p.id,p.x*cell+1,p.y*cell+1,p.w*cell-2,p.h*cell-2,known?(chosen?new Color32(72,91,58,255):new Color32(47,64,52,255)):new Color32(35,42,39,255),true);
                var edge=known?RarityColors[p.rarity]:Seam;
                Block(t,"Rarity edge",0,0,t.sizeDelta.x,2,edge);
                if(known){
                    Picture(t,"item_"+p.kind,3,3,t.sizeDelta.x-6,Mathf.Max(8,t.sizeDelta.y-16),IconTurn(p));
                    int value=trade?Rules.Offer(p,Rules.Buyer(R.room)):p.value;
                    Label(t,value.ToString(),2,t.sizeDelta.y-15,t.sizeDelta.x-4,14,10,chosen?Ink:edge,TextAnchor.LowerRight,true);
                    if(chosen)Label(t,"✓",3,1,17,16,12,Accent,TextAnchor.MiddleLeft,true);
                    if(uiRevealAnimation.Remove(p.id)&&!trade)StartCoroutine(RevealItem(t,edge,p.rarity));
                    if(trade)EventAt(t.gameObject,EventTriggerType.PointerClick,e=>{
                        if(e.button!=PointerEventData.InputButton.Left)return;
                        if(!saleSelection.Add(p.id))saleSelection.Remove(p.id);uiDirty=true;
                    });
                    else{
                        EventAt(t.gameObject,EventTriggerType.PointerClick,e=>{if(e.button==PointerEventData.InputButton.Left&&uiDragItem==null){selectedId=p.id;selectedHold=location;uiDirty=true;}});
                        EventAt(t.gameObject,EventTriggerType.BeginDrag,e=>BeginNativeDrag(p,location,t,e));
                        EventAt(t.gameObject,EventTriggerType.Drag,e=>{if(e.pointerId==uiDragPointer)UpdateNativeDrag(e.position);});
                        EventAt(t.gameObject,EventTriggerType.EndDrag,e=>EndNativeDrag(e));
                    }
                }else Label(t,"?",0,0,t.sizeDelta.x,t.sizeDelta.y,20,Muted,TextAnchor.MiddleCenter,true);
            }
        }
        IEnumerator RevealItem(RectTransform t,Color edge,int rarity){
            var g=t.gameObject.AddComponent<CanvasGroup>();g.alpha=0;
            float start=Time.unscaledTime,duration=.18f+rarity*.055f;
            while(t&&Time.unscaledTime-start<duration){float p=(Time.unscaledTime-start)/duration;g.alpha=Mathf.SmoothStep(0,1,p);yield return null;}
            if(g)g.alpha=1;
        }
        void BeginNativeDrag(Item p,string from,RectTransform source,PointerEventData e){
            if(uiDragItem!=null||tradePending||e.button!=PointerEventData.InputButton.Left)return;
            if(from=="crate"&&!R.crate.revealed.Contains(p.id))return;
            selectedId=p.id;selectedHold=from;uiDragItem=p.Copy();uiDragFrom=from;uiDragPointer=e.pointerId;uiDragRotate=false;
            uiDragSource=source;var sourceImage=source.GetComponent<Image>();uiSourceColor=sourceImage.color;sourceImage.color=Fade(uiSourceColor,.38f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(source,e.pressPosition,null,out var point);
            uiGrab=new Vector2(Mathf.Clamp01(point.x/source.rect.width),Mathf.Clamp01(-point.y/source.rect.height));
            UpdateNativeDrag(e.position);
        }
        bool NativeDropPlan(Vector2 point,out string destination,out int x,out int y,out bool valid){
            destination=null;x=y=-1;valid=false;if(uiDragItem==null)return false;
            foreach(var pair in uiGrids){
                var grid=pair.Value;if(!grid||!RectTransformUtility.RectangleContainsScreenPoint(grid,point,null))continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(grid,point,null,out var local);
                var hold=HoldAt(pair.Key);float cell=grid.rect.width/hold.width;
                int w=uiDragRotate?uiDragItem.h:uiDragItem.w,h=uiDragRotate?uiDragItem.w:uiDragItem.h;
                x=Mathf.FloorToInt(local.x/cell)-Mathf.Min(w-1,Mathf.FloorToInt(uiGrab.x*w));
                y=Mathf.FloorToInt(-local.y/cell)-Mathf.Min(h-1,Mathf.FloorToInt(uiGrab.y*h));
                var item=uiDragItem.Copy();item.x=x;item.y=y;item.w=w;item.h=h;destination=pair.Key;valid=hold.Fits(item);return true;
            }
            return false;
        }
        void DropVisual(ref RectTransform obj,Transform parent,string name,float x,float y,float w,float h,Color color){
            if(!obj||obj.parent!=parent){if(obj){obj.gameObject.SetActive(false);Destroy(obj.gameObject);}obj=Block(parent,name,x,y,w,h,color);}
            obj.anchoredPosition=new Vector2(x,-y);obj.sizeDelta=new Vector2(w,h);obj.GetComponent<Image>().color=color;obj.SetAsLastSibling();obj.gameObject.SetActive(true);
        }
        void UpdateNativeDrag(Vector2 point){
            if(uiDragItem==null)return;uiPointer=point;
            int w=uiDragRotate?uiDragItem.h:uiDragItem.w,h=uiDragRotate?uiDragItem.w:uiDragItem.h;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(uiPage,point,null,out var local);
            bool onGrid=NativeDropPlan(point,out var dst,out var x,out var y,out var valid);
            if(onGrid){
                var grid=uiGrids[dst];float cell=grid.rect.width/HoldAt(dst).width;
                DropVisual(ref uiDrop,grid,"Drop footprint",x*cell,y*cell,w*cell,h*cell,valid?new Color(.65f,.91f,.52f,.45f):new Color(.96f,.35f,.25f,.48f));
            }else if(uiDrop)uiDrop.gameObject.SetActive(false);
            float gx=local.x-uiGrab.x*w*38,gy=-local.y-uiGrab.y*h*38;
            DropVisual(ref uiGhost,uiPage,"Carried item",gx,gy,w*38,h*38,new Color(.30f,.44f,.30f,.93f));
            // No per-frame object creation: update the ghost content only on shape changes.
            string shape=uiDragRotate?"Rotated":"Original";
            if(uiGhostShape!=shape){uiGhostShape=shape;
                foreach(Transform child in uiGhost){child.gameObject.SetActive(false);Destroy(child.gameObject);}
                var icon=Place(uiGhost,uiDragRotate?"Rotated":"Original",0,0,w*38,h*38);
                Picture(icon,"item_"+uiDragItem.kind,3,3,w*38-6,h*38-6,IconTurn(uiDragItem)^uiDragRotate);
            }
        }
        void EndNativeDrag(PointerEventData e){
            if(uiDragItem==null||e.pointerId!=uiDragPointer)return;
            bool ok=NativeDropPlan(e.position,out var dst,out var x,out var y,out var valid)&&valid;
            bool rotate=uiDragRotate;string id=uiDragItem.id,from=uiDragFrom;NativeCancelDrag();
            selectedId=id;selectedHold=from;
            if(ok)Move(dst,x,y,rotate);else message="Предмет остался в исходных ячейках.";
            uiDirty=true;
        }
        void NativeCancelDrag(){
            if(uiGhost){uiGhost.gameObject.SetActive(false);Destroy(uiGhost.gameObject);}if(uiDrop){uiDrop.gameObject.SetActive(false);Destroy(uiDrop.gameObject);}
            if(uiDragSource){var img=uiDragSource.GetComponent<Image>();if(img)img.color=uiSourceColor;}
            uiDragSource=null;uiGhostShape=null;uiGhost=null;uiDrop=null;uiDragItem=null;uiDragFrom=null;uiDragPointer=int.MinValue;uiDragRotate=false;
        }
        void BuildTrade(){
            Panel();var b=Rules.Buyer(R.room);Header(b.name,"Покупатель · сектор "+R.room.ToString("00"),()=>screen="world");
            Picture(uiPage,"hauler",12,75,108,86);
            string premium=b.id=="industry"?"+20% за технические детали":b.id=="collector"?"+25% за редкие предметы":b.id=="runner"?"+35% к цене груза":"Базовая цена";
            Label(uiPage,premium,124,80,220,36,14,Accent,TextAnchor.MiddleLeft,true);
            Label(uiPage,b.relays==0?"Безопасная стыковка":b.relays==1?"Помехи · одно реле":"Пиратский рейд · два реле",124,117,220,38,13,Muted);
            Rule(uiPage,166);
            Label(uiPage,"ВЫБЕРИ ПРЕДМЕТЫ",16,172,148,34,11,Muted,TextAnchor.MiddleLeft,true);
            ButtonAt(uiPage,"Все",188,172,72,34,()=>{foreach(var p in R.cargo.items)saleSelection.Add(p.id);},false,true,12);
            ButtonAt(uiPage,"Сброс",266,172,78,34,()=>saleSelection.Clear(),false,true,12);
            InventoryGrid(R.cargo,"cargo",212,38,false,true);
            var q=Rules.Quote(R,saleSelection);int baseValue=q?.lines.Sum(l=>l.baseValue)??0,amount=q?.amount??0,bonus=q?.bonus??0;
            Label(uiPage,"Выбрано "+saleSelection.Count+" · Останется "+(R.cargo.Value-baseValue)+" кр.",16,407,328,24,12,Muted);
            var summary=Block(uiPage,"Quote",16,435,328,110,Card);
            Label(summary,"Цена груза",10,5,200,22,13,Muted);Label(summary,baseValue+" кр.",210,5,108,22,13,Ink,TextAnchor.MiddleRight);
            Label(summary,"Доплата / премия",10,27,200,22,13,Muted);Label(summary,"+"+(amount-baseValue)+" / +"+bonus,210,27,108,22,13,Accent,TextAnchor.MiddleRight);
            Rule(summary,53,10,308);Label(summary,"К получению",10,58,150,29,15,Ink,TextAnchor.MiddleLeft,true);
            Label(summary,(amount+bonus)+" кр.",158,55,160,34,22,Gold,TextAnchor.MiddleRight,true);
            Label(summary,q==null?"Выбери хотя бы один предмет":"Погрузка "+q.required.ToString("0.0")+" с · Реле "+q.relays,10,87,308,18,11,Muted);
            ButtonAt(uiPage,"Начать передачу",16,554,328,46,StartTrade,true,q!=null);Notice();
        }
        void BuildReceipt(){
            Panel();Header("Груз принят","Сделка сохранена · сектор "+R.room.ToString("00"));
            Picture(uiPage,"hauler",16,80,134,108);
            uiReceiptTotal=Label(uiPage,"+"+(R.trade.amount+R.trade.bonus)+" кр.",150,99,194,44,30,Gold,TextAnchor.MiddleRight,true);
            Label(uiPage,"Начислено на баланс",150,144,194,22,12,Muted,TextAnchor.MiddleRight);
            Rule(uiPage,195);
            Label(uiPage,"ПРОДАННЫЕ ПРЕДМЕТЫ",16,202,328,24,12,Muted,TextAnchor.MiddleLeft,true);
            var body=ScrollBody(16,234,328,242,R.trade.lines.Count*34);
            int i=0;foreach(var l in R.trade.lines){
                var row=Block(body,"Receipt row",0,i++*34,328,33,Card);Picture(row,"item_"+l.kind,3,2,38,29);
                Label(row,l.name,47,0,194,33,13,Ink);Label(row,l.value+" кр.",240,0,80,33,13,Gold,TextAnchor.MiddleRight,true);
            }
            Label(uiPage,"Премия контракта: +"+R.trade.bonus+" кр.",16,484,328,23,13,Muted);
            Label(uiPage,"Осталось в трюме: "+R.cargo.Value+" кр.",16,507,328,23,13,Muted);
            Label(uiPage,"Баланс: "+profile.credits+" кр.",16,530,328,29,18,Ink,TextAnchor.MiddleLeft,true);
            ButtonAt(uiPage,"Продолжить",16,576,328,46,()=>screen="world",true);
        }
        void BuildReward(){
            Panel();Header("Сектор зачищен","Выбери один артефакт · текущая экспедиция");
            Label(uiPage,"Сборка",16,76,328,28,17,Ink,TextAnchor.MiddleLeft,true);
            int i=0;foreach(string id in R.offered){
                var a=CombatRules.Artifact(id);if(a==null)continue;string choice=id;
                var t=Block(uiPage,"Artifact offer",16,112+i++*116,328,106,Card);
                Block(t,"Rarity",0,0,3,106,a.weight<=.20?Gold:Accent);
                Label(t,a.name,12,8,216,28,19,Ink,TextAnchor.MiddleLeft,true);
                Label(t,"×"+(R.Stacks(id)+1),240,8,76,28,18,Accent,TextAnchor.MiddleRight,true);
                Label(t,a.description,12,35,304,30,13,Muted);
                ButtonAt(t,"Выбрать",12,66,304,38,()=>ChooseReward(choice),true,true,13);
            }
            Label(uiPage,"Текущие артефакты",16,471,328,23,12,Muted,TextAnchor.MiddleLeft,true);
            var list=string.Join(" · ",R.artifacts.Select(a=>CombatRules.Artifact(a.id)?.name+" ×"+a.count));
            var content=ScrollBody(16,501,328,93,Mathf.Max(93,((list.Length+42)/43)*20));
            Label(content,list.Length==0?"Первый артефакт экспедиции":list,0,0,328,content.sizeDelta.y,13,Muted,TextAnchor.UpperLeft);
            Notice();
        }
        void BuildSupply(){
            Panel();Header("Станция снабжения",R.shards+" осколков",()=>screen="world");
            int i=0;foreach(var o in R.supply){
                var a=CombatRules.Artifact(o.id);if(a==null)continue;string id=o.id;
                var t=Block(uiPage,"Supply offer",16,88+i++*122,328,112,Card);
                Label(t,a.name,12,7,304,29,19,Ink,TextAnchor.MiddleLeft,true);Label(t,a.description,12,37,304,31,13,Muted);
                ButtonAt(t,o.bought?"Куплено":"Купить · "+o.price+" ◇",12,72,304,32,()=>Commit(()=>CombatRules.BuySupply(R,id)),true,!o.bought&&R.shards>=o.price);
            }
            Label(uiPage,"Ремонт корпуса · +25% HP",16,356,328,34,17,Ink,TextAnchor.MiddleLeft,true);
            ButtonAt(uiPage,"Ремонт · "+CombatRules.Price(R,8)+" ◇",16,399,328,46,()=>Commit(()=>CombatRules.Repair(R)),false,!R.repaired&&R.hp<CombatRules.MaxHp(R)&&R.shards>=CombatRules.Price(R,8));
            ButtonAt(uiPage,"Вернуться в сектор",16,554,328,46,()=>screen="world",true);Notice();
        }
        void BuildPause(){
            Panel();Header("Пауза","Экспедиция сохранена");
            ButtonAt(uiPage,"Продолжить",16,112,328,48,()=>screen="world",true);
            if(!tradePending)ButtonAt(uiPage,"Грузовой отсек",16,174,328,48,()=>{selectedId=null;selectedHold=null;screen="cargoOnly";});
            else ButtonAt(uiPage,"Отменить передачу",16,174,328,48,AbortTrade);
            Label(uiPage,"Сборка: "+Rules.Hull(R.hull).name+" / "+R.weapon.ToUpperInvariant(),16,250,328,40,15,Muted);
            Label(uiPage,"Сектор "+R.room+" · "+R.kills+" уничтожено",16,297,328,32,13,Muted);
            ButtonAt(uiPage,"Главное меню",16,552,328,48,()=>{ProfileStore.Write(profile);screen="home";world.gameObject.SetActive(false);});Notice();
        }
        void BuildDebrief(){
            Panel();Header(R.phase=="dead"?"Экспедиция потеряна":"Экспедиция завершена","Сектор "+R.room.ToString("00"));
            Label(uiPage,"Сохранённые кредиты",16,104,328,28,14,Muted);
            Label(uiPage,"+"+R.sales.Sum(s=>s.amount+s.bonus)+" кр.",16,138,328,58,34,Gold,TextAnchor.MiddleLeft,true);
            Rule(uiPage,214);
            Label(uiPage,"Продано: "+R.sales.Sum(s=>s.amount)+" кр.",16,234,328,30,15,Ink);
            Label(uiPage,"Премии: "+R.sales.Sum(s=>s.bonus)+" кр.",16,269,328,30,15,Ink);
            Label(uiPage,"Несданный груз: "+R.cargo.Value+" кр.",16,304,328,30,15,Danger);
            Label(uiPage,"Уничтожено противников: "+R.kills,16,339,328,30,15,Muted);
            ButtonAt(uiPage,"В главное меню",16,554,328,48,()=>{if(Commit(()=>profile.run=null,false)){screen="home";world.gameObject.SetActive(false);}},true);Notice();
        }
        void OnDestroy(){if(stickRing)Destroy(stickRing);if(stickDot)Destroy(stickDot);if(ringTexture)Destroy(ringTexture);if(dotTexture)Destroy(dotTexture);}
        void BuildHangarUI(){
            // The camera renders directly into the upper display window; no
            // screenshot or UI image stands in for the actual rotating craft.
            Block(uiPage,"Hangar header",0,0,360,60,PanelColor,true);
            Header("Ангар",profile.credits+" кр.",()=>{screen="home";if(previewRoot)previewRoot.gameObject.SetActive(false);});
            Block(uiPage,"Hangar console",0,367,360,273,PanelColor,true);
            var hull=Rules.Hulls[viewHull];var key=Rules.Weapons[viewWeapon];int cost=Rules.Prices[viewWeapon];bool owned=profile.owned.Contains(key);
            ButtonAt(uiPage,"‹",12,376,44,44,()=>{viewHull=(viewHull+Rules.Hulls.Length-1)%Rules.Hulls.Length;Hangar();},false,true,22);
            ButtonAt(uiPage,"›",304,376,44,44,()=>{viewHull=(viewHull+1)%Rules.Hulls.Length;Hangar();},false,true,22);
            Label(uiPage,hull.name,60,376,240,26,21,Ink,TextAnchor.MiddleCenter,true);
            Label(uiPage,hull.hp+" HP · "+hull.speed+" скорость · "+hull.damage+" урон",60,402,240,20,11,Muted,TextAnchor.MiddleCenter);
            for(int i=0;i<Rules.Weapons.Length;i++){int index=i;ButtonAt(uiPage,Rules.Weapons[i].ToUpperInvariant(),12+i*114,430,108,40,()=>{viewWeapon=index;Hangar();},i==viewWeapon);}
            Label(uiPage,key=="rail"?"Пробивающий выстрел · 5 с":key=="tesla"?"Цепная молния · 6 с":"Штатное импульсное оружие",16,476,328,24,13,Muted);
            bool equipped=profile.hull==hull.id&&profile.weapon==key;
            Label(uiPage,equipped?"Установлено":owned?"В собственности":"Цена "+cost+" кр. · Баланс "+profile.credits,16,503,328,22,13,owned?Accent:Gold,TextAnchor.MiddleLeft,true);
            ButtonAt(uiPage,"Испытать",16,532,110,44,()=>PreviewFire(key));
            ButtonAt(uiPage,equipped?"Установлено":owned?"Установить":"Купить и установить",134,532,210,44,()=>{
                if(!owned&&profile.credits<cost)return;
                Commit(()=>{if(!owned){profile.credits-=cost;profile.owned.Add(key);}profile.hull=hull.id;profile.weapon=key;},false);
            },true,!equipped&&(owned||profile.credits>=cost),13);
            Label(uiPage,"Просмотр не меняет текущую сборку экспедиции.",16,585,328,22,11,Muted);Notice();
        }
    }
}
