using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GPV1.Migrations
{
    /// <inheritdoc />
    public partial class m1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Admins",
                columns: table => new
                {
                    AdminId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Password = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Admins", x => x.AdminId);
                });

            migrationBuilder.CreateTable(
                name: "blipmatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    lost_user = table.Column<int>(type: "int", nullable: false),
                    lost_item_id = table.Column<int>(type: "int", nullable: false),
                    found_user = table.Column<int>(type: "int", nullable: false),
                    found_item_id = table.Column<int>(type: "int", nullable: false),
                    SimilarityScore = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blipmatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BlipProcessedItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    FinalDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PhotoUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BlipProcessedItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CatName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.CategoryId);
                });

            migrationBuilder.CreateTable(
                name: "ChatMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SenderId = table.Column<int>(type: "int", nullable: false),
                    ReceiverId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AttachmentUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDelivered = table.Column<bool>(type: "bit", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DescriptionMatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LostItemId = table.Column<int>(type: "int", nullable: false),
                    FoundItemId = table.Column<int>(type: "int", nullable: false),
                    LostUserId = table.Column<int>(type: "int", nullable: false),
                    FoundUserId = table.Column<int>(type: "int", nullable: false),
                    DescriptionSimilarity = table.Column<float>(type: "real", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DescriptionMatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ItemMatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LostItemId = table.Column<int>(type: "int", nullable: false),
                    FoundItemId = table.Column<int>(type: "int", nullable: false),
                    LostUserId = table.Column<int>(type: "int", nullable: false),
                    FoundUserId = table.Column<int>(type: "int", nullable: false),
                    Similarity = table.Column<float>(type: "real", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemMatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProfilePictureUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResetCodeExpiry = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResetCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "SubCategories",
                columns: table => new
                {
                    SubCategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubCatName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubCategories", x => x.SubCategoryId);
                    table.ForeignKey(
                        name: "FK_SubCategories_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubSubCategories",
                columns: table => new
                {
                    SubSubCategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubSubCatName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SubCategoryId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubSubCategories", x => x.SubSubCategoryId);
                    table.ForeignKey(
                        name: "FK_SubSubCategories_SubCategories_SubCategoryId",
                        column: x => x.SubCategoryId,
                        principalTable: "SubCategories",
                        principalColumn: "SubCategoryId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    ItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PhotoURL = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UploadDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LostStartDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LostEndDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FoundDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Color = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SubCategoryId = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    SubSubCategoryId = table.Column<int>(type: "int", nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: true),
                    CustomDescription = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CategoryName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubCategoryName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubSubCategoryName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CustomColor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CustomSubSubCategory = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FinalDescription = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.ItemId);
                    table.ForeignKey(
                        name: "FK_Items_SubCategories_SubCategoryId",
                        column: x => x.SubCategoryId,
                        principalTable: "SubCategories",
                        principalColumn: "SubCategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Items_SubSubCategories_SubSubCategoryId",
                        column: x => x.SubSubCategoryId,
                        principalTable: "SubSubCategories",
                        principalColumn: "SubSubCategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Items_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "descimgmatchs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    GeneratedCaption = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SimilarityScore = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    MatchStatus = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_descimgmatchs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_descimgmatchs_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FinalMatchs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LostItemId = table.Column<int>(type: "int", nullable: false),
                    FoundItemId = table.Column<int>(type: "int", nullable: false),
                    Matching = table.Column<float>(type: "real", nullable: false),
                    LostUserId = table.Column<int>(type: "int", nullable: false),
                    FoundUserId = table.Column<int>(type: "int", nullable: false),
                    EquationType = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinalMatchs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FinalMatchs_Items_FoundItemId",
                        column: x => x.FoundItemId,
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinalMatchs_Items_LostItemId",
                        column: x => x.LostItemId,
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinalMatchs_Users_FoundUserId",
                        column: x => x.FoundUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinalMatchs_Users_LostUserId",
                        column: x => x.LostUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemBoundingBoxes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    BoxX1 = table.Column<float>(type: "real", nullable: false),
                    BoxY1 = table.Column<float>(type: "real", nullable: false),
                    BoxX2 = table.Column<float>(type: "real", nullable: false),
                    BoxY2 = table.Column<float>(type: "real", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemBoundingBoxes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemBoundingBoxes_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Markers",
                columns: table => new
                {
                    MarkerId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Latitude = table.Column<double>(type: "float", nullable: false),
                    Longitude = table.Column<double>(type: "float", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Markers", x => x.MarkerId);
                    table.ForeignKey(
                        name: "FK_Markers_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Markers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Matches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LostItemId = table.Column<int>(type: "int", nullable: false),
                    FoundItemId = table.Column<int>(type: "int", nullable: false),
                    TimeSimilarity = table.Column<float>(type: "real", nullable: false),
                    LocationSimilarity = table.Column<float>(type: "real", nullable: false),
                    LostUserId = table.Column<int>(type: "int", nullable: false),
                    FoundUserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Matches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Matches_Items_FoundItemId",
                        column: x => x.FoundItemId,
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Matches_Items_LostItemId",
                        column: x => x.LostItemId,
                        principalTable: "Items",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Matches_Users_FoundUserId",
                        column: x => x.FoundUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Matches_Users_LostUserId",
                        column: x => x.LostUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Messages",
                columns: table => new
                {
                    MessageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<int>(type: "int", nullable: false),
                    SenderId = table.Column<int>(type: "int", nullable: false),
                    ReceiverId = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinalMatchId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Messages", x => x.MessageId);
                    table.ForeignKey(
                        name: "FK_Messages_FinalMatchs_FinalMatchId",
                        column: x => x.FinalMatchId,
                        principalTable: "FinalMatchs",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Messages_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Messages_Users_ReceiverId",
                        column: x => x.ReceiverId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Messages_Users_SenderId",
                        column: x => x.SenderId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsShown = table.Column<bool>(type: "bit", nullable: false),
                    RelatedUserId = table.Column<int>(type: "int", nullable: true),
                    MatchId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Notifications_Users_RelatedUserId",
                        column: x => x.RelatedUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "CategoryId", "CatName" },
                values: new object[,]
                {
                    { 1, "Documents & Official Papers" },
                    { 2, "Electronics & Smart Devices" },
                    { 3, "Jewelry & Accessories" },
                    { 4, "Personal Items" }
                });

            migrationBuilder.InsertData(
                table: "SubCategories",
                columns: new[] { "SubCategoryId", "CategoryId", "SubCatName" },
                values: new object[,]
                {
                    { 1, 1, "Identification Cards" },
                    { 2, 1, "Bank Cards" },
                    { 3, 1, "Official Certificates" },
                    { 4, 2, "Mobile Phones" },
                    { 5, 2, "Laptops" },
                    { 6, 2, "Tablet" },
                    { 7, 2, "Camera" },
                    { 8, 3, "Rings" },
                    { 9, 3, "Necklaces" },
                    { 10, 3, "Bracelets" },
                    { 11, 3, "Luxury Watches" },
                    { 12, 3, "Sunglasses & Prescription Glasses" },
                    { 13, 4, "Wallets" },
                    { 14, 4, "Keys" },
                    { 15, 4, "Bags" }
                });

            migrationBuilder.InsertData(
                table: "SubSubCategories",
                columns: new[] { "SubSubCategoryId", "SubCategoryId", "SubSubCatName" },
                values: new object[,]
                {
                    { 1, 1, "National ID" },
                    { 2, 1, "Driver's License" },
                    { 3, 1, "Passport" },
                    { 4, 1, "Other" },
                    { 5, 2, "Credit Card" },
                    { 6, 2, "Debit Card" },
                    { 7, 2, "Prepaid Card" },
                    { 8, 2, "Other" },
                    { 9, 3, "Birth Certificate" },
                    { 10, 3, "Graduation Certificate" },
                    { 11, 3, "Other" },
                    { 12, 4, "Samsung" },
                    { 13, 4, "iPhone" },
                    { 14, 4, "Huawei" },
                    { 15, 4, "Xiaomi Redmi" },
                    { 16, 4, "Oppo" },
                    { 17, 4, "Vivo" },
                    { 18, 4, "Infinix" },
                    { 19, 4, "Tecno" },
                    { 20, 4, "Nokia" },
                    { 21, 4, "Lenovo" },
                    { 22, 4, "LG" },
                    { 23, 4, "Motorola" },
                    { 24, 4, "Asus" },
                    { 25, 4, "Other" },
                    { 26, 5, "Dell" },
                    { 27, 5, "HP" },
                    { 28, 5, "Lenovo" },
                    { 29, 5, "Asus" },
                    { 30, 5, "Acer" },
                    { 31, 5, "Apple MacBook" },
                    { 32, 5, "MSI" },
                    { 33, 5, "Samsung" },
                    { 34, 5, "Huawei" },
                    { 35, 5, "Razer" },
                    { 36, 5, "Other" },
                    { 37, 6, "iPad" },
                    { 38, 6, "Samsung Galaxy Tab" },
                    { 39, 6, "Huawei MatePad" },
                    { 40, 6, "Lenovo Tab" },
                    { 41, 6, "Amazon Fire Tablet" },
                    { 42, 6, "Alcatel" },
                    { 43, 6, "Realme Pad" },
                    { 44, 6, "Xiaomi Pad" },
                    { 45, 6, "Microsoft Surface Pro" },
                    { 46, 6, "Other" },
                    { 47, 7, "DSLR Camera" },
                    { 48, 7, "Mirrorless Camera" },
                    { 49, 7, "Canon" },
                    { 50, 7, "Nikon" },
                    { 51, 7, "Sony" },
                    { 52, 7, "Fujifilm" },
                    { 53, 7, "Panasonic" },
                    { 54, 7, "Olympus" },
                    { 55, 7, "GoPro" },
                    { 56, 7, "Leica" },
                    { 57, 7, "Kodak" },
                    { 58, 7, "Other" },
                    { 59, 8, "Gold Rings" },
                    { 60, 8, "Silver Rings" },
                    { 61, 8, "Diamond Rings" },
                    { 62, 8, "Engagement Rings" },
                    { 63, 8, "Wedding Bands" },
                    { 64, 8, "Vintage Rings" },
                    { 65, 8, "Custom Rings" },
                    { 66, 8, "Other" },
                    { 67, 9, "Gold Necklaces" },
                    { 68, 9, "Silver Necklaces" },
                    { 69, 9, "Diamond Necklaces" },
                    { 70, 9, "Pendant Necklaces" },
                    { 71, 9, "Choker Necklaces" },
                    { 72, 9, "Chain Necklaces" },
                    { 73, 9, "Other" },
                    { 74, 10, "Silver Bracelets" },
                    { 75, 10, "Diamond Bracelets" },
                    { 76, 10, "Charm Bracelets" },
                    { 77, 10, "Bangle Bracelets" },
                    { 78, 10, "Cuff Bracelets" },
                    { 79, 10, "Other" },
                    { 80, 11, "Rolex" },
                    { 81, 11, "Omega" },
                    { 82, 11, "Tag Heuer" },
                    { 83, 11, "Cartier" },
                    { 84, 11, "Patek Philippe" },
                    { 85, 11, "Audemars Piguet" },
                    { 86, 11, "Tissot" },
                    { 87, 11, "Longines" },
                    { 88, 11, "Richard Mille" },
                    { 89, 11, "Breitling" },
                    { 90, 11, "Other" },
                    { 91, 12, "Ray-Ban" },
                    { 92, 12, "Oakley" },
                    { 93, 12, "Gucci" },
                    { 94, 12, "Prada" },
                    { 95, 12, "Versace" },
                    { 96, 12, "Other" },
                    { 97, 13, "Leather Wallet" },
                    { 98, 13, "Purse" },
                    { 99, 13, "Card Holder" },
                    { 100, 13, "Other" },
                    { 101, 14, "House Key" },
                    { 102, 14, "Car Key" },
                    { 103, 14, "Office Key" },
                    { 104, 14, "Other" },
                    { 105, 15, "Handbag" },
                    { 106, 15, "Backpack" },
                    { 107, 15, "Laptop Bag" },
                    { 108, 15, "Other" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_descimgmatchs_ItemId",
                table: "descimgmatchs",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FinalMatchs_FoundItemId",
                table: "FinalMatchs",
                column: "FoundItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FinalMatchs_FoundUserId",
                table: "FinalMatchs",
                column: "FoundUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FinalMatchs_LostItemId",
                table: "FinalMatchs",
                column: "LostItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FinalMatchs_LostUserId",
                table: "FinalMatchs",
                column: "LostUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemBoundingBoxes_ItemId",
                table: "ItemBoundingBoxes",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_SubCategoryId",
                table: "Items",
                column: "SubCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_SubSubCategoryId",
                table: "Items",
                column: "SubSubCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_UserId",
                table: "Items",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Markers_ItemId",
                table: "Markers",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Markers_UserId",
                table: "Markers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_FoundItemId",
                table: "Matches",
                column: "FoundItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_FoundUserId",
                table: "Matches",
                column: "FoundUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_LostItemId",
                table: "Matches",
                column: "LostItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_LostUserId",
                table: "Matches",
                column: "LostUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_FinalMatchId",
                table: "Messages",
                column: "FinalMatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_MatchId",
                table: "Messages",
                column: "MatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ReceiverId",
                table: "Messages",
                column: "ReceiverId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderId",
                table: "Messages",
                column: "SenderId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_MatchId",
                table: "Notifications",
                column: "MatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RelatedUserId",
                table: "Notifications",
                column: "RelatedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SubCategories_CategoryId",
                table: "SubCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SubSubCategories_SubCategoryId",
                table: "SubSubCategories",
                column: "SubCategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Admins");

            migrationBuilder.DropTable(
                name: "blipmatches");

            migrationBuilder.DropTable(
                name: "BlipProcessedItems");

            migrationBuilder.DropTable(
                name: "ChatMessages");

            migrationBuilder.DropTable(
                name: "descimgmatchs");

            migrationBuilder.DropTable(
                name: "DescriptionMatches");

            migrationBuilder.DropTable(
                name: "ItemBoundingBoxes");

            migrationBuilder.DropTable(
                name: "ItemMatches");

            migrationBuilder.DropTable(
                name: "Markers");

            migrationBuilder.DropTable(
                name: "Messages");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "FinalMatchs");

            migrationBuilder.DropTable(
                name: "Matches");

            migrationBuilder.DropTable(
                name: "Items");

            migrationBuilder.DropTable(
                name: "SubSubCategories");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "SubCategories");

            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
