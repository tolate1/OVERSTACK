using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Source 000.part .reward-compare compact @media <=650px;
        // source 023.part renderReward, canonical neutral component palette.
        Control rewardSheet;
        Button rewardAdvanceButton,rewardStayButton,rewardInfoButton;
        bool rewardSheetEntered;
        float rewardSheetAge,rewardSheetY;
        readonly List<Label> rewardDetailLines=new();
        string RewardDetailText(string id){
            var a=CombatRules.Artifact(id);var m=RewardMetric(R,id);string sy=RewardSynergy(R,id);
            return RewardRarity(id)+" · "+m.label+": "+m.before+" → "+m.after+". "+a.description+
                (string.IsNullOrEmpty(m.extra)?"":" "+m.extra)+(sy!=""?" · "+sy:"");
        }
        static string[] WrapRewardDetail(string text,Font font,int size,float width){
            var result=new List<string>();string line="";
            foreach(string word in text.Split(' ',StringSplitOptions.RemoveEmptyEntries)){
                string candidate=line.Length==0?word:line+" "+word;
                if(SalvageMeasure(font,candidate,size)<=width){line=candidate;continue;}
                if(line.Length>0){result.Add(line);line="";}
                foreach(char c in word){
                    if(line.Length>0&&SalvageMeasure(font,line+c,size)>width){result.Add(line);line="";}
                    line+=c;
                }
            }
            if(line.Length>0)result.Add(line);
            return result.ToArray();
        }
        (string[] lines,int size,float lineHeight,float height) RewardDetailLayout(string id,float available){
            var font=ThemeDB.FallbackFont;string text=RewardDetailText(id);
            for(int size=19;size>=13;size--){
                float lineHeight=Mathf.Ceil(font.GetHeight(size))+2;
                var lines=WrapRewardDetail(text,font,size,408);
                float h=14+lines.Length*lineHeight;
                if(h<=available||size==13)return (lines,size,lineHeight,Math.Min(h,available));
            }
            throw new InvalidOperationException("Reward detail layout");
        }
        readonly Color rewardText=new("#f4f4f4"),rewardMuted=new("#a0a0a0"),rewardPositive=new("#acd8b7"),rewardDanger=new("#ed8e7c");
        static readonly (string a,string b,string name)[] RewardPairs={
            ("blast","surge","Каскад"),("spark","frost","Проводимость"),("pulse","cooler","Форсаж"),("lens","needle","Пробой"),
            ("shell","patch","Регенерация"),("orbit","stride","Перехват"),("mine","frost","Криокапкан"),("reflect","shell","Рекуперация"),
            ("focus","spark","Дуга"),("damper","shell","Реактивная броня"),("outpost","spring","Автобатарея"),("escort","orbit","Эскадрилья"),
            ("escort","outpost","Наведение"),("medic","reflect","Сервисный контур"),("lance","needle","Сквозной импульс"),
            ("rocket","blast","Осадный заряд"),("lance","rocket","Термошок"),("relay","spark","Перегрузка"),("fracture","frost","Хрупкость"),("inverter","medic","Обратная связь")
        };
        static string RewardSynergy(Expedition r,string id)=>string.Join(" + ",RewardPairs.Where(p=>p.a==id&&r.Stacks(p.b)>0||p.b==id&&r.Stacks(p.a)>0).Select(p=>p.name));
        static bool RewardCapped(Expedition r,string id){
            int n=r.Stacks(id);var h=Rules.Hull(r.hull);
            return id=="damper"&&n>=4||id=="lens"&&.05+.07*n>=1||id=="cooler"&&1-.08*n<=.35||id=="spring"&&h.rate*(1+.12*n)>=12||
                id=="patch"&&1.5*n>=.04*CombatRules.MaxHp(r)||id=="surge"&&h.rate*(1+.12*r.Stacks("spring")+.12*n)>=12;
        }
        Label RewardLine(Control parent,string value,float x,float y,float w,float h,int size,Color color,bool bold=false,int min=13){
            var l=Text(parent,value,x,y,w,h,size,color);if(bold)BoldHud(l);FitSalvageLine(l,size,min,w,h);return l;
        }
        Button RewardButton(Control parent,string text,float x,float y,float w,float h,Action action,bool selected=false,bool enabled=true,bool plain=false){
            var b=Btn(parent,text,x,y,w,h,action,false,enabled);b.AddThemeFontSizeOverride("font_size",22);b.AddThemeFontOverride("font",HudBoldFont());
            foreach(string k in new[]{"normal","hover","pressed","disabled","focus"}){
                var style=new StyleBoxFlat{BgColor=plain?Colors.Transparent:new Color(k=="pressed"?"#303030":selected||k=="hover"?"#363636":"#242424"),
                    BorderColor=selected?new Color("#ffffff38"):Colors.Transparent};
                style.SetCornerRadiusAll(18);style.SetBorderWidthAll(selected?1:0);b.AddThemeStyleboxOverride(k,style);
            }
            foreach(string k in new[]{"font_color","font_hover_color","font_pressed_color"})b.AddThemeColorOverride(k,plain?new Color("#c6c6c6"):rewardText);
            b.AddThemeColorOverride("font_disabled_color",new Color("#707070"));return b;
        }
        float RewardCardHeight(string id)=>105+(id=="hunger"?24:0)+(RewardSynergy(R,id)!=""?24:0);
        void DrawRewardCard(string id,float y){
            var a=CombatRules.Artifact(id);var m=RewardMetric(R,id);int owned=R.Stacks(id);
            bool selected=rewardChoice==id;
            float h=RewardCardHeight(id),w=444;
            var card=RewardButton(rewardSheet,"",18,y,w,h,()=>SelectReward(id),selected);card.Name="RewardCard_"+id;
            var image=FeedImage(rewardSheet,ArtifactImage(id),new Vector2(28.5f,y+(h-78)/2),new Vector2(78,78));
            float x=117,wCopy=306;
            string stacks=owned>0?"×"+owned+" → "+(owned+1):"";
            float sw=owned>0?Math.Min(100,SalvageMeasure(ThemeDB.FallbackFont,stacks,20)+10):0;
            RewardLine(rewardSheet,a.name,x,y+7,wCopy-sw,30,25,RewardTint(id),true,16);
            if(owned>0)RewardLine(rewardSheet,stacks,x+wCopy-sw,y+7,sw,30,20,rewardMuted);
            string value=m.before==m.after?m.before+" "+(RewardCapped(R,id)?"макс.":"≈"):m.before+" → "+m.after;
            string caption=m.label+"  "+value;
            // Keep the entire value line readable; split the resulting value
            // into a positive accent only when the complete text fits.
            var metric=RewardLine(rewardSheet,caption,x,y+39,wCopy,29,22,new Color("#c6c6c6"),false,14);
            if(m.before!=m.after){
                int fs=metric.GetThemeFontSize("font_size");string prefix=m.label+"  "+m.before+" → ";
                float px=SalvageMeasure(metric.GetThemeFont("font"),prefix,fs);
                float tail=SalvageMeasure(HudBoldFont(),m.after,fs)+3;
                if(px+tail<=wCopy){metric.Text=prefix;metric.Size=new Vector2(px+1,29);
                    RewardLine(rewardSheet,m.after,x+px,y+39,wCopy-px,29,fs,rewardPositive,true,fs);}
            }
            float extraY=y+70;
            if(id=="hunger"){RewardLine(rewardSheet,m.extra,x,extraY,wCopy,23,20,rewardDanger,false,14);extraY+=24;}
            string sy=RewardSynergy(R,id);if(sy!="")RewardLine(rewardSheet,sy,x,extraY,wCopy,23,20,rewardPositive,false,14);
            if(selected)RewardLine(rewardSheet,"✓",430,y+(h-32)/2,26,32,28,rewardText,true,22);
        }
        void RenderSourceRewardSheet(){
            if(rewardChoice==null||!R.offered.Contains(rewardChoice))rewardChoice=R.offered.FirstOrDefault(id=>!Anomaly.Contains(id));
            // Original CSS hides #arena:after while .field-reward is open.
            Fill(page,0,0,480,854,new Color("#00000066"));
            rewardDetailLines.Clear();
            float cards=R.offered.Sum(RewardCardHeight)+Math.Max(0,R.offered.Count-1)*4.5f;
            float baseHeight=15+36+6+cards+6+66+6+90+15;
            var detail=rewardDetails&&rewardChoice!=null?RewardDetailLayout(rewardChoice,Math.Max(36,854-baseHeight-6)):(Array.Empty<string>(),19,0f,0f);
            float detailsH=detail.Item4;
            float height=baseHeight+(detailsH>0?detailsH+6:0);
            rewardSheetY=854-height;rewardSheet=Rect(page,"SourceRewardSheet",0,rewardSheetY,480,height);
            var background=new Panel{Position=Vector2.Zero,Size=new Vector2(480,height),MouseFilter=Control.MouseFilterEnum.Ignore};
            var bg=new StyleBoxFlat{BgColor=new Color("#1c1c1c"),CornerRadiusTopLeft=30,CornerRadiusTopRight=30};
            background.AddThemeStyleboxOverride("panel",bg);rewardSheet.AddChild(background);
            RewardLine(rewardSheet,"Выбери артефакт",21,15,438,36,33,rewardText,true,25);
            float y=57;
            foreach(string id in R.offered){DrawRewardCard(id,y);y+=RewardCardHeight(id)+4.5f;}
            y+=1.5f;
            bool enabled=rewardChoice!=null;
            float leftW=R.room==16?444:216;
            rewardInfoButton=RewardButton(rewardSheet,rewardDetails?"Свернуть  ⌃":"Подробнее  ⌄",18,y,leftW,66,()=>rewardDetails=!rewardDetails,false,enabled,true);
            rewardStayButton=R.room==16?null:RewardButton(rewardSheet,"Взять и остаться",246,y,216,66,()=>AcquireReward(false),false,enabled,true);
            y+=66;
            if(detailsH>0){
                y+=6;Fill(rewardSheet,18,y,444,detailsH,new Color("#242424"));
                float contentHeight=detail.Item1.Length*detail.Item3;
                Control content=rewardSheet;float left=29,top=y+7;
                if(contentHeight>detailsH-14+.1f){
                    // Fixed compact layout fallback: preserve all text in a
                    // bounded scroll region instead of clipping it offscreen.
                    var scroll=new ScrollContainer{Position=new Vector2(29,y+7),Size=new Vector2(422,detailsH-14),
                        HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
                    rewardSheet.AddChild(scroll);
                    content=new Control{CustomMinimumSize=new Vector2(408,contentHeight),MouseFilter=Control.MouseFilterEnum.Ignore};scroll.AddChild(content);
                    left=0;top=0;
                }
                foreach(string line in detail.Item1){
                    var label=RewardLine(content,line,left,top,408,detail.Item3,detail.Item2,rewardText,false,detail.Item2);
                    rewardDetailLines.Add(label);top+=detail.Item3;
                }
                y+=detailsH;
            }
            y+=6;
            // Source quickAdvance thumbnail: object-fit cover, position center 39%.
            var clip=Rect(rewardSheet,"SourceRewardThumbnail",18,y,444,90);clip.ClipContents=true;
            Fill(clip,0,0,444,90,new Color("#444444"));
            var next=PreviewNextRun();
            if(next!=null){
                const float scale=444f/480;
                var canvas=Rect(clip,"SourceRewardPreview",0,(90-854*scale)*.39f,480,854);
                canvas.Scale=new Vector2(scale,scale);RenderFeedScene(canvas,next);
                canvas.Modulate=new Color(1,1,1,.8f);
            }
            var gradient=new Gradient{Offsets=new[]{0f,.46f,1f},Colors=new[]{new Color("#363636"),new Color("#363636e8"),new Color("#17171760")}};
            var gt=new GradientTexture2D{Gradient=gradient,Width=444,Height=1,FillFrom=Vector2.Zero,FillTo=new Vector2(1,0)};
            FeedImage(clip,gt,Vector2.Zero,new Vector2(444,90));
            rewardAdvanceButton=RewardButton(rewardSheet,"",18,y,444,90,BeginSourceFeed,false,enabled,true);
            rewardAdvanceButton.Name="SourceRewardAdvance";
            RewardLine(rewardSheet,"⌃",29,y+16,40,58,40,rewardText,true,28);
            RewardLine(rewardSheet,R.room==16?"К эвакуации":"Свайп вверх",73,y+8,254,37,25,rewardText,true,18);
            RewardLine(rewardSheet,enabled?"Взять "+CombatRules.Artifact(rewardChoice).name:"Выбери предмет",73,y+47,254,31,20,new Color("#e0e0e0"),false,14);
            string nextLabel=R.room==16?"Выход":Rules.NextRoom(R.room)%4==0?"Босс":"В бой";
            var sector=RewardLine(rewardSheet,nextLabel,332,y+16,115,58,21,rewardText,true);sector.HorizontalAlignment=HorizontalAlignment.Right;
            if(!rewardSheetEntered){
                rewardSheetEntered=true;rewardSheetAge=smoke?.18f:0;
                AdvanceRewardSheet(0);
            }else{rewardSheetAge=.18f;rewardSheet.Modulate=Colors.White;}
        }
        void AdvanceRewardSheet(float dt){
            if(!GodotObject.IsInstanceValid(rewardSheet)||rewardSheetAge>=.18f)return;
            rewardSheetAge=Math.Min(.18f,rewardSheetAge+Math.Max(0,dt));
            float t=rewardSheetAge/.18f,k=1-Mathf.Pow(1-t,3);
            rewardSheet.Position=new Vector2(0,rewardSheetY+18*(1-k));
            rewardSheet.Modulate=new Color(1,1,1,.5f+.5f*k);
        }
        async Task VerifySourceRewardSheet(){
            var saved=ProfileStoreGodot.Copy(profile);
            try{
                profile=new Profile();Switch("home");StartRun();
                R.enemies.Clear();R.reserve.Clear();CombatRules.Clear(R);
                // Three representative cards, including explicit anomaly HP loss
                // and a completed pair. No actual reward is granted by rendering.
                R.offered.Clear();R.offered.AddRange(new[]{"hunger","frost","spark"});R.artifacts.Add(new ArtifactStack{id="spark",count=1});
                Switch("reward");dirty=false;BuildPage();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!view.Visible||!battleBackdrop.Visible)throw new Exception("Source reward backdrop visibility");
                if(rewardChoice!="frost"||rewardAdvanceButton.Disabled)throw new Exception("Source reward quick choice "+rewardChoice);
                if(rewardSheet.Position.Y<0||Math.Abs(rewardSheet.GetGlobalRect().End.Y-854)>.1f)throw new Exception("Source reward sheet geometry "+rewardSheet.GetGlobalRect());
                // Source RARITY excludes spark: it is common, not uncommon.
                if(RewardTint("hunger")!=new Color("#d5b6e4")||RewardTint("frost")!=new Color("#acd8b7")||
                    RewardTint("spark")!=new Color("#f4f4f4")||RewardTint("storm")!=new Color("#e5c28a"))
                    throw new Exception("Source reward rarity palette");
                if(RewardSynergy(R,"frost")!="Проводимость")throw new Exception("Source reward synergy");
                var original=R.artifacts.Sum(a=>a.count);uint rng=R.lootRng,spawn=R.spawnRng;
                await Capture("reward_source_sheet");
                SelectReward("hunger");rewardDetails=true;dirty=false;BuildPage();
                if(rewardSheet.Position.Y<0||R.artifacts.Sum(a=>a.count)!=original||R.lootRng!=rng||R.spawnRng!=spawn)
                    throw new Exception("Reward detail mutation/geometry");
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(rewardDetailLines.Count<2||string.Join(" ",rewardDetailLines.Select(l=>l.Text))!=RewardDetailText("hunger")||
                    rewardDetailLines.Any(l=>l.GetGlobalRect().End.X>462.1f||
                        SalvageMeasure(l.GetThemeFont("font"),l.Text,l.GetThemeFontSize("font_size"))>l.Size.X+.1f))
                    throw new Exception("Source reward detail text overflow");
                await Capture("reward_source_detail");
                // All 30 artifact descriptions must fit the measured wrapping
                // algorithm at its chosen font size, even with multiple pairs.
                foreach(var a in CombatRules.Catalog){
                    var d=RewardDetailLayout(a.id,180);
                    if(d.lines.Length==0||d.lines.Any(line=>SalvageMeasure(ThemeDB.FallbackFont,line,d.size)>408.1f))
                        throw new Exception("Reward detail wrap "+a.id);
                }
                R.offered.Clear();R.offered.AddRange(new[]{"hunger","fracture","inverter"});rewardChoice=null;rewardDetails=false;dirty=false;BuildPage();
                if(rewardChoice!=null||!rewardAdvanceButton.Disabled||!rewardInfoButton.Disabled||!rewardStayButton.Disabled)
                    throw new Exception("Anomaly explicit selection");
                SelectReward("fracture");dirty=false;BuildPage();
                if(rewardAdvanceButton.Disabled||R.artifacts.Sum(a=>a.count)!=original)throw new Exception("Reward anomaly selection");
                GD.Print("G1_R_SOURCE_REWARD_SHEET_OK backdrop=true synergy=true anomaly_explicit=true ownership=true detail_geometry=true");
            }finally{profile=saved;Rebuild();Switch("world");dirty=false;BuildPage();}
        }
    }
}
