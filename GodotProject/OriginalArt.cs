using Godot;
using System;
namespace Overstack {
    public partial class ExpeditionGame {
        // Original web draw(): image at (-80,-180,520,880) in a 360x520
        // battlefield. The portable simulation uses source pixels / 50.
        // Centre remains (0,0); top of the original texture is world +Z.
        Node3D OriginalGround(int biome){
            string path="res://Assets/OriginalArt/ground_"+biome+".jpg";
            var texture=GD.Load<Texture2D>(path);
            if(texture==null)throw new InvalidOperationException("Original artwork missing: "+path);
            var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
            Vector3[] vertices={new(-5.2f,-.04f,8.8f),new(5.2f,-.04f,8.8f),new(5.2f,-.04f,-8.8f),new(-5.2f,-.04f,-8.8f)};
            Vector2[] uv={new(0,0),new(1,0),new(1,1),new(0,1)};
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
