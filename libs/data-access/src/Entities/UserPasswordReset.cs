using System;
using System.Collections.Generic;

namespace Aisaka.DataAccess.Entities;

public partial class UserPasswordReset
{
    public string Id { get; set; } = null!;

    public long UserId { get; set; }

    public int Status { get; set; }

    public string SocialUrl { get; set; } = null!;

    public string VerificationPhrase { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
