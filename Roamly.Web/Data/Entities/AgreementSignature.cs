using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Roamly.Web.Data.Entities;

[PrimaryKey(nameof(AgreementKind), nameof(AgreementId), nameof(SignerId))]
[Table("AgreementSignatures", Schema = "roamly")]
public sealed class AgreementSignature
{
    [MaxLength(24)] public string AgreementKind { get; set; } = null!;
    public Guid AgreementId { get; set; }
    public Guid SignerId { get; set; }
    [MaxLength(160)] public string SignerName { get; set; } = null!;
    public string Terms { get; set; } = null!;
    public string InkJson { get; set; } = null!;
    public DateTime SignedUtc { get; set; }
}
