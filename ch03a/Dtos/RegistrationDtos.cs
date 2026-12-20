using System.ComponentModel.DataAnnotations;
using EduHub.Api.Domain;

namespace EduHub.Api.Dtos;

public record RegistrationDto(
    int Id, int MemberId, string MemberName, int CourseId, RegistrationStatus Status, DateTime RegisteredAt);

public class CreateRegistrationRequest
{
    [Range(1, int.MaxValue)]
    public int MemberId { get; set; }
}

public class UpdateRegistrationStatusRequest
{
    // Dùng nullable kết hợp [Required] để bắt buộc client phải truyền status hợp lệ
    [Required]
    public RegistrationStatus? Status { get; set; }
}
