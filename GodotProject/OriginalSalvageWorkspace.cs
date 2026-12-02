using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original gameplay/salvage507.css and trade508.css. Reference
        // compact browser 320x568 mapped to 480x854 at 1.5x.
        readonly Color salvageInk=new("#e5e9e0"),salvageMuted=new("#aab8ad"),salvageGold=new("#e1c98d");
        static readonly string[] SalvageRarity={"Обычный","Необычный","Редкий","Легендарный"};
        static readonly Color[] SalvageTint={new("#a4b3ad"),new("#7eae8b"),new("#b5a0d4"),new("#dfbe7c")};
        const float SalvageCell=48,TradeCell=55.5f;
        Control salvagePanel,salvageInspect,salvageFooter,tradeSummary;
        Label salvageName,salvageValue,salvageSelection,tradeTotalLabel;
        Button salvageMove,tradeGo;
        Vector2 receiptBase;
        float receiptAmountY;
        string SalvageFamily(string family)=>family switch{"supply"=>"Контейнер снабжения","industrial"=>"Промышленный контейнер","sealed"=>"Герметичный контейнер","boss"=>"Груз босса",_=>"Контейнер"};
        Panel SalvagePanel(float x,float y,float w,float h,string color,string border,int radius=0){
            var n=new Panel{Position=new Vector2(x,y),Size=new Vector2(w,h),MouseFilter=Control.MouseFilterEnum.Ignore};
            var style=new StyleBoxFlat{BgColor=new Color(color),BorderColor=new Color(border)};
            if(border!="00000000")style.SetBorderWidthAll(1);
            style.SetCornerRadiusAll(radius);n.AddThemeStyleboxOverride("panel",style);page.AddChild(n);return n;
        }
        void SalvageShell(float y,float height){
            Fill(page,0,0,480,854,new Color("#11191f"));
            salvagePanel=SalvagePanel(10,y,460,height,"#18211e","#536159",15);
        }
        Button SalvageButton(string label,float x,float y,float w,float h,Action action,bool enabled=true,string bg="#293b30",string edge="#566e5c",int font=17,int radius=7){
            var b=Btn(page,label,x,y,w,h,action,false,enabled);b.AddThemeFontSizeOverride("font_size",font);b.AddThemeFontOverride("font",HudBoldFont());
            foreach(string k in new[]{"normal","hover","pressed","disabled"}){
                var col=new Color(bg);var ec=new Color(edge);
                if(k=="pressed")col=col.Darkened(.13f);if(k=="hover")col=col.Lightened(.06f);
                if(k=="disabled"){col=col.Lerp(new Color("#18211e"),.6f);ec=ec.Lerp(new Color("#18211e"),.6f);}
                var style=new StyleBoxFlat{BgColor=col,BorderColor=ec};style.SetBorderWidthAll(1);style.SetCornerRadiusAll(radius);
                b.AddThemeStyleboxOverride(k,style);
            }
            Color ink=bg=="#c2d0b1"||bg=="#bfceb0"?new Color("#203024"):new Color("#dce7d7");
            foreach(string k in new[]{"font_color","font_hover_color","font_pressed_color"})b.AddThemeColorOverride(k,ink);
            b.AddThemeColorOverride("font_disabled_color",ink.Lerp(new Color("#18211e"),.6f));
            b.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            return b;
        }
        Label SalvageText(string value,float x,float y,float w,float h,int size,Color color,bool bold=false,bool right=false){
            var l=Text(page,value,x,y,w,h,size,color);
            if(bold)BoldHud(l);if(right)l.HorizontalAlignment=HorizontalAlignment.Right;
            return l;
        }
        static float SalvageMeasure(Font font,string value,int size)=>font.GetStringSize(value,HorizontalAlignment.Left,-1,size).X;
        void FitSalvageLine(Label label,int size,int minimum,float width,float height){
            label.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            label.AutowrapMode=TextServer.AutowrapMode.Off;
            var font=label.GetThemeFont("font");
            while(size>minimum&&SalvageMeasure(font,label.Text,size)>width-2)size--;
            label.AddThemeFontSizeOverride("font_size",size);
            label.Size=new Vector2(width,height);
        }
        void SalvageTitle(string kicker,string title,float y,Action back=null,string value=null){
            float x=24;
            if(back!=null){SalvageButton("‹",24,y,66,66,back,true,"#27352e","#56695b",38,9);x=102;}
            float valueWidth=value==null?0:Mathf.Clamp(SalvageMeasure(HudBoldFont(),value,19)+10,54,136);
            float right=value==null?456:456-valueWidth-8;
            SalvageText(kicker,x,y+1,right-x,20,14,salvageMuted);
            salvageName=SalvageText(title,x,y+22,right-x,43,23,salvageInk,true);
            FitSalvageLine(salvageName,23,14,right-x,43);
            if(value!=null){
                salvageValue=SalvageText(value,456-valueWidth,y+10,valueWidth,46,19,salvageGold,true,true);
                FitSalvageLine(salvageValue,19,14,valueWidth,46);
            }else salvageValue=null;
        }
        void SalvageStrip(float x,float y,float w,float h,string bg,string edge){
            Fill(page,x,y,w,h,new Color(bg));Fill(page,x,y,3,h,new Color(edge));
        }
        void SalvageHoldTitle(string title,string count,float y){
            SalvageText(title,24,y,280,24,18,salvageInk,true);
            SalvageText(count,320,y,136,24,16,new Color("#afc3b0"),false,true);
        }
        void RenderSalvageWorkspace(){
            bool both=screen=="cargo";SalvageShell(9,836);
            Action close=()=>Switch(both?"world":"pause");
            SalvageTitle("СЕКТОР "+R.room,both?SalvageFamily(R.crate.family):"Грузовой отсек",22,close,R.cargo.Value+" кр.");
            float y=96;
            if(both){
                int hidden=R.crate.hold.items.Count(p=>!Known("crate",p));
                SalvageStrip(24,y,432,42,"#202e27","#849b85");
                SalvageText(hidden>0?"Поиск · осталось "+hidden:"Поиск завершён · "+R.crate.hold.items.Count+" шт.",36,y,260,42,16,new Color("#b9c9b9"));
                SalvageButton("Раскрыть всё",300,y,156,42,()=>Reveal(true),hidden>0,"#2c3d31","#526659",16,6);
                y+=49;SalvageHoldTitle("Контейнер",R.crate.hold.Cells+" / "+(R.crate.hold.width*R.crate.hold.height),y);
                y+=28;Grid("crate",y,SalvageCell);y+=R.crate.hold.height*SalvageCell+8;
            }
            var item=selectedHold==null?null:HoldAt(selectedHold).items.Find(p=>p.id==selectedId);
            salvageInspect=Rect(page,"SalvageInspect",24,y,432,58);
            SalvageStrip(24,y,432,58,"#202f26","#758a77");
            string title=item==null?"Выбери предмет":item.name+" · "+SalvageRarity[Math.Clamp(item.rarity,0,3)];
            var itemTitle=SalvageText(title,36,y+2,408,26,18,item==null?salvageInk:SalvageTint[Math.Clamp(item.rarity,0,3)],true);
            FitSalvageLine(itemTitle,18,14,408,26);
            string details=item==null?(both?"Перетащи между хранилищами или нажми «Перенести».":"Перемести предмет в свободные ячейки."):
                (cargoTurn?item.h:item.w)+" × "+(cargoTurn?item.w:item.h)+" · "+item.value+" кр. · "+Mathf.RoundToInt(item.value/(float)(item.w*item.h))+" кр./яч.";
            var itemDetails=SalvageText(details,36,y+29,408,26,15,new Color("#b4c6b5"));
            FitSalvageLine(itemDetails,15,12,408,26);
            y+=66;SalvageHoldTitle("Грузовой отсек",R.cargo.Cells+" / 30",y);
            y+=28;Grid("cargo",y,SalvageCell);
            // Max-height boss hold (4 rows) and 5-row cargo fit above
            // the fixed footer at the reference compact aspect.
            SalvageText(message,24,736,432,27,15,new Color("#e1bd9f"));
            salvageFooter=Rect(page,"SalvageFooter",24,771,432,66);
            SalvageButton("↻ Повернуть",24,771,132,66,RotateSelected,item!=null&&item.w!=item.h);
            salvageMove=SalvageButton(selectedHold=="cargo"&&both?"Вернуть в кейс":"Перенести",163,771,150,66,()=>{
                if(item!=null&&both)Move(selectedHold,item.id,selectedHold=="crate"?"cargo":"crate",-1,-1,cargoTurn);
            },item!=null&&both,"#455d43","#829980");
            if(both)SalvageButton("Взять всё",320,771,136,66,All,R.crate.hold.items.Any(p=>Known("crate",p)),"#c2d0b1","#c2d0b1");
            else SalvageButton(discardId!=""?"Подтвердить":"Выбросить",320,771,136,66,DiscardSelected,item!=null);
        }
        void SourceTradeRow(string label,string value,float y,bool total=false){
            SalvageText(label,39,y,230,total?40:26,total?20:17,new Color("#c2cdbd"));
            var n=SalvageText(value,270,y,171,total?40:26,total?29:19,total?new Color("#e2c98c"):salvageInk,true,true);
            if(total)tradeTotalLabel=n;
        }
        void RenderSourceTrade(){
            var buyer=Rules.Buyer(R.room);SalvageShell(9,836);
            SalvageTitle("ТОРГОВАЯ ТОЧКА "+R.room,buyer.name,22,()=>Switch("world"));
            Fill(page,24,96,432,98,new Color("#26382e"));Fill(page,24,193,432,1,new Color("#64756a"));
            MerchantCard(32,97,114,97);
            string risk=buyer.id=="broker"?"Безопасно":buyer.id=="runner"?"Пиратский рейд":"Перехват";
            string desc=buyer.id=="broker"?"Защищённая стыковка. Без охраны.":buyer.id=="industry"?"Доплата 20% за технические детали. Восстанови канал связи.":buyer.id=="collector"?"Доплата 25% за редкие предметы. Защити передачу и восстанови связь.":"Доплата 35% за груз. Два реле и атака пиратов.";
            SalvageText(risk,159,100,286,30,22,salvageGold,true);SalvageText(desc,159,132,286,57,17,new Color("#c5d0c3"));
            SalvageText("Выбери груз",24,202,176,54,19,salvageInk,true);
            SalvageButton("Всё",207,202,84,54,()=>{foreach(var p in R.cargo.items)selection.Add(p.id);},true,"#29392e","#61776a",16,6);
            SalvageButton("Снять выбор",300,202,156,54,()=>selection.Clear(),true,"#29392e","#61776a",16,6);
            Grid("cargo",265,TradeCell,true);
            var quote=Rules.Quote(R,selection);int baseValue=quote?.lines.Sum(l=>l.baseValue)??0,payout=quote?.amount??0,bonus=quote?.bonus??0;
            salvageSelection=SalvageText(selection.Count+" шт. к продаже · "+(R.cargo.items.Count-selection.Count)+" шт. останется ("+(R.cargo.Value-baseValue)+" кр.)",24,550,432,34,16,new Color("#c1cebf"));
            tradeSummary=Rect(page,"TradeSummary",24,591,432,170);SalvageStrip(24,591,432,170,"#202e26","#879e85");
            SourceTradeRow("Базовая цена",baseValue.ToString(),597);SourceTradeRow("Доплата покупателя","+"+(payout-baseValue),623);SourceTradeRow("Премия контракта","+"+bonus,649);
            Fill(page,39,677,402,1,new Color("#51675a"));SourceTradeRow("К получению",(payout+bonus)+" кр.",679,true);
            SalvageText("Погрузка "+(quote?.required??buyer.time).ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" с"+(buyer.relays>0?" · "+buyer.relays+" реле связи":"")+". Несданный груз при гибели потерян.",39,721,402,39,15,new Color("#aebfb0"));
            SalvageText(message,24,763,432,20,14,new Color("#e0bb9c"));
            tradeGo=SalvageButton("Начать передачу",24,784,432,53,StartTrade,quote!=null,"#bfceb0","#bfceb0",21,7);
        }
        void RenderSourceReceipt(){
            int rows=R.trade.lines.Count;float listH=Math.Min(285,Math.Max(42,rows*42)),height=66+9+174+9+listH+9+148+9+66+28;
            float top=(854-height)/2;SalvageShell(top,height);float y=top+14;
            SalvageTitle("ПЕРЕДАЧА ЗАВЕРШЕНА","Груз принят",y);y+=75;
            Fill(page,24,y,432,174,new Color("#293b30"));Fill(page,24,y+173,432,1,new Color("#748373"));
            MerchantCard(24,y+3,168,165);SalvageText("КРЕДИТЫ СОХРАНЕНЫ",205,y+28,241,28,15,new Color("#b9cbb5"));
            receiptTotal=SalvageText("+"+(R.trade.amount+R.trade.bonus),205,y+60,241,80,54,new Color("#e4c990"),true);
            receiptBase=receiptTotal.Position;SyncSourceReceipt();y+=183;
            var scroll=new ScrollContainer{Position=new Vector2(24,y),Size=new Vector2(432,listH),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};page.AddChild(scroll);
            var list=new VBoxContainer{CustomMinimumSize=new Vector2(410,0)};list.AddThemeConstantOverride("separation",3);scroll.AddChild(list);
            foreach(var line in R.trade.lines){
                var row=new HBoxContainer{CustomMinimumSize=new Vector2(410,39)};list.AddChild(row);
                var name=new Label{Text=line.name,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,VerticalAlignment=VerticalAlignment.Center};
                name.AddThemeFontSizeOverride("font_size",18);name.AddThemeColorOverride("font_color",salvageInk);row.AddChild(name);
                var price=new Label{Text=line.value+" кр.",HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
                price.AddThemeFontSizeOverride("font_size",18);price.AddThemeColorOverride("font_color",new Color("#e4d7b6"));price.AddThemeFontOverride("font",HudBoldFont());row.AddChild(price);
            }
            y+=listH+9;SalvageStrip(24,y,432,148,"#202e26","#879e85");
            SourceTradeRow("Продажа",R.trade.amount.ToString(),y+5);SourceTradeRow("Контракт","+"+R.trade.bonus,y+34);
            SourceTradeRow("Осталось в трюме",R.cargo.items.Count+" шт. · "+R.cargo.Value+" кр.",y+63);
            Fill(page,39,y+94,402,1,new Color("#51675a"));SourceTradeRow("Баланс гаража",profile.credits+" кр.",y+99,true);
            y+=157;SalvageButton("Продолжить экспедицию",24,y,432,66,()=>Switch("world"),true,"#bfceb0","#bfceb0",21,7);
        }
        void SyncSourceReceipt(){
            float t=Mathf.Clamp(receiptAt/.28f,0,1),k=1-(1-t)*(1-t)*(1-t);
            receiptTotal.Position=receiptBase+new Vector2(0,10.5f*(1-k));
            receiptTotal.Modulate=new Color(1,1,1,k);
        }
        void VerifySalvageLayout(){
            var cargoGrid=cargoGrids["cargo"].GetGlobalRect();var inspect=salvageInspect.GetGlobalRect();
            if(salvageName.AutowrapMode!=TextServer.AutowrapMode.Off||
                SalvageMeasure(salvageName.GetThemeFont("font"),salvageName.Text,salvageName.GetThemeFontSize("font_size"))>salvageName.Size.X+.1f||
                salvageName.GetGlobalRect().End.Y>=96||
                salvageValue!=null&&salvageName.GetGlobalRect().End.X>=salvageValue.GetGlobalRect().Position.X)
                throw new Exception("Source salvage title overlaps search or value");
            if(inspect.End.Y>=cargoGrid.Position.Y||cargoGrid.End.Y>=salvageFooter.GetGlobalRect().Position.Y||cargoGrids["cargo"].Cell!=48)throw new Exception("Source salvage layout");
            if(cargoGrids.TryGetValue("crate",out var c)&&c.GetGlobalRect().End.Y>=inspect.Position.Y)throw new Exception("Source inspect not between holds");
        }
        async Task VerifySalvageWorkspace(){
            var snapshot=ProfileStoreGodot.Copy(profile);
            try{
                R.crate.revealed.Clear();selectedId=selectedHold=null;dirty=false;BuildPage();VerifySalvageLayout();
                foreach(var item in R.crate.hold.items){
                    if(cargoGrids["crate"].IsItemArtVisible(item.id))throw new Exception("Unidentified cargo art leaked");
                }
                if(salvageName.Text!=SalvageFamily(R.crate.family)||salvageValue.Text!=R.cargo.Value+" кр.")throw new Exception("Source salvage header");
                await Capture("salvage_unidentified");
                Reveal(true);dirty=false;BuildPage();VerifySalvageLayout();
                var first=R.crate.hold.items.First();if(!cargoGrids["crate"].IsItemArtVisible(first.id))throw new Exception("Revealed cargo art missing");
                Select("crate",first);dirty=false;BuildPage();
                if(salvageMove.Disabled||salvageMove.Text!="Перенести")throw new Exception("Source transfer action");
                await Capture("salvage_selected");
                // Exercise each original long family title, including the
                // widest name at the maximum legitimate integer value width.
                foreach(var family in new[]{"supply","industrial","sealed","boss"}){
                    R.crate=Rules.Generate(R.seed,family=="boss"?4:1);R.crate.family=family;R.crate.opened=true;selectedId=selectedHold=null;
                    dirty=false;BuildPage();VerifySalvageLayout();
                }
                GD.Print("G1_R_SALVAGE_LAYOUT_OK inspect_between=true compact=true hidden_art=true");
            }finally{profile=snapshot;selectedId=selectedHold=null;newReveal.Clear();dirty=false;BuildPage();}
        }
        void VerifySourceTradeWorkspace(){
            var quote=Rules.Quote(R,selection);if(quote==null||tradeGo.Disabled||cargoGrids["cargo"].Cell!=TradeCell||
                cargoGrids["cargo"].GetGlobalRect().End.Y>=salvageSelection.GetGlobalRect().Position.Y||
                tradeSummary.GetGlobalRect().End.Y>=tradeGo.GetGlobalRect().Position.Y||
                tradeTotalLabel.Text!=(quote.amount+quote.bonus)+" кр.")throw new Exception("Source trade layout/quote");
            GD.Print("G1_R_TRADE_LAYOUT_OK compact=true quote_exact=true");
        }
        void VerifySourceReceipt(){
            if(receiptTotal.Text!="+"+(R.trade.amount+R.trade.bonus)||receiptTotal.Modulate.A<.999f||
                tradeTotalLabel.Text!=profile.credits+" кр.")throw new Exception("Source receipt presentation");
            GD.Print("G1_R_RECEIPT_LAYOUT_OK amount_exact=true balance_exact=true");
        }
    }
}
