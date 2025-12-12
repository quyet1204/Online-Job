using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineJobPortal.Domain.Entities;
using OnlineJobPortal.Infrastructure.Context;

namespace OnlineJobPortal.Presentation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ManageCompanyController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ManageCompanyController(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            return View();
        }

        public async Task<IActionResult> GetAllCompany()
        {
            List<Company> result = await _context.Companies
                .Include(c => c.Employers)
               .Include(c => c.BussinessIndustry)
               .Include(c => c.District)
               .ThenInclude(d => d.Province)
               .Include(c => c.Employers)
               .ThenInclude(e => e.JobPosts)
               .ToListAsync();

            return Json(new { data = result });
        }
    }
}
