using Godot;
using System.Collections.Generic;

namespace HoverRacer
{
    /// <summary>A warm light by the door of each village house, on at night like the lanterns along the road.</summary>
    public partial class PorchLights : Node3D
    {
        private readonly List<OmniLight3D> _lamps = new List<OmniLight3D>();

        public PorchLights() { }

        public PorchLights(List<Vector3> at)
        {
            Name = "PorchLights";
            Visible = false;
            foreach (Vector3 p in at)
            {
                var lamp = new OmniLight3D
                {
                    Position = p, OmniRange = 11.0f, OmniAttenuation = 1.2f, LightColor = new Color(1.0f, 0.62f, 0.30f), LightEnergy = 4.5f, LightSpecular = 0.2f,
                    LightVolumetricFogEnergy = 0.0f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeLength = 40.0f,
                };
                _lamps.Add(lamp);
                AddChild(lamp);
            }
        }

        public override void _Process(double delta)
        {
            // Not at PLAIN: weaker graphics cards have enough to do with the lanterns.
            Visible = DayLight.RoadLamps && SceneryDetail.Level > 0.125f;
            float reach = Mathf.Lerp(60.0f, 180.0f, SceneryDetail.Level);
            if (Visible && !Mathf.IsEqualApprox(_lamps.Count > 0 ? _lamps[0].DistanceFadeBegin : reach, reach)) foreach (OmniLight3D lamp in _lamps) lamp.DistanceFadeBegin = reach;
        }
    }
}
