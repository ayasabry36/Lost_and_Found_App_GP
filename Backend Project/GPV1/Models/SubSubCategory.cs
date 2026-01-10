namespace GPV1.Models
{
    public class SubSubCategory
    {
        public int SubSubCategoryId { get; set; }
        public string SubSubCatName { get; set; } = string.Empty;

        // علاقة مع SubCategory
        public int SubCategoryId { get; set; }
        public SubCategory SubCategory { get; set; }
    }

}
