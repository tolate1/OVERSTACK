namespace Overstack {
    // Source Canvas 360x520; 50 px/world unit. Camera right is -X
    // and screen down is -Z. Persisted native positions stay native.
    public static class SourceArena {
        public const float Width=360,Height=520,PixelsPerUnit=50;
        public const float MoveX=(Width/2-12)/PixelsPerUnit,MoveZ=(Height/2-12)/PixelsPerUnit;
        public static float X(float screenX)=>(Width/2-screenX)/PixelsPerUnit;
        public static float Z(float screenY)=>(Height/2-screenY)/PixelsPerUnit;
        public static float ScreenX(float nativeX)=>Width/2-nativeX*PixelsPerUnit;
        public static float ScreenY(float nativeZ)=>Height/2-nativeZ*PixelsPerUnit;
        public static ArrivalPoint Point(float screenX,float screenY)=>new ArrivalPoint{x=X(screenX),z=Z(screenY)};
        public static ArrivalPoint CratePoint(Crate crate){
            var p=crate.spot switch{0=>Point(Width*.24f,Height*.30f),1=>Point(Width*.76f,Height*.30f),
                2=>Point(Width*.24f,Height*.56f),3=>Point(Width*.76f,Height*.56f),_=>Point(Width*.50f,Height*.23f)};
            // Existing saves store a spot index, not its resolved position.
            // Keep the old crate and pending dock location until next room.
            if(crate.projectionVersion==0)p.x=-p.x;
            return p;
        }
    }
}
