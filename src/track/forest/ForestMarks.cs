using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>
    /// Where the parts of a Forest track are, in samples of its main road (the High Walk:
    /// of the alternate route), and the choices that are easy to change.
    /// </summary>
    public class ForestMarks
    {
        /// <summary>Lone giant trees standing in the corner cuts. False leaves the cuts empty.</summary>
        public bool GiantsInCuts = true;
        /// <summary>False: the lone giants are solid and bare, like boulders. True: each gets a ring of timber fence.</summary>
        public bool FenceGiants;
        public readonly List<ForestGiant> Giants = new List<ForestGiant>();

        public int Lip, Land;               // the gully: the road stops at Lip and starts again at Land
        public int LogFrom, LogTo;          // the hollow log the road runs through
        public int Pond, PondEnd;           // the bend round the mill pond
        public int WalkFrom, WalkTo;        // where the alternate route is a wooden deck on stilts
        public (int From, int To) Mill;     // the straight past the sawmill
        public (int From, int Ford1, int Ford2, int To) Creek; // the stream beside the creek road, and where it crosses
    }

    /// <summary>A lone giant: metres past the road's edge at a sample, on one side (-1 left, +1 right), and how thick it is.</summary>
    public struct ForestGiant
    {
        public int At, Side;
        public float Out, Radius;
    }
}
