namespace VeterinerKlinik.Web.Models.Dtos;

public class McpTokenDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }
}

public class CreatedMcpTokenDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PlainTextToken { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
