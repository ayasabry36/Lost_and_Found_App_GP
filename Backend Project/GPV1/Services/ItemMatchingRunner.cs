//using GPV1.DTOs;
//using GPV1.Models;
//using Microsoft.EntityFrameworkCore;

//namespace GPV1.Services
//{
//    public class ItemMatchingRunner
//    {
//        private readonly LostAndFoundContext _context;
//        private readonly MatchingService _matchingService;

//        public ItemMatchingRunner(LostAndFoundContext context, MatchingService matchingService)
//        {
//            _context = context;
//            _matchingService = matchingService;
//        }

//        public async Task RunMatchingAsync()
//        {
//            var lostItems = await _context.ItemBoundingBoxes
//                .Include(x => x.Item)
//                .Where(x => x.Item.Status == "Lost")
//                .Select(x => new ItemBoxDto
//                {
//                    ItemId = x.ItemId,
//                    UserId = x.UserId,
//                    ImagePath = x.Item.PhotoURL,
//                    BoxX1 = x.BoxX1,
//                    BoxY1 = x.BoxY1,
//                    BoxX2 = x.BoxX2,
//                    BoxY2 = x.BoxY2
//                })
//                .ToListAsync();

//            var foundItems = await _context.ItemBoundingBoxes
//                .Include(x => x.Item)
//                .Where(x => x.Item.Status == "Found")
//                .Select(x => new ItemBoxDto
//                {
//                    ItemId = x.ItemId,
//                    UserId = x.UserId,
//                    ImagePath = x.Item.PhotoURL,
//                    BoxX1 = x.BoxX1,
//                    BoxY1 = x.BoxY1,
//                    BoxX2 = x.BoxX2,
//                    BoxY2 = x.BoxY2
//                })
//                .ToListAsync();

//            if (!lostItems.Any() || !foundItems.Any())
//                return;

//            var matches = await _matchingService.MatchItemsAsync(lostItems, foundItems);

//            foreach (var match in matches)
//            {
//                _context.ItemMatches.Add(new MatchResult
//                {
//                    LostItemId = match.LostItemId,
//                    FoundItemId = match.FoundItemId,
//                    LostUserId = match.LostUserId,
//                    FoundUserId = match.FoundUserId,
//                    Similarity = match.Similarity,
//                    CreatedAt = DateTime.Now
//                });
//            }

//            await _context.SaveChangesAsync();
//        }
//    }
//}

using GPV1.DTOs;
using GPV1.Models;
using Microsoft.EntityFrameworkCore;
using GPV1.Helpers; // 🔐 For decryption

namespace GPV1.Services
{
    public class ItemMatchingRunner
    {
        private readonly LostAndFoundContext _context;
        private readonly MatchingService _matchingService;

        public ItemMatchingRunner(LostAndFoundContext context, MatchingService matchingService)
        {
            _context = context;
            _matchingService = matchingService;
        }

        public async Task RunMatchingAsync()
        {
            var lostItems = await _context.ItemBoundingBoxes
                .Include(x => x.Item)
                .Where(x => x.Item.Status == "Lost")
                .Select(x => new ItemBoxDto
                {
                    ItemId = x.ItemId,
                    UserId = x.UserId,
                    ImagePath = EncryptionHelper.Decrypt(x.Item.PhotoURL),
                    BoxX1 = x.BoxX1,
                    BoxY1 = x.BoxY1,
                    BoxX2 = x.BoxX2,
                    BoxY2 = x.BoxY2
                })
                .ToListAsync();

            var foundItems = await _context.ItemBoundingBoxes
                .Include(x => x.Item)
                .Where(x => x.Item.Status == "Found")
                .Select(x => new ItemBoxDto
                {
                    ItemId = x.ItemId,
                    UserId = x.UserId,
                    ImagePath = EncryptionHelper.Decrypt(x.Item.PhotoURL),
                    BoxX1 = x.BoxX1,
                    BoxY1 = x.BoxY1,
                    BoxX2 = x.BoxX2,
                    BoxY2 = x.BoxY2
                })
                .ToListAsync();

            if (!lostItems.Any() || !foundItems.Any())
                return;

            var matches = await _matchingService.MatchItemsAsync(lostItems, foundItems);

            foreach (var match in matches)
            {
                _context.ItemMatches.Add(new MatchResult
                {
                    LostItemId = match.LostItemId,
                    FoundItemId = match.FoundItemId,
                    LostUserId = match.LostUserId,
                    FoundUserId = match.FoundUserId,
                    Similarity = match.Similarity,
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
        }
    }
}

