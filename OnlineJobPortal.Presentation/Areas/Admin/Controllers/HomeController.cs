using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineJobPortal.Application.DTOs.ApplyDto;
using OnlineJobPortal.Infrastructure.Context;

namespace OnlineJobPortal.Presentation.Areas.Admin.Controllers
{
	[Area("Admin")]
	public class HomeController : Controller
	{
		private readonly ApplicationDbContext _context;

		public HomeController(ApplicationDbContext context)
		{
			_context = context;
		}
		public async Task<IActionResult> Index()
		{
			var result = new List<int>();
			var totalJobPost = await _context.JobPosts.CountAsync();

			var totalCvs = await _context.Applys.CountAsync();

			var viewedCvs = await _context.Applys.Where(a => !a.Status.ToLower().Contains("pending")).CountAsync();

			var passedCvs = await _context.Applys
				.Where(a => a.Status.ToLower().Contains("passed"))
				.CountAsync();

			var totalCandidate = await _context.Candidates.CountAsync();

			result.Add(totalJobPost);
			result.Add(totalCvs);
			result.Add(viewedCvs);
			result.Add(passedCvs);
			result.Add(totalCandidate);
			return View(result);
		}

		public async Task<IActionResult> GetBarChartData()
		{
			var jobPostIdList = await _context.JobPosts.Select(x => x.Id).ToListAsync();

			DateTime startDateOfWeek = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek + (int)DayOfWeek.Monday);
			DateTime endDateOfWeek = startDateOfWeek.AddDays(6);

			var dataForChart = new List<ColumnBarChartDto>();

			var daysOfWeek = Enumerable.Range(0, 7)
				.Select(offset => startDateOfWeek.AddDays(offset))
				.ToList();

			var appliedInWeek = await _context.Applys
				.Where(a => a.CreateAt >= startDateOfWeek && a.CreateAt <= endDateOfWeek && jobPostIdList.Contains(a.JobPostId))
				.OrderBy(a => a.CreateAt)
				.ToListAsync();

			foreach (var day in daysOfWeek)
			{
				var dailyData = appliedInWeek.Where(a => a.CreateAt.Date.Equals(day));
				int totalJobPost = dailyData.Count();
				int viewedJobPost = dailyData.Count(a => !a.Status.ToLower().Equals("pending"));
				int newJobPost = dailyData.Count(a => a.Status.ToLower().Equals("pending"));

				dataForChart.Add(new ColumnBarChartDto
				{
					Date = day,
					Total = totalJobPost,
					ViewedJobs = viewedJobPost,
					PendingJobs = newJobPost
				});
			}

			return Json(dataForChart);
		}
	}
}
