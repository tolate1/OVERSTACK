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
        Node3D originalHullShadow;
        void BuildOriginalHull(Node3D craft,string hull){
            // Reference actor(S.hero,x,y,19,angle): ready friendly art = r*2.45.
            // Keep the 3D mount and all muzzle transforms alive for native FX.
            float size=19*2.45f/ArtPixelsPerUnit;
            OriginalPlane(craft,"OriginalHull","actor_"+hull,size,size,new Vector2(.5f,.5f),.22f,0);
            originalHullShadow=OriginalPlane(world,"OriginalHullShadow","hull_shadow",2*19*1.32f/ArtPixelsPerUnit,2*19*1.11f/ArtPixelsPerUnit,new Vector2(.5f,.5f),.015f,-1);
        }
        void SyncOriginalHullShadow(){
            if(GodotObject.IsInstanceValid(originalHullShadow))originalHullShadow.Position=ship.Position+ArtOffset(3,19*.25f+3,.015f);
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
