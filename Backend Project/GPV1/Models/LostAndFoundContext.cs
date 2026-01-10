using GPV1.Models.GPV1.Models;
using Microsoft.EntityFrameworkCore;

namespace GPV1.Models
{
    public class LostAndFoundContext : DbContext
    {
        public LostAndFoundContext() : base() { }

        #region dbsets
        public DbSet<User> Users { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<SubCategory> SubCategories { get; set; }
        public DbSet<SubSubCategory> SubSubCategories { get; set; }

        public DbSet<Match> Matches { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Admin> Admins { get; set; }

        public DbSet<ChatMessage> ChatMessages { get; set; }

        public DbSet<Marker> Markers { get; set; }

        public DbSet<desc_img_match> descimgmatchs { get; set; }

        public DbSet<blipmatch> blipmatches { get; set; }
        public DbSet<ItemBoundingBox> ItemBoundingBoxes { get; set; }
        public DbSet<MatchResult> ItemMatches { get; set; }

        public DbSet<BlipProcessedItem> BlipProcessedItems { get; set; }

        public DbSet<FinalMatch> FinalMatchs { get; set; }
        public DbSet<DescriptionMatch> DescriptionMatches { get; set; }



        #endregion

        public LostAndFoundContext(DbContextOptions<LostAndFoundContext> options) : base(options) { }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            base.OnConfiguring(optionsBuilder);


        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<FinalMatch>()
       .HasOne(f => f.LostItem)
       .WithMany()
       .HasForeignKey(f => f.LostItemId)
       .OnDelete(DeleteBehavior.Restrict);  // 👈 يمنع cascade delete
            modelBuilder.Entity<FinalMatch>()
    .HasOne(f => f.LostUser)
    .WithMany()
    .HasForeignKey(f => f.LostUserId)
    .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinalMatch>()
                .HasOne(f => f.FoundUser)
                .WithMany()
                .HasForeignKey(f => f.FoundUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FinalMatch>()
                .HasOne(f => f.FoundItem)
                .WithMany()
                .HasForeignKey(f => f.FoundItemId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<desc_img_match>()
    .Property(d => d.SimilarityScore)
    .HasPrecision(5, 4);

            modelBuilder.Entity<blipmatch>()
     .Property(d => d.SimilarityScore)
     .HasPrecision(5, 4);

            // Marker-Item relationship
            modelBuilder.Entity<Marker>()
                .HasOne(m => m.Item)
                .WithMany(i => i.Markers)
                .HasForeignKey(m => m.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // ✅ Marker ←→ User
            modelBuilder.Entity<Marker>()
                .HasOne(m => m.User)
                .WithMany(u => u.Markers)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Match Relationships
            modelBuilder.Entity<Match>()
               .HasOne(m => m.LostItem)
               .WithMany()
               .HasForeignKey(m => m.LostItemId)
               .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Match>()
                .HasOne(m => m.FoundItem)
                .WithMany()
                .HasForeignKey(m => m.FoundItemId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Match>()
                .HasOne(m => m.LostUser)
                .WithMany()
                .HasForeignKey(m => m.LostUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Match>()
                .HasOne(m => m.FoundUser)
                .WithMany()
                .HasForeignKey(m => m.FoundUserId)
                .OnDelete(DeleteBehavior.Restrict);


            // Message Relationships
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Match)
                .WithMany(match => match.Messages)
                .HasForeignKey(m => m.MatchId);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany(user => user.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany(user => user.ReceivedMessages)
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            // Notification Relationships
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId);

            // SubCategory Relationships
            modelBuilder.Entity<SubCategory>()
                .HasOne(s => s.Category)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(s => s.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            // SubsubCategory Relationships
            modelBuilder.Entity<SubSubCategory>()
                .HasOne(ssc => ssc.SubCategory)
                .WithMany(sc => sc.SubSubCategories)
                .HasForeignKey(ssc => ssc.SubCategoryId)
                .OnDelete(DeleteBehavior.Cascade); // حذف الفئات الفرعية عند حذف الفئة الأصلية

            // Item-user Relationship
            modelBuilder.Entity<Item>()
                .HasOne(i => i.User)
                .WithMany(u => u.Items) // تأكد أن العلاقة بين الكيانات صحيحة
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Item-SubCategory Relationship
            modelBuilder.Entity<Item>()
                .HasOne(i => i.SubCategory)
                .WithMany(s => s.Items)
                .HasForeignKey(i => i.SubCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Item-subSubCategory Relationship
            modelBuilder.Entity<Item>()
                .HasOne(i => i.SubSubCategory)
                .WithMany()
                .HasForeignKey(i => i.SubSubCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Item>()
                .Property(i => i.CustomDescription)
                .HasColumnType("nvarchar(max)");


            // **Seed Data for Categories**
            modelBuilder.Entity<Category>().HasData(
                new Category { CategoryId = 1, CatName = "Documents & Official Papers" },
                new Category { CategoryId = 2, CatName = "Electronics & Smart Devices" },
                new Category { CategoryId = 3, CatName = "Jewelry & Accessories" },
                 new Category { CategoryId = 4, CatName = "Personal Items" }
            );

            // **Seed Data for SubCategories**
            modelBuilder.Entity<SubCategory>().HasData(
                new SubCategory { SubCategoryId = 1, CategoryId = 1, SubCatName = "Identification Cards" },
                new SubCategory { SubCategoryId = 2, CategoryId = 1, SubCatName = "Bank Cards" },
                new SubCategory { SubCategoryId = 3, CategoryId = 1, SubCatName = "Official Certificates" },
                new SubCategory { SubCategoryId = 4, CategoryId = 2, SubCatName = "Mobile Phones" },
                new SubCategory { SubCategoryId = 5, CategoryId = 2, SubCatName = "Laptops" },
                new SubCategory { SubCategoryId = 6, CategoryId = 2, SubCatName = "Tablet" },
                new SubCategory { SubCategoryId = 7, CategoryId = 2, SubCatName = "Camera" },
                new SubCategory { SubCategoryId = 8, CategoryId = 3, SubCatName = "Rings" },
                new SubCategory { SubCategoryId = 9, CategoryId = 3, SubCatName = "Necklaces" },
                new SubCategory { SubCategoryId = 10, CategoryId = 3, SubCatName = "Bracelets" },
                new SubCategory { SubCategoryId = 11, CategoryId = 3, SubCatName = "Luxury Watches" },
                new SubCategory { SubCategoryId = 12, CategoryId = 3, SubCatName = "Sunglasses & Prescription Glasses" },
                new SubCategory { SubCategoryId = 13, CategoryId = 4, SubCatName = "Wallets" },
              new SubCategory { SubCategoryId = 14, CategoryId = 4, SubCatName = "Keys" },
            new SubCategory { SubCategoryId = 15, CategoryId = 4, SubCatName = "Bags" }
            );

            modelBuilder.Entity<SubSubCategory>().HasData(
      // Identification Cards
      new SubSubCategory { SubSubCategoryId = 1, SubCategoryId = 1, SubSubCatName = "National ID" },
      new SubSubCategory { SubSubCategoryId = 2, SubCategoryId = 1, SubSubCatName = "Driver's License" },
      new SubSubCategory { SubSubCategoryId = 3, SubCategoryId = 1, SubSubCatName = "Passport" },
      new SubSubCategory { SubSubCategoryId = 4, SubCategoryId = 1, SubSubCatName = "Other" },

      // Bank Cards
      new SubSubCategory { SubSubCategoryId = 5, SubCategoryId = 2, SubSubCatName = "Credit Card" },
      new SubSubCategory { SubSubCategoryId = 6, SubCategoryId = 2, SubSubCatName = "Debit Card" },
      new SubSubCategory { SubSubCategoryId = 7, SubCategoryId = 2, SubSubCatName = "Prepaid Card" },
      new SubSubCategory { SubSubCategoryId = 8, SubCategoryId = 2, SubSubCatName = "Other" },

      // Official Certificates
      new SubSubCategory { SubSubCategoryId = 9, SubCategoryId = 3, SubSubCatName = "Birth Certificate" },
      new SubSubCategory { SubSubCategoryId = 10, SubCategoryId = 3, SubSubCatName = "Graduation Certificate" },
      new SubSubCategory { SubSubCategoryId = 11, SubCategoryId = 3, SubSubCatName = "Other" },

      // Mobile Phones
      new SubSubCategory { SubSubCategoryId = 12, SubCategoryId = 4, SubSubCatName = "Samsung" },
      new SubSubCategory { SubSubCategoryId = 13, SubCategoryId = 4, SubSubCatName = "iPhone" },
      new SubSubCategory { SubSubCategoryId = 14, SubCategoryId = 4, SubSubCatName = "Huawei" },
      new SubSubCategory { SubSubCategoryId = 15, SubCategoryId = 4, SubSubCatName = "Xiaomi Redmi" },
      new SubSubCategory { SubSubCategoryId = 16, SubCategoryId = 4, SubSubCatName = "Oppo" },
      new SubSubCategory { SubSubCategoryId = 17, SubCategoryId = 4, SubSubCatName = "Vivo" },
      new SubSubCategory { SubSubCategoryId = 18, SubCategoryId = 4, SubSubCatName = "Infinix" },
      new SubSubCategory { SubSubCategoryId = 19, SubCategoryId = 4, SubSubCatName = "Tecno" },
      new SubSubCategory { SubSubCategoryId = 20, SubCategoryId = 4, SubSubCatName = "Nokia" },
      new SubSubCategory { SubSubCategoryId = 21, SubCategoryId = 4, SubSubCatName = "Lenovo" },
      new SubSubCategory { SubSubCategoryId = 22, SubCategoryId = 4, SubSubCatName = "LG" },
      new SubSubCategory { SubSubCategoryId = 23, SubCategoryId = 4, SubSubCatName = "Motorola" },
      new SubSubCategory { SubSubCategoryId = 24, SubCategoryId = 4, SubSubCatName = "Asus" },
      new SubSubCategory { SubSubCategoryId = 25, SubCategoryId = 4, SubSubCatName = "Other" },

      // Laptops
      new SubSubCategory { SubSubCategoryId = 26, SubCategoryId = 5, SubSubCatName = "Dell" },
      new SubSubCategory { SubSubCategoryId = 27, SubCategoryId = 5, SubSubCatName = "HP" },
      new SubSubCategory { SubSubCategoryId = 28, SubCategoryId = 5, SubSubCatName = "Lenovo" },
      new SubSubCategory { SubSubCategoryId = 29, SubCategoryId = 5, SubSubCatName = "Asus" },
      new SubSubCategory { SubSubCategoryId = 30, SubCategoryId = 5, SubSubCatName = "Acer" },
      new SubSubCategory { SubSubCategoryId = 31, SubCategoryId = 5, SubSubCatName = "Apple MacBook" },
      new SubSubCategory { SubSubCategoryId = 32, SubCategoryId = 5, SubSubCatName = "MSI" },
      new SubSubCategory { SubSubCategoryId = 33, SubCategoryId = 5, SubSubCatName = "Samsung" },
      new SubSubCategory { SubSubCategoryId = 34, SubCategoryId = 5, SubSubCatName = "Huawei" },
      new SubSubCategory { SubSubCategoryId = 35, SubCategoryId = 5, SubSubCatName = "Razer" },
      new SubSubCategory { SubSubCategoryId = 36, SubCategoryId = 5, SubSubCatName = "Other" },

      // Tablets
      new SubSubCategory { SubSubCategoryId = 37, SubCategoryId = 6, SubSubCatName = "iPad" },
      new SubSubCategory { SubSubCategoryId = 38, SubCategoryId = 6, SubSubCatName = "Samsung Galaxy Tab" },
      new SubSubCategory { SubSubCategoryId = 39, SubCategoryId = 6, SubSubCatName = "Huawei MatePad" },
      new SubSubCategory { SubSubCategoryId = 40, SubCategoryId = 6, SubSubCatName = "Lenovo Tab" },
      new SubSubCategory { SubSubCategoryId = 41, SubCategoryId = 6, SubSubCatName = "Amazon Fire Tablet" },
      new SubSubCategory { SubSubCategoryId = 42, SubCategoryId = 6, SubSubCatName = "Alcatel" },
      new SubSubCategory { SubSubCategoryId = 43, SubCategoryId = 6, SubSubCatName = "Realme Pad" },
      new SubSubCategory { SubSubCategoryId = 44, SubCategoryId = 6, SubSubCatName = "Xiaomi Pad" },
      new SubSubCategory { SubSubCategoryId = 45, SubCategoryId = 6, SubSubCatName = "Microsoft Surface Pro" },
      new SubSubCategory { SubSubCategoryId = 46, SubCategoryId = 6, SubSubCatName = "Other" },

      // Cameras
      new SubSubCategory { SubSubCategoryId = 47, SubCategoryId = 7, SubSubCatName = "DSLR Camera" },
      new SubSubCategory { SubSubCategoryId = 48, SubCategoryId = 7, SubSubCatName = "Mirrorless Camera" },
      new SubSubCategory { SubSubCategoryId = 49, SubCategoryId = 7, SubSubCatName = "Canon" },
      new SubSubCategory { SubSubCategoryId = 50, SubCategoryId = 7, SubSubCatName = "Nikon" },
      new SubSubCategory { SubSubCategoryId = 51, SubCategoryId = 7, SubSubCatName = "Sony" },
      new SubSubCategory { SubSubCategoryId = 52, SubCategoryId = 7, SubSubCatName = "Fujifilm" },
      new SubSubCategory { SubSubCategoryId = 53, SubCategoryId = 7, SubSubCatName = "Panasonic" },
      new SubSubCategory { SubSubCategoryId = 54, SubCategoryId = 7, SubSubCatName = "Olympus" },
      new SubSubCategory { SubSubCategoryId = 55, SubCategoryId = 7, SubSubCatName = "GoPro" },
      new SubSubCategory { SubSubCategoryId = 56, SubCategoryId = 7, SubSubCatName = "Leica" },
      new SubSubCategory { SubSubCategoryId = 57, SubCategoryId = 7, SubSubCatName = "Kodak" },
      new SubSubCategory { SubSubCategoryId = 58, SubCategoryId = 7, SubSubCatName = "Other" },

      // Rings
      new SubSubCategory { SubSubCategoryId = 59, SubCategoryId = 8, SubSubCatName = "Gold Rings" },
      new SubSubCategory { SubSubCategoryId = 60, SubCategoryId = 8, SubSubCatName = "Silver Rings" },
      new SubSubCategory { SubSubCategoryId = 61, SubCategoryId = 8, SubSubCatName = "Diamond Rings" },
      new SubSubCategory { SubSubCategoryId = 62, SubCategoryId = 8, SubSubCatName = "Engagement Rings" },
      new SubSubCategory { SubSubCategoryId = 63, SubCategoryId = 8, SubSubCatName = "Wedding Bands" },
      new SubSubCategory { SubSubCategoryId = 64, SubCategoryId = 8, SubSubCatName = "Vintage Rings" },
      new SubSubCategory { SubSubCategoryId = 65, SubCategoryId = 8, SubSubCatName = "Custom Rings" },
      new SubSubCategory { SubSubCategoryId = 66, SubCategoryId = 8, SubSubCatName = "Other" },

      // Necklaces
      new SubSubCategory { SubSubCategoryId = 67, SubCategoryId = 9, SubSubCatName = "Gold Necklaces" },
      new SubSubCategory { SubSubCategoryId = 68, SubCategoryId = 9, SubSubCatName = "Silver Necklaces" },
      new SubSubCategory { SubSubCategoryId = 69, SubCategoryId = 9, SubSubCatName = "Diamond Necklaces" },
      new SubSubCategory { SubSubCategoryId = 70, SubCategoryId = 9, SubSubCatName = "Pendant Necklaces" },
      new SubSubCategory { SubSubCategoryId = 71, SubCategoryId = 9, SubSubCatName = "Choker Necklaces" },
      new SubSubCategory { SubSubCategoryId = 72, SubCategoryId = 9, SubSubCatName = "Chain Necklaces" },
      new SubSubCategory { SubSubCategoryId = 73, SubCategoryId = 9, SubSubCatName = "Other" },

      // Bracelets
      new SubSubCategory { SubSubCategoryId = 74, SubCategoryId = 10, SubSubCatName = "Silver Bracelets" },
      new SubSubCategory { SubSubCategoryId = 75, SubCategoryId = 10, SubSubCatName = "Diamond Bracelets" },
      new SubSubCategory { SubSubCategoryId = 76, SubCategoryId = 10, SubSubCatName = "Charm Bracelets" },
      new SubSubCategory { SubSubCategoryId = 77, SubCategoryId = 10, SubSubCatName = "Bangle Bracelets" },
      new SubSubCategory { SubSubCategoryId = 78, SubCategoryId = 10, SubSubCatName = "Cuff Bracelets" },
      new SubSubCategory { SubSubCategoryId = 79, SubCategoryId = 10, SubSubCatName = "Other" },

      // Luxury Watches
      new SubSubCategory { SubSubCategoryId = 80, SubCategoryId = 11, SubSubCatName = "Rolex" },
      new SubSubCategory { SubSubCategoryId = 81, SubCategoryId = 11, SubSubCatName = "Omega" },
      new SubSubCategory { SubSubCategoryId = 82, SubCategoryId = 11, SubSubCatName = "Tag Heuer" },
      new SubSubCategory { SubSubCategoryId = 83, SubCategoryId = 11, SubSubCatName = "Cartier" },
      new SubSubCategory { SubSubCategoryId = 84, SubCategoryId = 11, SubSubCatName = "Patek Philippe" },
      new SubSubCategory { SubSubCategoryId = 85, SubCategoryId = 11, SubSubCatName = "Audemars Piguet" },
      new SubSubCategory { SubSubCategoryId = 86, SubCategoryId = 11, SubSubCatName = "Tissot" },
      new SubSubCategory { SubSubCategoryId = 87, SubCategoryId = 11, SubSubCatName = "Longines" },
      new SubSubCategory { SubSubCategoryId = 88, SubCategoryId = 11, SubSubCatName = "Richard Mille" },
      new SubSubCategory { SubSubCategoryId = 89, SubCategoryId = 11, SubSubCatName = "Breitling" },
      new SubSubCategory { SubSubCategoryId = 90, SubCategoryId = 11, SubSubCatName = "Other" },

      // Sunglasses & Prescription Glasses
      new SubSubCategory { SubSubCategoryId = 91, SubCategoryId = 12, SubSubCatName = "Ray-Ban" },
      new SubSubCategory { SubSubCategoryId = 92, SubCategoryId = 12, SubSubCatName = "Oakley" },
      new SubSubCategory { SubSubCategoryId = 93, SubCategoryId = 12, SubSubCatName = "Gucci" },
      new SubSubCategory { SubSubCategoryId = 94, SubCategoryId = 12, SubSubCatName = "Prada" },
      new SubSubCategory { SubSubCategoryId = 95, SubCategoryId = 12, SubSubCatName = "Versace" },
      new SubSubCategory { SubSubCategoryId = 96, SubCategoryId = 12, SubSubCatName = "Other" },


    // Wallets
    new SubSubCategory { SubSubCategoryId = 97, SubCategoryId = 13, SubSubCatName = "Leather Wallet" },
    new SubSubCategory { SubSubCategoryId = 98, SubCategoryId = 13, SubSubCatName = "Purse" },
    new SubSubCategory { SubSubCategoryId = 99, SubCategoryId = 13, SubSubCatName = "Card Holder" },
    new SubSubCategory { SubSubCategoryId = 100, SubCategoryId = 13, SubSubCatName = "Other" },

    // Keys
    new SubSubCategory { SubSubCategoryId = 101, SubCategoryId = 14, SubSubCatName = "House Key" },
    new SubSubCategory { SubSubCategoryId = 102, SubCategoryId = 14, SubSubCatName = "Car Key" },
    new SubSubCategory { SubSubCategoryId = 103, SubCategoryId = 14, SubSubCatName = "Office Key" },
    new SubSubCategory { SubSubCategoryId = 104, SubCategoryId = 14, SubSubCatName = "Other" },

    // Bags
    new SubSubCategory { SubSubCategoryId = 105, SubCategoryId = 15, SubSubCatName = "Handbag" },
    new SubSubCategory { SubSubCategoryId = 106, SubCategoryId = 15, SubSubCatName = "Backpack" },
    new SubSubCategory { SubSubCategoryId = 107, SubCategoryId = 15, SubSubCatName = "Laptop Bag" },
    new SubSubCategory { SubSubCategoryId = 108, SubCategoryId = 15, SubSubCatName = "Other" }
  );


            modelBuilder.Entity<Item>()
            .Property(e => e.Color)
            .HasConversion<string>();

        }
    }
}
