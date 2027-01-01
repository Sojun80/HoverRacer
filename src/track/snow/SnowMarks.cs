namespace HoverRacer
{
    /// <summary>Where the parts of a Snow track are, in samples of its main road (the cave: of the alternate route).</summary>
    public class SnowMarks
    {
        public int Lip, Land;               // the crevasse: the road stops at Lip and starts again at Land
        public int LakeFrom, LakeTo;        // the frozen lake
        public float LakeLevel;
        public int CaveFrom, CaveTo;        // the ice cave, on the alternate route
        public (int From, int To) Village, Stadium, Pines;
        public SnowRidge[] Ridges = System.Array.Empty<SnowRidge>();
        public (int From, int To) Tight = (-1, -1); // main road where the out of bounds line lies close to the road (SnowBounds.cs)
        public Godot.Rect2? Frame;          // the land is laid out round this, so that it stays put when a road inside it is moved
        public SnowJump[] Jumps = System.Array.Empty<SnowJump>(); // where skiers and snowmobiles jump over the road (FlyOver.cs)
        public (int Sample, int Count, float Spread)[] Snowmen; // where they cross, how many, over how many metres of road
    }

    /// <summary>Skiers or snowmobiles jumping over the road, from one side to the other.</summary>
    public struct SnowJump
    {
        public int Sample;          // where they cross
        public int Side;            // the side they come from, -1 left, 1 right
        public bool Sleds;          // snowmobiles, not skiers
        public int Count;
        public float RunIn, RunOut; // metres from the middle of the road to where they start and end
    }

    /// <summary>
    /// A ridge of snow with rocks and thick trees between the two legs of a tight bend, so that nobody can drive straight
    /// across. It runs along the middle between the legs, starting far enough in that the inside can still be clipped.
    /// </summary>
    public struct SnowRidge
    {
        public int Bend;     // the sample in the middle of the bend
        public int From, To; // samples before and after it: the ridge runs from halfway between the first two to halfway between the last two
        public float Tall;
    }
}
