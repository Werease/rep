using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Projects")]
[Index(nameof(Review), nameof(Deleted), nameof(Withdrawn))]
[Index(nameof(SellerId))]
public class Project
{
    public bool ModerationHidden { get; set; }
    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
    public string SearchText { get; set; } = "";
    public int SearchVersion { get; set; }
    public string SearchTitle { get; set; } = "";
    public string SearchTechnologies { get; set; } = "";
    public string SearchTitleLexemes { get; set; } = "";
    public string SearchSummaryLexemes { get; set; } = "";
    public string SearchTechnologyLexemes { get; set; } = "";
    public string SearchLexemes { get; set; } = "";
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("SellerId")]
    public Guid SellerId { get; set; }

    [MaxLength(120)]
    [Required]
    [Column("Title")]
    public string Title { get; set; } = "";

    [MaxLength(300)]
    [Required]
    [Column("Tagline")]
    public string Tagline { get; set; } = "";

    [Required]
    [Column("Description")]
    public string Description { get; set; } = "";

    [Required]
    [Column("Price")]
    [Precision(14, 2)]
    public decimal Price { get; set; }

    [Required]
    [Column("Category")]
    public string Category { get; set; } = "SaaS";

    [Required]
    [Column("Stage")]
    public string Stage { get; set; } = "MVP";

    [Required]
    [Column("StackJson")]
    public string StackJson { get; set; } = "[]";

    [Required]
    [Column("LanguagesJson")]
    public string LanguagesJson { get; set; } = "{}";

    [Required]
    [Column("AssetsJson")]
    public string AssetsJson { get; set; } = "[\"Исходный код\"]";

    [Required]
    [Column("ScreenshotsJson")]
    public string ScreenshotsJson { get; set; } = "[]";

    [Required]
    [Column("Cover")]
    public string Cover { get; set; } = "orbit";

    [Column("DemoUrl")]
    public string? DemoUrl { get; set; }

    [Required]
    [Column("License")]
    public string License { get; set; } = "Не указана";

    [Required]
    [Column("Dependencies")]
    public string Dependencies { get; set; } = "Требуют проверки покупателем";

    [Required]
    [Column("RightsConfirmed")]
    public bool RightsConfirmed { get; set; }

    [Required]
    [Column("Source")]
    public string Source { get; set; } = "demo";

    [Column("Repository")]
    public string? Repository { get; set; }

    [Required]
    [Column("PrivateRepository")]
    public bool PrivateRepository { get; set; }

    [Column("CommitSha")]
    public string? CommitSha { get; set; }

    [Column("ArchivePath")]
    public string? ArchivePath { get; set; }

    [Required]
    [Column("Review")]
    public string Review { get; set; } = "draft";

    [Column("ReviewReason")]
    public string? ReviewReason { get; set; }

    [Required]
    [Column("Withdrawn")]
    public bool Withdrawn { get; set; }

    [Required]
    [Column("Sold")]
    public bool Sold { get; set; }

    [Required]
    [Column("Deleted")]
    public bool Deleted { get; set; }

    [Required]
    [Column("Featured")]
    public bool Featured { get; set; }

    [Required]
    [Column("Views")]
    public int Views { get; set; }

    [Column("AuditScore")]
    public int? AuditScore { get; set; }

    [Column("AuditAt")]
    public DateTime? AuditAt { get; set; }

    [Required]
    [Column("AuditSummary")]
    public string AuditSummary { get; set; } = "Аудит ещё не проводился";

    [Required]
    [Column("CodeUpdatedAt")]
    public DateTime CodeUpdatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [Column("UpdatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string Status => Deleted || ModerationHidden ? "hidden" : Sold ? "sold" : Withdrawn ? "hidden" : Review == "approved" ? "selling" : Review;
}
