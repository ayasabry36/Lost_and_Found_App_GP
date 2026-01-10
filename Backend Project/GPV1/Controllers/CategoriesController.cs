using Microsoft.AspNetCore.Mvc;
using GPV1.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GPV1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly LostAndFoundContext _context;

        public CategoriesController(LostAndFoundContext context)
        {
            _context = context;
        }

        // استرجاع جميع الفئات مع الفئات الفرعية
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetCategories()
        {
            var categories = await _context.Categories
                .Include(c => c.SubCategories)
                    .ThenInclude(sc => sc.SubSubCategories)  // تحميل الفئات الفرعية الفرعية
                .AsNoTracking()
                .Select(c => new
                {
                    c.CategoryId,
                    c.CatName,
                    SubCategories = c.SubCategories.Select(sc => new
                    {
                        sc.SubCategoryId,
                        sc.SubCatName,
                        SubSubCategories = sc.SubSubCategories.Select(ssc => new
                        {
                            ssc.SubSubCategoryId,
                            ssc.SubSubCatName
                        })
                    })
                })
                .ToListAsync();

            if (!categories.Any())
            {
                return NotFound("No categories found.");
            }

            return Ok(categories);
        }


        // استرجاع الفئات الفرعية لفئة معينة
        [HttpGet("subcategories/{categoryId}")]
        public async Task<ActionResult<IEnumerable<object>>> GetSubCategoriesByCategory(int categoryId)
        {
            var subCategories = await _context.SubCategories
                                               .Where(sc => sc.CategoryId == categoryId)
                                               .AsNoTracking()
                                               .Select(sc => new
                                               {
                                                   sc.SubCategoryId,
                                                   sc.SubCatName
                                                   //sc.CategoryId
                                               })
                                               .ToListAsync();

            if (!subCategories.Any())
            {
                return NotFound($"No subcategories found for category {categoryId}.");
            }

            return Ok(subCategories);
        }
        // استرجاع الفئات الفرعية الفرعية لفئة فرعية معينة
        [HttpGet("subsubcategories/{subCategoryId}")]
        public async Task<ActionResult<IEnumerable<object>>> GetSubSubCategoriesBySubCategory(int subCategoryId)
        {
            var subSubCategories = await _context.SubSubCategories
                .Where(ssc => ssc.SubCategoryId == subCategoryId)
                .AsNoTracking()
                .Select(ssc => new
                {
                    ssc.SubSubCategoryId,
                    ssc.SubSubCatName
                })
                .ToListAsync();

            if (!subSubCategories.Any())
            {
                return NotFound($"No sub-subcategories found for subcategory {subCategoryId}.");
            }

            return Ok(subSubCategories);
        }

    }
}
