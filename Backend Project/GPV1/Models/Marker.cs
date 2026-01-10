using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GPV1.Models
{
    public class Marker
    {
        [Key]
        public int MarkerId { get; set; }

        [Range(-90, 90)]
        public double Latitude { get; set; }

        [Range(-180, 180)]
        public double Longitude { get; set; }

        [ForeignKey("Item")]
        public int ItemId { get; set; }

        public Item? Item { get; set; }

        public int? UserId { get; set; }  // ← خليها nullable
        public User? User { get; set; }

    }
}
