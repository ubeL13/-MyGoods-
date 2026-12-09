using System.ComponentModel.DataAnnotations;

namespace MyGoods.Dto.WriteOffs;

/// <summary>
/// Отклонение заявки на списание.
/// </summary>
public class WriteOffRejectDto
{
    /// <summary>
    /// Причина отклонения — её увидит кладовщик.
    /// </summary>
    [Required(ErrorMessage = "Укажите причину отклонения.")]
    [MaxLength(500, ErrorMessage = "Причина не длиннее 500 символов.")]
    public string Reason { get; set; } = string.Empty;
}
