using CertTool.Backend.LetsEncrypt.Entities;

namespace CertTool.Models.Dto;

public class ChallengeStore
{
    public List<Challenge> Challenges { get; set; } = new();
    public Account? Account { get; set; }
    public Order? Order { get; set; }
}