using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineJobPortal.Application.Futures.ResumeFeatures.Queries;
using OnlineJobPortal.Infrastructure.Context;

namespace OnlineJobPortal.Presentation.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ManageCandidateController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ManageCandidateController(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            var result = await _context.Resumes
                .Include(r => r.Candidate.User)
                .Include(r => r.Candidate.SaveCandidates)
                .Include(r => r.CandidateSkills).ThenInclude(cs => cs.Skill)
                .Include(r => r.ForeignLanguages)
                .Include(r => r.Educations)
                .Include(r => r.Experiences).ThenInclude(e => e.ExperienceSkills).ThenInclude(es => es.Skill)
                .Include(r => r.Project)
                .ToListAsync();

            return View(result);
        }

        public async Task<IActionResult> GetResumeByCandidateId(int candidateId)
        {
            var result = await _context.Resumes
               .Include(r => r.Project)
               .Include(r => r.CandidateSkills)
               .ThenInclude(cs => cs.Skill)
               .Include(r => r.Educations)
               .Include(r => r.Experiences!).ThenInclude(e => e.ExperienceProjects)
               .Include(r => r.Experiences!).ThenInclude(e => e.ExperienceSkills!).ThenInclude(e => e.Skill)
               .Include(r => r.ForeignLanguages)
               .FirstOrDefaultAsync(r => r.CandidateId == candidateId);
            return Json(result);
        }
		//test
		public async Task<IActionResult> LockUnlockCandidate(int userId)
		{
			var user = await _context.Candidates.Where(x => x.Id == userId).Include(x => x.User).FirstOrDefaultAsync();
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
