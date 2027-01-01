using System.Collections.Generic;
using Godot;

namespace HoverRacer
{
    /// <summary>
    /// What shows the way at night on any track: small glowing marks along both edges, and a lantern on a
    /// post every 20 m, left and right in turn. Only something to see: you drive through them.
    /// </summary>
    public partial class RoadLights : Node3D
    {
        private const int MarkEvery = 5, PostEvery = 10; // samples, 2 m each
        private static readonly Color Amber = new Color(1.0f, 0.62f, 0.22f);

        private readonly List<OmniLight3D> _lamps = new List<OmniLight3D>();
        private readonly List<Transform3D> _marks = new List<Transform3D>(), _posts = new List<Transform3D>(), _globes = new List<Transform3D>();

        public static RoadLights Build(TrackPath track)
        {
            var lights = new RoadLights { Name = "RoadLights" };
            lights.Along(track, track);
            if (track.Branch != null) lights.Along(track, track.Branch);

            var glow = new StandardMaterial3D { AlbedoColor = Amber, EmissionEnabled = true, Emission = Amber, EmissionEnergyMultiplier = 3.0f };
            var post = new StandardMaterial3D { AlbedoColor = new Color(0.16f, 0.10f, 0.06f), Roughness = 0.9f };
            Mesh marker = track.Snow
                ? new CapsuleMesh { Radius = 0.105f, Height = 1.6f, RadialSegments = 12, Rings = 3 }
                : new BoxMesh { Size = new Vector3(0.22f, 0.10f, 1.6f) };
            lights.Show("Marks", marker, glow, lights._marks);
            if (track.Snow) lights.AddStreetLanterns();
            else
            {
                lights.Show("Posts", new BoxMesh { Size = new Vector3(0.18f, 4.4f, 0.18f) }, post, lights._posts);
                lights.Show("Globes", new BoxMesh { Size = new Vector3(0.42f, 0.55f, 0.42f) }, glow, lights._globes);
            }

            foreach (OmniLight3D lamp in lights._lamps) lamp.LightEnergy = 17.0f * Mathf.Lerp(DayLight.LampStrength, 1.0f, 0.3f);
            lights.Follow(SceneryDetail.Level);
            return lights;
        }

        /// <summary>In the mountains: cast iron lanterns with snow on their hats and a soft glow round them.</summary>
        private void AddStreetLanterns()
        {
            var crowd = new CraftedCrowd { Name = "Lanterns" };
            crowd.Define("Lantern", WinterThings.Lantern(true, true), WinterThings.Lantern(false, true), SnowProps.Crafted, 90.0f, 0.0f, 80.0f, false);
            crowd.Define("LanternGlow", WinterThings.Glow(3.4f), null, CraftedLook.Halo(), 260.0f, 0.0f, 80.0f, false, 2.0f);
            foreach (Transform3D at in _posts)
            {
                Vector3 foot = at.Origin - Vector3.Up * 1.9f;
                crowd.Add("Lantern", new Transform3D(new Basis(Vector3.Up, foot.X * 0.7f + foot.Z), foot), Colors.White);
                crowd.Add("LanternGlow", new Transform3D(Basis.Identity, foot + Vector3.Up * 4.3f), Colors.White);
            }

            crowd.Commit();
            AddChild(crowd);
        }

        public override void _Ready() { SceneryDetail.Changed += Follow; }
        public override void _ExitTree() { SceneryDetail.Changed -= Follow; }

        /// <summary>Lamps go out further ahead at higher DETAIL levels.</summary>
        private void Follow(float level)
        {
            foreach (OmniLight3D lamp in _lamps) lamp.DistanceFadeBegin = Mathf.Lerp(130.0f, 260.0f, level);
        }

        private void Along(TrackPath track, TrackPath road)
        {
            for (int i = 0; i < road.Segments; i += MarkEvery)
            {
                if (road.Gap[i] || Covered(track, road, i)) continue;
                foreach (int side in new[] { -1, 1 })
                {
                    bool curb = track.Snow && SnowScenery.HasCurb(track, road, i, side);
                    float out_ = Edge(road, i, side) - (curb ? 0.5f : 0.25f);
                    if (OnRoad(track, road, i, side, out_ + 0.5f)) continue;
                    float lift = curb ? SnowScenery.CurbHeight : 0.06f;
                    var basis = new Basis(road.Rights[i], road.Ups[i], -road.Tangents[i]).Orthonormalized();
                    if (track.Snow) basis *= new Basis(Vector3.Right, Mathf.Pi * 0.5f).Scaled(new Vector3(1, 0.5f, 1));
                    _marks.Add(new Transform3D(basis, road.Points[i] + road.Rights[i] * side * out_ + road.Ups[i] * lift));
                }

                if (i % PostEvery != 0) continue;
                int first = i % (PostEvery * 2) == 0 ? 1 : -1;
                // Off to one side where there is ground, on the very edge of a bridge or a walled road.
                float beyond = Raised(track, road, i) ? 0.45f : 1.6f;
                foreach (int side in new[] { first, -first })
                {
                    if (road.RampBehind(i, side) || OnRoad(track, road, i, side, Edge(road, i, side) + beyond)) continue;
                    AddLantern(road, i, side, Edge(road, i, side) + beyond);
                    break;
                }
            }
        }

