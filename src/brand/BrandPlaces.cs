namespace HoverRacer
{
    /// <summary>Where the engine makers' signs stand on the maps whose road is still in C#. Track files have "brand" lines instead.</summary>
    public static class BrandPlaces
    {
        public static void AddTo(TrackPath path)
        {
            BrandMark v = BrandMark.Varrow, i = BrandMark.Ilumeen, d = BrandMark.Drumlok;
            // Metres along the road, and past its edge. Keep each on the outside of the turn that follows, so it hides nothing.
            void Put(BrandMark brand, string kind, float metres, int side = 1, float out_ = 0.0f)
            {
                path.Brands.Add(new BrandPlace { Brand = brand, Kind = kind, At = (int)(metres / TrackPath.Step), Side = side, Out = out_ });
            }

            if (path.NightCity) // neon, and only on what stands there already or over the road
            {
                Put(v, "wall", 700, 1);
                Put(v, "arch", 1200);
                Put(i, "wall", 1430, -1);
                Put(d, "wall", 1650, 1);
                Put(i, "arch", 1640);
                Put(v, "wall", 2490, -1);
                Put(d, "arch", 2840);
                Put(i, "wall", 3060, 1);
                Put(v, "arch", 3240);
                Put(d, "wall", 3560, -1);
                Put(i, "wall", 3930, 1);
                Put(v, "wall", 4180, -1);
                Put(i, "arch", 4240);
            }
            else if (path.Coast)
            {
                Put(i, "arch", 200);
                Put(v, "flags", 3830, -1, 6.0f);
                Put(d, "arch", 720);
                Put(v, "board", 1520, 1, 14.0f);
                Put(i, "board", 1840, 1, 7.0f);
                Put(d, "board", 2160, -1, 14.0f);
                Put(v, "board", 2440, -1, 5.0f);
                Put(i, "flags", 2560, -1, 5.0f);
                Put(i, "arch", 2720);
                Put(v, "arch", 3400);
                Put(d, "board", 3960, -1, 10.0f);
            }
            else if (path.Snow)
            {
                Put(d, "arch", 160);
                Put(v, "board", 440, 1, 6.0f);
                Put(i, "board", 680, -1, 6.0f);
                Put(d, "arch", 920);
                Put(v, "flags", 960, 1, 5.0f);
                Put(i, "board", 1200, -1, 6.0f);
                Put(d, "board", 2080, -1, 6.0f);
                Put(v, "arch", 2640);
                Put(i, "board", 2720, -1, 5.0f);
                Put(d, "flags", 3400, -1, 5.0f);
                Put(v, "board", 3760, 1, 14.0f);
            }
            else if (path.Name == "Figure 8")
            {
                Put(v, "wall", 24, 1);
                Put(d, "arch", 120);
                Put(i, "wall", 130, -1);
                Put(d, "wall", 700, 1);
                Put(v, "arch", 760);
                Put(i, "wall", 1240, -1);
            }
        }
    }
}
