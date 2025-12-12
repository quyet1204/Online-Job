using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineJobPortal.Infrastructure.Context;


namespace OnlineJobPortal.Presentation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ManageEmployerController : Controller
    {
        private readonly ApplicationDbContext _context;
        public ManageEmployerController(ApplicationDbContext context)
        {
            _context = context;
        }

        [TempData]
        public string SuccessMessage { get; set; } = string.Empty;
        public async Task<IActionResult> Index()
        {
            return View();
        }

        public async Task<IActionResult> GetAllEmployer()
        {
            List<Domain.Entities.Employer> result = await _context.Employers.Include(x => x.Company).Include(x => x.User).ToListAsync();

            return Json(new { data = result });
        }

        public async Task<IActionResult> LockUnlockEmployer(int userId)
        {
            var user = await _context.Employers.Where(x => x.Id == userId).Include(x => x.User).FirstOrDefaultAsync();
            if (user != null)
            {
                if (user.User.LockoutEnd != null && user.User.LockoutEnd > DateTime.Now)
                {
                    user.User.LockoutEnd = DateTime.Now;
                    await _context.SaveChangesAsync();
                    return Json(new { data = "Mở khóa người dùng thành công" });
                }
                else
                {
                    user.User.LockoutEnd = DateTime.Now.AddYears(100);
                    await _context.SaveChangesAsync();
                    return Json(new { data = "Khóa người dùng thành công" });
                }
            }
            return Json(new { data = "Có lỗi xảy ra" });
        }

    }
}
