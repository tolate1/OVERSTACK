using Godot;
using System;
namespace Overstack {
    public partial class ExpeditionGame {

        const float ArtPixelsPerUnit=50f;
        readonly System.Collections.Generic.Dictionary<string,Texture2D> originalTextures=new();
        sealed class CrateProjection {
            public Vector2 origin,offset,footprint;
            public float size;
        }
        readonly System.Collections.Generic.Dictionary<string,CrateProjection> originalCrates=new();
        CrateProjection CrateArt(string family){
            if(originalCrates.Count==0){
                string json=Godot.FileAccess.GetFileAsString("res://Assets/OriginalArt/crate_projection.json");
                using var doc=System.Text.Json.JsonDocument.Parse(json);
                foreach(var property in doc.RootElement.GetProperty("crates").EnumerateObject()){
                    var v=property.Value;
                    Vector2 Vec(string name){var a=v.GetProperty(name);return new Vector2(a[0].GetSingle(),a[1].GetSingle());}
                    originalCrates.Add(property.Name,new CrateProjection{origin=Vec("origin"),offset=Vec("offset"),footprint=Vec("footprint"),size=v.GetProperty("size").GetSingle()});
                }
                if(originalCrates.Count!=4)throw new InvalidOperationException("Original crate projections incomplete");
            }
            return originalCrates[family];
        }
        Texture2D OriginalTexture(string key){
            if(!originalTextures.TryGetValue(key,out var texture)){
                texture=GD.Load<Texture2D>("res://Assets/OriginalArt/"+key+".png");
                if(texture==null)throw new InvalidOperationException("Original artwork missing: "+key);
                originalTextures.Add(key,texture);
            }
            return texture;
        }
        // The current overhead camera has +Z up and -X to the right.
        // Art coordinates are source screen pixels (right/down), converted only
        // here; gameplay positions and collision coordinates remain unchanged.
        static Vector3 ArtOffset(float x,float y,float height=0)=>new(-x/ArtPixelsPerUnit,height,-y/ArtPixelsPerUnit);
        MeshInstance3D OriginalPlane(Node3D parent,string name,string textureKey,float width,float height,Vector2 origin,float elevation,int layer){
            float left=width*origin.X,right=left-width,top=height*origin.Y,bottom=top-height;
            var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            Vector3[] vertices={new(left,0,top),new(right,0,top),new(right,0,bottom),new(left,0,bottom)};
            Vector2[] uv={new(0,0),new(1,0),new(1,1),new(0,1)};
            foreach(int i in new[]{0,1,2,0,2,3}){tool.SetUV(uv[i]);tool.AddVertex(vertices[i]);}
            var material=new StandardMaterial3D{
                AlbedoTexture=OriginalTexture(textureKey),AlbedoColor=Colors.White,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled,
                RenderPriority=layer
            };
            var n=new MeshInstance3D{Name=name,Mesh=tool.Commit(),MaterialOverride=material,
                Position=new Vector3(0,elevation,0),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            parent.AddChild(n);return n;
        }
        void BuildOriginalCrate(){
            var a=CrateArt(R.crate.family);
            crateBody=new Node3D{Name="OriginalCrateBody",Position=CratePos()};world.AddChild(crateBody);
            var shadow=OriginalPlane(crateBody,"ContactShadow","crate_shadow",a.footprint.X*14.6f/ArtPixelsPerUnit,a.footprint.Y*12.8f/ArtPixelsPerUnit,new Vector2(.5f,.5f),.005f,-5);
            shadow.Position+=ArtOffset(4,5);
            OriginalPlane(crateBody,"Body","crate_"+R.crate.family+"_body",a.size/ArtPixelsPerUnit,a.size/ArtPixelsPerUnit,a.origin,.08f,-4);
            lid=new Node3D{Name="OriginalCrateLid",Position=CratePos()};world.AddChild(lid);
            OriginalPlane(lid,"Lid","crate_"+R.crate.family+"_lid",a.size/ArtPixelsPerUnit,a.size/ArtPixelsPerUnit,a.origin,.17f,-2);
        }
        Vector3 OriginalLidPosition(float pose){
            var a=CrateArt(R.crate.family);
            return CratePos()+ArtOffset(a.offset.X*a.size*pose,a.offset.Y*a.size*pose);
        }
        Node3D OriginalCrateItem(Item p){
            // Texture bounds have already been cropped to the source alpha bounds.
            return OriginalPlane(world,"OriginalSalvage","world_item_"+p.kind,1,1,new Vector2(.5f,.5f),.13f,-3);
        }
        void LayoutOriginalCrateItem(Item p,Node3D n){
            var hold=R.crate.hold;var a=CrateArt(R.crate.family);
            float bw=a.footprint.X*12-6,bh=a.footprint.Y*12-6,cw=bw/hold.width,ch=bh/hold.height;
            float x=-bw/2+(p.x+p.w*.5f)*cw,y=-bh/2+(p.y+p.h*.5f)*ch;
            var tex=OriginalTexture("world_item_"+p.kind);
            float scale=Mathf.Min((p.w*cw-1)/tex.GetWidth(),(p.h*ch-1)/tex.GetHeight())/ArtPixelsPerUnit;
            if(scale<=0)throw new InvalidOperationException("Invalid original item footprint: "+p.id);
            n.Position=CratePos()+ArtOffset(x,y,.13f);
            n.Scale=new Vector3(tex.GetWidth()*scale,1,tex.GetHeight()*scale);
        }

        Node3D originalEngineIdle,originalEngineMoving;
        MeshInstance3D originalHull;
        bool engineMoving;
        static readonly Color[] EngineColors={new("#e1faffed"),new("#64bfffcb"),new("#329cff54"),new("#329cff00")};
        static readonly float[] EngineStops={0,.19f,.52f,1};
        static Color ExhaustColor(float t){
            int i=t<=EngineStops[1]?0:t<=EngineStops[2]?1:2;
            return EngineColors[i].Lerp(EngineColors[i+1],Mathf.Clamp((t-EngineStops[i])/(EngineStops[i+1]-EngineStops[i]),0,1));
        }
        MeshInstance3D GradientMesh(Node3D parent,string name,Action<SurfaceTool> geometry,float height,int layer){
            var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);geometry(tool);
            var material=new StandardMaterial3D{
                AlbedoColor=Colors.White,VertexColorUseAsAlbedo=true,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled,RenderPriority=layer
            };
            var n=new MeshInstance3D{Name=name,Mesh=tool.Commit(),MaterialOverride=material,
                Position=new Vector3(0,height,0),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            parent.AddChild(n);return n;
        }
        static void ArtVertex(SurfaceTool t,float x,float y,Color color){t.SetColor(color);t.AddVertex(ArtOffset(x,y));}
        void BuildEngineGlow(Node3D parent){
            GradientMesh(parent,"OriginalEngineGlow",t=>{
                const float r=19,cy=r*.75f,rad=r*.90f;
                Color center=new("#79caff99"),edge=new("#4ba8ff00");
                for(int i=0;i<48;i++){
                    float a=i*Mathf.Tau/48,b=(i+1)*Mathf.Tau/48;
                    ArtVertex(t,0,cy,center);
                    ArtVertex(t,rad*Mathf.Cos(a),cy+rad*Mathf.Sin(a),edge);
                    ArtVertex(t,rad*Mathf.Cos(b),cy+rad*Mathf.Sin(b),edge);
                }
            },.19f,-1);
        }
        Node3D BuildEngineTrail(Node3D parent,string hull,bool moving){
            // Native tessellation of the original actor() twin quadratic exhaust paths.
            const float r=19;float tail=r*(moving?2.45f:.86f);
            float root=r*(hull=="vector"?1.04f:hull=="frontier"?.98f:.46f);
            float ctrl=hull=="vector"?root+tail*.35f:r*.9f;
            float gradientRoot=r*(hull=="vector"?1.04f:hull=="frontier"?.98f:.45f);
            float spread=r*(hull=="vector"?.789f:hull=="frontier"?.279f:.32f);
            var n=new Node3D{Name=moving?"OriginalMovingExhaust":"OriginalIdleExhaust"};parent.AddChild(n);
            GradientMesh(n,"TwinExhaust",t=>{
                foreach(float cx in new[]{-spread,spread}){
                    Vector2 Pt(float u,int side){
                        float v=1-u;
                        return new Vector2(cx+side*(2*v*v+8*v*u),v*v*root+2*v*u*ctrl+u*u*(root+tail));
                    }
                    void Emit(Vector2 p)=>ArtVertex(t,p.X,p.Y,ExhaustColor((p.Y-gradientRoot)/tail));
                    for(int i=0;i<40;i++){
                        float a=i/40f,b=(i+1)/40f;
                        var l=Pt(a,-1);var rr=Pt(a,1);var ln=Pt(b,-1);var rn=Pt(b,1);
                        Emit(l);Emit(rr);Emit(rn);Emit(l);Emit(rn);Emit(ln);
                    }
                }
            },.20f,-1);
            return n;
        }
        void SyncOriginalEngine(){
            if(!GodotObject.IsInstanceValid(originalEngineIdle)||!GodotObject.IsInstanceValid(originalEngineMoving))return;
            bool active=R.phase=="combat";
            originalEngineIdle.Visible=active&&!engineMoving;
            originalEngineMoving.Visible=active&&engineMoving;
            if(GodotObject.IsInstanceValid(originalHull))
                ((StandardMaterial3D)originalHull.MaterialOverride).AlbedoColor=new Color(1,1,1,R.invulnerability>0?.78f:1f);
        }
        Node3D BuildOriginalMerchant(){
            var n=new Node3D{Name="OriginalMerchant",Position=TraderPos()};world.AddChild(n);
            var texture=OriginalTexture("merchant_top");float w=85/ArtPixelsPerUnit,h=w*texture.GetHeight()/texture.GetWidth();
            var shadow=OriginalPlane(n,"MerchantShadow","merchant_shadow",w*.86f,h*.8f,new Vector2(.5f,.5f),.006f,-5);
            shadow.Position+=ArtOffset(4,8);
            OriginalPlane(n,"Transport","merchant_top",w,h,new Vector2(.5f,.5f),.11f,-2);
            var color=new Color(Rules.Buyer(R.room).id switch{"industry"=>"#a3bfc9","collector"=>"#b5a2cf","runner"=>"#d0b181",_=>"#a5c4aa"});
            GradientMesh(n,"BuyerMark",t=>{
                ArtVertex(t,-12,18,color);ArtVertex(t,12,18,color);ArtVertex(t,12,21,color);
                ArtVertex(t,-12,18,color);ArtVertex(t,12,21,color);ArtVertex(t,-12,21,color);
            },.14f,-1);
            return n;
        }
        Node3D originalHullShadow;
        void BuildOriginalHull(Node3D craft,string hull){
            // Reference actor(S.hero,x,y,19,angle): ready friendly art = r*2.45.
            // Keep the 3D mount and all muzzle transforms alive for native FX.
            float size=19*2.45f/ArtPixelsPerUnit;
            originalHull=OriginalPlane(craft,"OriginalHull","actor_"+hull,size,size,new Vector2(.5f,.5f),.22f,0);
            BuildEngineGlow(craft);
            originalEngineIdle=BuildEngineTrail(craft,hull,false);
            originalEngineMoving=BuildEngineTrail(craft,hull,true);
            engineMoving=false;SyncOriginalEngine();
            originalHullShadow=OriginalPlane(world,"OriginalHullShadow","fx_enemy_contact_shadow",3*19/ArtPixelsPerUnit,3*19/ArtPixelsPerUnit,new Vector2(.5f,.5f),.015f,-5);
            BuildHullIndicators(craft,hull);
        }
        void SyncOriginalHullShadow(){
            if(GodotObject.IsInstanceValid(originalHullShadow))originalHullShadow.Position=ship.Position+ArtOffset(3,19*.25f+3,.015f);
            SyncOriginalEngine();
            // The original actor is rendered at 78% opacity during invulnerability.
            if(GodotObject.IsInstanceValid(originalHull))SetFXAlpha(originalHull,R.invulnerability>0?.78f:1f);
            SyncHullEvolution();
            SyncHullIndicators();
        }
        // Original web draw(): image at (-80,-180,520,880) in a 360x520
        // battlefield. The portable simulation uses source pixels / 50.
        // Centre remains (0,0); top of the original texture is world +Z.
        Node3D OriginalGround(int biome){
            string path="res://Assets/OriginalArt/ground_"+biome+".jpg";
            var texture=GD.Load<Texture2D>(path);
            if(texture==null)throw new InvalidOperationException("Original artwork missing: "+path);
            var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            Vector3[] vertices={new(-5.2f,-.04f,8.8f),new(5.2f,-.04f,8.8f),new(5.2f,-.04f,-8.8f),new(-5.2f,-.04f,-8.8f)};
            // Camera right is -X: match source image left/right rather than mirror it.
            Vector2[] uv={new(1,0),new(0,0),new(0,1),new(1,1)};
            foreach(int i in new[]{0,1,2,0,2,3}){tool.SetUV(uv[i]);tool.AddVertex(vertices[i]);}
            var material=new StandardMaterial3D{
                AlbedoTexture=texture,AlbedoColor=Colors.White,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled
            };
            var ground=new MeshInstance3D{Name="Original battlefield artwork",Mesh=tool.Commit(),MaterialOverride=material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            world.AddChild(ground);return ground;
        }
    }
}
