namespace GPV1.Models
{
    namespace GPV1.Models
    {
        public class ItemBoundingBox
        {
            public int Id { get; set; }
            public int ItemId { get; set; }      // Foreign Key to Item
            public int UserId { get; set; }     // who posted that model 
            public float BoxX1 { get; set; }
            public float BoxY1 { get; set; }
            public float BoxX2 { get; set; }
            public float BoxY2 { get; set; }

            // ✅ Navigation property to join Item table
            public Item? Item { get; set; }
        }
    

   }
}
