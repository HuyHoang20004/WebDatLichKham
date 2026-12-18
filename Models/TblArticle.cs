using System;

namespace WebDatLichKham.Models;

public partial class TblArticle
{
    public int ArticleId { get; set; }
    public string? CategoryId { get; set; }
    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;
    public string? Image { get; set; }
    public int Views { get; set; }
    public int? DoctorId { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual TblDoctor? Doctor { get; set; }
}
