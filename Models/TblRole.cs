using System;
using System.Collections.Generic;

namespace WebDatLichKham.Models;

public partial class TblRole
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public string? Description { get; set; }

    public virtual ICollection<TblUser> TblUsers { get; set; } = new List<TblUser>();
}
