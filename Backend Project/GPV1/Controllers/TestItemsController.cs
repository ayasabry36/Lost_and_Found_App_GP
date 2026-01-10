using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GPV1.Models;
using System.Linq;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
public class TestItemsController : ControllerBase
{
    private readonly LostAndFoundContext _context;

    public TestItemsController(LostAndFoundContext context)
    {
        _context = context;
    }

    // This endpoint will fetch the Lost and Found items before sending them to Flask
    [HttpGet("get-items")]
    public async Task<IActionResult> GetItemsForComparison()
    {
        // Fetch the lost items
        var lostItems = await _context.Items
            .Where(i => i.Status == "Lost")
            .Select(i => new
            {
                ItemId = i.ItemId,
                Description = i.CustomDescription ?? "No Description",
                Color = i.Color.ToString(),  // Color as string
                Subcategory = i.SubCategoryId,
                Category = i.CategoryId,
                Subsubcategory = i.SubSubCategoryId,
               
                UserId = i.UserId
            })
            .ToListAsync();

        // Fetch the found items
        var foundItems = await _context.Items
            .Where(i => i.Status == "Found")
            .Select(i => new
            {
                ItemId = i.ItemId,
                Description = i.CustomDescription ?? "No Description",
                Color = i.Color.ToString(),  // Color as string
                Subcategory = i.SubCategoryId,
                Category = i.CategoryId,
                Subsubcategory = i.SubSubCategoryId,
               
                UserId = i.UserId
            })
            .ToListAsync();

        // Return the items data
        var result = new
        {
            LostItems = lostItems,
            FoundItems = foundItems
        };

        return Ok(result);
    }
}
