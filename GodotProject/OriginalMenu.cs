using Godot;
using System;
namespace Overstack {
    public partial class ExpeditionGame {
        string settingsReturn="home",restartReturn="home";
        Texture2D BayImage(string hull,string pose){
            foreach(var ext in new[]{"webp","png","jpg"}){
                string path="res://Assets/OriginalArt/bay_"+hull+"_"+pose+"."+ext;
                if(ResourceLoader.Exists(path))return GD.Load<Texture2D>(path);
            }
            throw new InvalidOperationException("Missing original bay art "+hull+"/"+pose);
        }
        Texture2D HomeLandscape()=>GD.Load<Texture2D>("res://Assets/OriginalArt/home_landscape.jpg");
        TextureRect MenuArt(Texture2D tex,float x,float y,float w,float h,bool cover=false){
            // Set IgnoreSize before assigning the texture. Otherwise its intrinsic
            // minimum size clamps Size and Godot does not shrink it afterward.
            var n=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=cover?TextureRect.StretchModeEnum.KeepAspectCovered:TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=Control.MouseFilterEnum.Ignore,Texture=tex};
            page.AddChild(n);n.Position=new Vector2(x,y);n.Size=new Vector2(w,h);
            if(smoke&&(Math.Abs(n.Size.X-w)>.1f||Math.Abs(n.Size.Y-h)>.1f))throw new InvalidOperationException("Menu art size clamped");
            return n;
        }
        void FrontPanel(float x,float y,float width,float height){
            var panel=new Panel{Position=new Vector2(x,y),Size=new Vector2(width,height),MouseFilter=Control.MouseFilterEnum.Ignore};
            var s=new StyleBoxFlat{BgColor=new Color("#202020f5"),BorderColor=new Color("#ffffff25")};s.SetBorderWidthAll(1);s.SetCornerRadiusAll(30);
            panel.AddThemeStyleboxOverride("panel",s);page.AddChild(panel);
        }
        Button FrontButton(string text,float x,float y,float width,float height,Action action,bool primary=false){
            var b=Btn(page,text,x,y,width,height,action,primary);
            foreach(var key in new[]{"normal","hover","pressed","disabled"}){
                Color color=primary?new Color(key=="pressed"?"#d5d5cf":"#eeeee9"):new Color(key=="pressed"?"#363636":"#202020f5");
                var s=new StyleBoxFlat{BgColor=color,BorderColor=new Color("#ffffff25")};s.SetBorderWidthAll(primary?0:1);s.SetCornerRadiusAll(14);
                b.AddThemeStyleboxOverride(key,s);
            }
            b.AddThemeColorOverride("font_color",primary?new Color("#202020"):new Color("#eeeee9"));return b;
        }
        void RouteTrack(float y,int current){
            for(int i=1;i<=16;i++){float h=i==current||i%4==0?7:4;
                Fill(page,22+(i-1)*27.25f,y+(7-h)*.5f,23,h,i==current?new Color("#eeeee9"):i<current?new Color("#b3cfa9"):new Color("#ffffff25"));}
        }
        void RenderOriginalHome(){
            Fill(page,0,0,480,854,new Color("#0b1115"));
            MenuArt(HomeLandscape(),0,0,480,854,true);
            var grad=new Gradient();grad.Offsets=new[]{0f,.26f,.47f,.75f,1f};
            grad.Colors=new[]{new Color("#0b141a8a"),new Color("#10181b00"),new Color("#10181b00"),new Color("#0b1115cc"),new Color("#0b1115")};
            var tex=new GradientTexture2D{Gradient=grad,Width=1,Height=854,FillFrom=Vector2.Zero,FillTo=new Vector2(0,1)};
            var shade=new TextureRect{Texture=tex,Position=Vector2.Zero,Size=new Vector2(480,854),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=TextureRect.StretchModeEnum.Scale,MouseFilter=Control.MouseFilterEnum.Ignore};page.AddChild(shade);
            // Original mark() two angled silhouettes.
            var mark=new Polygon2D{Polygon=new[]{new Vector2(2,25),new Vector2(15,3),new Vector2(27,3),new Vector2(14,25)},Color=new Color("#eeeee9"),Position=new Vector2(20,25)};page.AddChild(mark);
            var mark2=new Polygon2D{Polygon=new[]{new Vector2(15,32),new Vector2(28,10),new Vector2(40,10),new Vector2(27,32)},Color=new Color("#eeeee9"),Position=new Vector2(20,25)};page.AddChild(mark2);
            Text(page,"OVERSTACK",68,22,330,40,31,Colors.White);
            Text(page,"Экспедиция в неизвестность",68,61,340,23,14,new Color("#c1c6c4"));
            FrontButton("⚙",404,18,64,64,()=>{settingsReturn="home";Switch("settings");});
            // 5.08 uses the stationary hull at 8% / 3%, 84% / 66% of
            // a 760:460 diorama, with exact deck and support artwork.
            const float dx=16,dy=126,dw=448,dh=448f*460/760;
            MenuArt(GD.Load<Texture2D>("res://Assets/OriginalArt/launch-support.svg"),dx,dy+dh*.74f,dw,dh);
            MenuArt(GD.Load<Texture2D>("res://Assets/OriginalArt/launch-deck.svg"),dx,dy,dw,dh);
            MenuArt(BayImage(R?.hull??profile.hull,"hangar"),dx+dw*.08f,dy+dh*.03f,dw*.84f,dh*.66f);
            // Screenshot audit: original compact 320x568 home, at the
            // fixed native portrait design scale. Keep real buttons/actions.
            FrontPanel(16,436,448,282);
            BoldHud(Text(page,R==null?"Новый забег":"Экспедиция",34,448,310,47,34,new Color("#f4f4f4")));
            Text(page,R==null?"16 секторов · 4 босса":Rules.Hull(R.hull).name,34,495,310,26,17,new Color("#a0a0a0"));
            var step=BoldHud(Text(page,(((R?.room??1)-1)%16+1).ToString("00"),350,450,98,42,30,new Color("#f4f4f4")));
            step.HorizontalAlignment=HorizontalAlignment.Right;
            var stepCaption=Text(page,"из 16",350,492,98,23,15,new Color("#a0a0a0"));stepCaption.HorizontalAlignment=HorizontalAlignment.Right;
            RouteTrack(532,((R?.room??1)-1)%16+1);
            var play=FrontButton(R==null?"Играть":"Продолжить",34,553,412,72,()=>{if(R==null)Switch("contracts");else Resume();},true);
            play.AddThemeFontSizeOverride("font_size",29);play.AddThemeFontOverride("font",HudBoldFont());play.Alignment=HorizontalAlignment.Left;
            foreach(string k in new[]{"normal","hover","pressed","disabled"})if(play.GetThemeStylebox(k) is StyleBoxFlat box)box.ContentMarginLeft=20;
            var arrow=Text(page,"→",391,553,45,72,32,new Color("#202020"));arrow.HorizontalAlignment=HorizontalAlignment.Center;
            var secondary=FrontButton("",34,640,412,60,()=>{if(R==null)Switch("contracts");else{restartReturn="home";Switch("restart");}});
            Text(page,R==null?"Контракты":"Новый забег",52,640,220,60,20,new Color("#f4f4f4"));
            var sub=Text(page,R==null?"Новые экспедиции":"›",265,640,162,60,14,new Color("#a0a0a0"));sub.HorizontalAlignment=HorizontalAlignment.Right;
            FrontButton("",16,736,218,96,Hangar);MenuArt(BayImage(profile.hull,"thumb"),24,749,66,66);
            BoldHud(Text(page,"Ангар",94,748,130,34,23));Text(page,Rules.Hull(profile.hull).name,94,784,130,28,15,Muted);
            FrontButton("",246,736,218,96,()=>Switch("records"));
            Text(page,"▥",258,749,48,65,33);BoldHud(Text(page,"Рекорды",314,748,140,34,23));Text(page,profile.runs==0?"Нет забегов":"Сектор "+profile.best,314,784,140,28,15,Muted);
        }
        void RenderContracts(){
            Header("Экспедиция","Выбери контракт",()=>Switch("home"));
            string[] names={"Свободная","Курьер","Сборщик","Дальний рейд"};
            for(int i=0;i<4;i++){int j=i;Btn(page,names[i],20,122+i*94,440,76,()=>contract=j,j==contract);}
            Btn(page,"Начать экспедицию  →",20,774,440,60,StartRun,true);
        }
        void RenderRecords(){
            Header("Рекорды","История экспедиций",()=>Switch("home"));
            if(profile.runs==0){Text(page,"Первая экспедиция впереди",20,254,440,54,25);Text(page,"Заверши забег, чтобы открыть статистику.",20,315,440,72,17,Muted);}
            else{
                Text(page,profile.best.ToString(),20,135,440,80,54,Gold);Text(page,"Лучший сектор",20,215,440,32,18,Muted);RouteTrack(268,profile.best);
                Text(page,"Завершено экспедиций   "+profile.runs,20,330,440,44,21);
                Text(page,"Эвакуации   "+profile.wins,20,390,440,44,21);
                Text(page,"Уничтожено врагов   "+profile.kills,20,450,440,44,21);
            }
            Btn(page,"В главное меню",20,774,440,60,()=>Switch("home"),true);
        }
        void RenderRestart(){
            Header("Начать заново?","Подтверждение");
            Text(page,"Сохранённая экспедиция и собранные артефакты будут потеряны. Уже полученные кредиты сохранятся.",20,140,440,140,20);
            Btn(page,"Начать новый забег",20,315,440,62,()=>{if(Commit(()=>profile.run=null))Switch("contracts");},true);
            Btn(page,"Отмена",20,395,440,54,()=>Switch(restartReturn));
        }
        void RenderOriginalSettings(){
            Header("Настройки","Сведение звука",()=>Switch(settingsReturn));
            Btn(page,profile.sound?"Звук: вкл":"Звук: выкл",20,104,440,48,ToggleOriginalSound);
            AudioSettings(174,false);
            Btn(page,"Управление  ›",20,535,440,54,()=>Switch("help"));
            Btn(page,"Готово",20,774,440,60,()=>{Save();Switch(settingsReturn);},true);
        }
        void RenderHelp(){
            Header("Как играть","Управление",()=>Switch("settings"));
            Text(page,"Двигай корпус по арене. Оружие стреляет автоматически.",20,120,440,90,23);
            Text(page,"Движение · WASD / стрелки / перетаскивание пальцем или мышью",20,240,440,90,18,Muted);
            Text(page,"Рывок · пробел или кнопка «Рывок»",20,352,440,76,18);
            Text(page,"Груз · E рядом с контейнером или торговцем. R — поворот предмета. Esc — выход или отмена.",20,446,440,110,18,Muted);
            Btn(page,"Назад",20,774,440,60,()=>Switch("settings"),true);
        }
        void VerifyOriginalMenu(){
            if(HomeLandscape()==null)throw new InvalidOperationException("Missing original home landscape");
            foreach(var h in Rules.Hulls){BayImage(h.id,"hangar");BayImage(h.id,"thumb");}
            foreach(var key in new[]{"launch-support","launch-deck"})if(GD.Load<Texture2D>("res://Assets/OriginalArt/"+key+".svg")==null)throw new InvalidOperationException("Original diorama missing "+key);
            GD.Print("G1_R_ORIGINAL_MENU_ART_OK");
        }
    }
}
