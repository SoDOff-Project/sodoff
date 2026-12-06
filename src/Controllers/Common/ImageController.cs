using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sodoff.Model;

namespace sodoff.Controllers.Common;
public class ImageController : Controller {

    private readonly DBContext ctx;
    public ImageController(DBContext ctx) {
        this.ctx = ctx;
    }

    // SetImage and GetImage are defined in ContentController

    [HttpGet]
    [Route("RawImage/{VikingId}/{ImageType}/{ImageSlot}.jpg")]
    public async Task<IActionResult> RawImage(Guid VikingId, string ImageType, int ImageSlot) {
        string? imageData = await ctx.Images.AsNoTracking()
            .Where(e => e.Viking.Uid == VikingId && e.ImageType == ImageType && e.ImageSlot == ImageSlot)
            .Select(e => e.ImageData).FirstOrDefaultAsync();
        if (imageData is null)
            return NotFound();
        return File(Convert.FromBase64String(imageData), "image/jpeg");
    }
}
