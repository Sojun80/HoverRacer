namespace HoverRacer
{
    /// <summary>What stands along a stretch of a Coast track.</summary>
    public enum CoastKind
    {
        Quay,        // marina on the left, waterfront on the right
        Village,     // old town houses close on both sides
        GrandHotel,  // the road runs through the building
        Lookout,     // open clifftop edge
        Tunnel,      // through solid ground
        Beach,       // sand on the left, a row of hotels on the right
        Bridge,      // over open water
        Lighthouse,  // stands in the middle of the corner
        Aquarium,    // the building the alternate route goes down through
        GlassTunnel, // along the sea bed
    }

    /// <summary>A place on samples From to To of a path. From may be negative on a loop, for a place that spans the start line.</summary>
    public class CoastPlace
    {
        public CoastKind Kind;
        public string Name = "";
        public int From, To;
    }
}
