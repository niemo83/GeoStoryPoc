using System;
using System.Collections.Generic;

namespace GeoStory.Core
{
    // The kinds of object a setting is made of. The same list as the Flutter
    // look-around view, so the two apps can be compared.
    public enum SpriteKind
    {
        Pine,
        Cottage,
        Windmill,
        Lighthouse,
        Boat,
        LookoutTower,
        ClockTower,
        Fountain,
        Flower,
        Lake,
        Water,
        Trail,
    }

    // One object, placed by compass direction and distance from the middle of the square.
    public readonly struct Placement
    {
        // The horizon, in metres. Distance 1 is this far from the middle.
        public const double HorizonMeters = 50;

        public Placement(SpriteKind kind, double azimuthDegrees, double distance, double size, int variant, double widthDegrees)
        {
            Kind = kind;
            AzimuthDegrees = azimuthDegrees;
            Distance = distance;
            Size = size;
            Variant = variant;
            WidthDegrees = widthDegrees;
        }

        public SpriteKind Kind { get; }

        // 0 is north and 90 is east.
        public double AzimuthDegrees { get; }

        // 0 is the middle of the square and 1 is the horizon.
        public double Distance { get; }

        // Size relative to a standard object of this kind.
        public double Size { get; }

        // Picks colours and small differences between objects of the same kind.
        public int Variant { get; }

        // How wide a lake, water band or trail is, in degrees of view.
        public double WidthDegrees { get; }

        public double EastMeters
        {
            get { return Math.Sin(AzimuthDegrees * Math.PI / 180) * Distance * HorizonMeters; }
        }

        public double NorthMeters
        {
            get { return Math.Cos(AzimuthDegrees * Math.PI / 180) * Distance * HorizonMeters; }
        }
    }

    // Everything needed to build one setting: its objects and its colours (as 0xAARRGGBB).
    public sealed class SettingLayout
    {
        public SettingLayout(SceneSetting setting, IReadOnlyList<Placement> placements, uint groundTop,
            uint groundBottom, uint farHills, uint nearHills, double hillHeight, double hillPhaseDegrees)
        {
            Setting = setting;
            Placements = placements;
            GroundTop = groundTop;
            GroundBottom = groundBottom;
            FarHills = farHills;
            NearHills = nearHills;
            HillHeight = hillHeight;
            HillPhaseDegrees = hillPhaseDegrees;
        }

        public SceneSetting Setting { get; }

        // Ordered from far to near.
        public IReadOnlyList<Placement> Placements { get; }

        public uint GroundTop { get; }
        public uint GroundBottom { get; }
        public uint FarHills { get; }
        public uint NearHills { get; }

        // How tall the hills on the horizon are. 0.1 is the usual height.
        public double HillHeight { get; }

        // Turns the ring of hills so that squares differ.
        public double HillPhaseDegrees { get; }
    }
}
