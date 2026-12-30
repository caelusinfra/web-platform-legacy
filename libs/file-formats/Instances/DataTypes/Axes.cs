#nullable disable
using System;
using Aisaka.FileFormats.Instances.Enums;

namespace Aisaka.FileFormats.Instances.DataTypes
{
    [Flags]
    public enum Axes
    {
        X = 1 << Axis.X,
        Y = 1 << Axis.Y,
        Z = 1 << Axis.Z,
    }
}
