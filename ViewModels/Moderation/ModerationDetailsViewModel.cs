using System;
using System.Collections.Generic;

namespace Projet.ViewModels.Moderation
{
    public class ModerationDetailsVM
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;

        public bool EmailConfirmed { get; set; }
        public string? PhoneNumber { get; set; }
        public bool TwoFactorEnabled { get; set; }

        public bool IsLockedOut { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public int AccessFailedCount { get; set; }

        public List<string> Roles { get; set; } = new();

        
        public Dictionary<string, string> Claims { get; set; } = new();
    }
}
