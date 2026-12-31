using System.ComponentModel.DataAnnotations.Schema;
using static RMS.Models.Common.EnumForEntity;

namespace RMS.Models.Entity;

[Table("tblBaravordUser")]
public class clsBaravordUser:clsBaseEntity
{
    public Guid UserId { get; set; }
    public long Num { get; set; }

    /// <summary>
    /// شماره نسخه در زنجیره گردش همین صورت‌وضعیت؛ نسخه پیمانکار 1 و هر ارجاع یک واحد بیشتر.
    /// </summary>
    public int VersionNo { get; set; } = 1;

    /// <summary>مشخص می‌کند این افزایش/کاهش مبنای مقدار مصوب صورت‌وضعیت‌های بعدی است.</summary>
    public bool IsApprovedAmountSource { get; set; }

    /// <summary>
    /// شناسه نسخه‌ای از افزایش/کاهش که مقدار مصوب این صورت‌وضعیت از آن دریافت می‌شود؛
    /// مقدار NULL یعنی استفاده از برآورد اولیه قرارداد.
    /// </summary>
    public Guid? ApprovedAmountSourceId { get; set; }
    /// <summary>
    /// برآورد
    /// قرارداد   
    /// صورت وضعیت
    /// </summary>
    public NoeBarAvord Type { get; set; }
    public string NoeFBs { get; set; }
    public string Name { get; set; }
    public int Year { get; set; }
    [Column(TypeName = "decimal(18,4)")]
    public decimal? ZaribBalasari { get; set; }
    [Column(TypeName = "decimal(18,4)")]
    public decimal? ZaribManteghe { get; set; }

    public string? FromDate { get; set; }
    public string? ToDate { get; set; }

    ///پرنت
    ///در حالتی که صورت وضعیت باشد به یک قرار داد وابسته است 
    ///که آیدی آن در پرنت میاد
    [ForeignKey("BaravordUser")]
    public Guid? ParentId { get; set;  }
    public clsBaravordUser? BaravordUser { get; set; }

    //public bool IsCompleted { get; set; }

}
