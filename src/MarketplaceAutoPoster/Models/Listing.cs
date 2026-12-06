namespace MarketplaceAutoPoster.Models;
public sealed class Listing
{
 public int Id { get; set; }
 public string Title { get; set; } = "";
 public decimal Price { get; set; }
 public string Description { get; set; } = "";
 public string Location { get; set; } = "";
 public string Category { get; set; } = "Property Rentals";
 public string ImagePaths { get; set; } = "";
 public string Status { get; set; } = "Draft";
 public DateTime UpdatedAt { get; set; } = DateTime.Now;
 public string[] Images => ImagePaths.Split('|', StringSplitOptions.RemoveEmptyEntries);
}