        private void AddLantern(TrackPath road, int i, int side, float out_)
        {
            Vector3 foot = road.Points[i] + road.Rights[i] * side * out_;
            _posts.Add(new Transform3D(Basis.Identity, foot + Vector3.Up * 1.9f));
            _globes.Add(new Transform3D(Basis.Identity, foot + Vector3.Up * 4.3f));
            var lamp = new OmniLight3D
            {
                Position = foot + Vector3.Up * 4.6f - road.Rights[i] * side * 1.2f,
                OmniRange = 22.0f,
                OmniAttenuation = 1.1f,
                LightColor = Amber,
                LightVolumetricFogEnergy = 0.12f,
                LightSpecular = 0.3f,
                ShadowEnabled = false,
                DistanceFadeEnabled = true,
                DistanceFadeLength = 60.0f,
            };
            _lamps.Add(lamp);
            AddChild(lamp);
        }

        /// <summary>Metres from the centre line to the road's edge. Negative on the left where an alternate route is cut off against the main road.</summary>
        private static float Edge(TrackPath road, int i, int side) => side < 0 && road.LeftEdge.Count > i ? road.LeftEdge[i] : road.HalfWidth(i);

        /// <summary>Whether something this far out would stand on any other piece of road.</summary>
        private static bool OnRoad(TrackPath track, TrackPath road, int i, int side, float out_)
        {
            Vector3 at = road.Points[i] + road.Rights[i] * side * out_;
            foreach (TrackPath other in new[] { track, track.Branch })
            {
                if (other == null) continue;
                for (int k = 0; k < other.Count; k++)
                {
                    if (other == road && Mathf.Abs(k - i) < 30) continue;
                    Vector3 off = at - other.Points[k];
                    if (Mathf.Abs(off.Y) > 6.0f || new Vector2(off.X, off.Z).LengthSquared() > 900.0f || Mathf.Abs(off.Dot(other.Tangents[k])) > TrackPath.Step) continue;
                    float across = off.Dot(other.Rights[k]);
                    if (across < other.HalfWidth(k) + 0.3f && across > -Edge(other, k, -1) - 0.3f) return true;
                }
            }

            return false;
        }

        /// <summary>Under a roof with lamps of its own, or in the hollow log, where a post would stand in the wall.</summary>
        private static bool Covered(TrackPath track, TrackPath road, int i)
        {
            foreach (CoastPlace p in road.Places)
            {
                if (p.Kind is (CoastKind.GrandHotel or CoastKind.Tunnel or CoastKind.Aquarium or CoastKind.GlassTunnel) && i >= p.From - 2 && i <= p.To + 2) return true;
            }

            if (track.Snow && road != track && i >= track.Snowfields.CaveFrom - 2 && i <= track.Snowfields.CaveTo + 2) return true;
            foreach (TrackMachine m in road.Machines)
            {
                if ((m.Name is "crusher" or "drum" or "truck" or "furnace") && i >= m.From - 8 && i <= m.To + 8) return true;
            }

            return track.Forest && road == track && i >= track.Woods.LogFrom - 2 && i <= track.Woods.LogTo + 2;
        }

        private static bool Raised(TrackPath track, TrackPath road, int i)
        {
            foreach (CoastPlace p in road.Places)
            {
                if (p.Kind is (CoastKind.Bridge or CoastKind.Lighthouse) && i >= p.From && i <= p.To) return true;
            }

            if (track.Forest) return ForestTerrain.OnDeck(track, road, i);
            if (track.Scrap) return road.OnBridge(i);
            return !track.Coast && !track.Snow;
        }

        private void Show(string name, Mesh mesh, Material material, List<Transform3D> at)
        {
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = at.Count };
            for (int i = 0; i < at.Count; i++) many.SetInstanceTransform(i, at[i]);
            AddChild(new MultiMeshInstance3D { Name = name, Multimesh = many, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }
}
