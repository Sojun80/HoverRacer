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
    }
}
