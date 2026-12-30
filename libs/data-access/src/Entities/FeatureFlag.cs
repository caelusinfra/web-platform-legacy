using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class FeatureFlag
{
    public long Id { get; set; }

    public string Group { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Value { get; set; } = null!;
}
