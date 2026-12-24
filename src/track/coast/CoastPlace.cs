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
        TownGate,    // an arch under a clock tower
        OverHouse,   // a house built over the street
        Aqueduct,    // stone arches in a line from sample From to sample To, over the road at both
        BigWheel,    // stands over the road at From
    }

    /// <summary>A boulder in a corner cut: metres past the road's edge at a sample, on one side (-1 left, +1 right), and how big it is.</summary>
    public struct CoastBoulder
    {
        public int At, Side;
        public float Out, Size;
    }

    /// <summary>A place on samples From to To of a path. From may be negative on a loop, for a place that spans the start line.</summary>
    public class CoastPlace
    {
        public CoastKind Kind;
        public string Name = "";
        public int From, To;
    }
}
