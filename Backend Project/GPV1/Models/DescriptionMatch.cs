using System.ComponentModel.DataAnnotations;

public class DescriptionMatch
{
    [Key]
    public int Id { get; set; }
    public int LostItemId { get; set; }
    public int FoundItemId { get; set; }
    public int LostUserId { get; set; }
    public int FoundUserId { get; set; }
    public float DescriptionSimilarity { get; set; }
}