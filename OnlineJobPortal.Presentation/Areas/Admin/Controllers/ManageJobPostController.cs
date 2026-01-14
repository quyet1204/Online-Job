using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineJobPortal.Domain.Entities;
using OnlineJobPortal.Infrastructure.Context;

namespace OnlineJobPortal.Presentation.Areas.Admin.Controllers
{
	[Area("Admin")]
	public class ManageJobPostController : Controller
	{
		private readonly ApplicationDbContext _context;
		public ManageJobPostController(ApplicationDbContext context)
		{
			_context = context;
		}
		public IActionResult Index()
		{
			return View();
		}
		public async Task<IActionResult> GetAllJobPost()
		{
			var jobPosts = await _context.JobPosts.Include(x => x.Applications)
				.Include(x => x.Employer).ThenInclude(x => x.Company).ToListAsync();

			return Json(new { data = jobPosts });
		}

		[HttpDelete]
		public async Task<IActionResult> DeleteJobPost(int jobPostId)
		{
			var record = await _context.JobPosts.Where(x => x.Id == jobPostId).FirstOrDefaultAsync();
			bool success = false;
			if (record != null)
			{
				_context.JobPosts.Remove(record);
				success = await _context.SaveChangesAsync() > 0;
			}
			return Json(success);
		}

		[HttpGet]
		public async Task<IActionResult> ShowJobPostDetail(int id)
		{
			JobPost jobPost = await _context.JobPosts
				.Where(a => a.Id == id)
			   .Include(a => a.JobType)
			   .Include(a => a.RequirementSkills).ThenInclude(rs => rs.Skill)
			.Include(a => a.Employer.Company.District.Province)
			.Include(a => a.Applications).ThenInclude(a => a.Candidate)
			   .FirstOrDefaultAsync() ?? new();

			return View(jobPost);
		}

	}
}
