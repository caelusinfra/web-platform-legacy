using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class WebSetting
{
    public int Id { get; set; }
    public string GroupName { get; set; }
    public string Name { get; set; }
    public string Type { get; set; }
    public string Value { get; set; }
    public string Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastModified { get; set; }
}
