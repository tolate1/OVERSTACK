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
            var n=new TextureRect{Texture=tex,Position=new Vector2(x,y),Size=new Vector2(w,h),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,StretchMode=cover?TextureRect.StretchModeEnum.KeepAspectCovered:TextureRect.StretchModeEnum.KeepAspectCentered,MouseFilter=Control.MouseFilterEnum.Ignore};
            page.AddChild(n);return n;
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
            Text(page,"OVERSTACK",20,22,360,50,37,Colors.White);
            Text(page,"Экспедиция в неизвестность",22,73,340,26,15,new Color("#c1c6c4"));
            Btn(page,"⚙",410,24,50,50,()=>{settingsReturn="home";Switch("settings");});
            var craft=MenuArt(BayImage(R?.hull??profile.hull,"hangar"),44,138,392,330);
            var tween=craft.CreateTween().SetLoops();
            tween.TweenProperty(craft,"position:y",130f,3.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(craft,"position:y",138f,3.5f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            Fill(page,16,490,448,216,new Color("#18211eeb"));
            Text(page,R==null?"Новый забег":"Экспедиция",28,505,310,38,27,Ink);
            Text(page,R==null?"16 секторов · 4 босса":Rules.Hull(R.hull).name,28,546,300,28,16,Muted);
            Text(page,(R?.room??1).ToString("00")+" / 16",338,515,112,38,20,Gold);
            RouteTrack(583,R?.room??1);
            Btn(page,R==null?"Играть  →":"Продолжить  →",28,607,424,54,()=>{if(R==null)Switch("contracts");else Resume();},true);
            if(R!=null)Btn(page,"Новый забег  ›",28,666,424,34,()=>{restartReturn="home";Switch("restart");});
            Btn(page,"Ангар",16,722,218,82,Hangar);MenuArt(BayImage(profile.hull,"thumb"),22,732,60,60);
            Btn(page,"Рекорды",246,722,218,82,()=>Switch("records"));
            Text(page,profile.credits+" кр.",24,812,432,26,15,Gold);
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
            GD.Print("G1_R_ORIGINAL_MENU_ART_OK");
        }
    }
}
